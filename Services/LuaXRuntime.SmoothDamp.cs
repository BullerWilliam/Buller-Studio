using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private double localSmoothDampDelta = 1.0 / 60;

    private DynValue SmoothDamp(Table service, CallbackArguments args)
    {
        var index = GetServiceMethodArgumentIndex(service, args);
        if (args.Count < index + 4 || args.Count > index + 6
            || args[index + 3].Type != DataType.Number || !double.IsFinite(args[index + 3].Number) || args[index + 3].Number < 0)
            throw new ScriptRuntimeException("SmoothDamp expects current, target, velocity, smoothTime, optional maxSpeed and dt.");
        var smoothTime = Math.Max(.0001, args[index + 3].Number);
        double Optional(int offset, double fallback, bool allowInfinity)
        {
            if (args.Count <= index + offset || args[index + offset].IsNil()) return fallback;
            var value = args[index + offset];
            if (value.Type != DataType.Number || value.Number < 0 || double.IsNaN(value.Number)
                || (!allowInfinity && !double.IsFinite(value.Number)))
                throw new ScriptRuntimeException("SmoothDamp expects nonnegative numeric maxSpeed and dt.");
            return value.Number;
        }
        var maxSpeed = Optional(4, double.PositiveInfinity, true);
        var dt = Optional(5, localSmoothDampDelta, false);
        var current = args[index];
        var target = args[index + 1];
        var velocity = args[index + 2];
        if (TrySmoothDampComponents(current, out var kind, out var from)
            && TrySmoothDampComponents(target, out var targetKind, out var to)
            && TrySmoothDampComponents(velocity, out var velocityKind, out var speed)
            && kind == targetKind && kind == velocityKind)
        {
            var (next, nextSpeed) = DampLocalSpring(from, to, speed, smoothTime, maxSpeed, dt);
            return DynValue.NewTuple(MakeSmoothDampComponents(kind, next), MakeSmoothDampComponents(kind, nextSpeed));
        }
        if (IsTypedValue(current, "CFrame") && IsTypedValue(target, "CFrame") && IsTypedValue(velocity, "CFrame")
            && cframeComponents.TryGetValue(current.Table, out var currentFrame)
            && cframeComponents.TryGetValue(target.Table, out var targetFrame)
            && cframeComponents.TryGetValue(velocity.Table, out var velocityFrame)
            && CFrameDirection.IsRigid(currentFrame) && CFrameDirection.IsRigid(targetFrame) && CFrameDirection.IsRigid(velocityFrame))
        {
            if (dt == 0) return DynValue.NewTuple(current, velocity);
            var (position, linearVelocity) = DampLocalSpring(ToDouble(currentFrame[..3]), ToDouble(targetFrame[..3]), ToDouble(velocityFrame[..3]), smoothTime, maxSpeed, dt);
            var fromRotation = currentFrame.ToArray();
            var toRotation = targetFrame.ToArray();
            Array.Clear(fromRotation, 0, 3);
            Array.Clear(toRotation, 0, 3);
            if (CFrameDirection.TryCompose(toRotation, fromRotation, true, out var relative)
                && CFrameAxisAngle.TryDecompose(relative, out var axis, out var angle)
                && CFrameAxisAngle.TryDecompose(velocityFrame, out var velocityAxis, out var velocityAngle))
            {
                var (rotation, angularVelocity) = DampLocalSpring([axis.X * angle, axis.Y * angle, axis.Z * angle], [0, 0, 0],
                    [velocityAxis.X * velocityAngle, velocityAxis.Y * velocityAngle, velocityAxis.Z * velocityAngle], smoothTime, Math.Min(maxSpeed, Math.PI - .0001), dt);
                if (TrySmoothDampRotation(rotation, out var localRotation)
                    && TrySmoothDampRotation(angularVelocity, out var nextVelocityFrame)
                    && CFrameDirection.TryCompose(toRotation, localRotation, false, out var nextFrame))
                {
                    ToFloat(position).CopyTo(nextFrame, 0);
                    ToFloat(linearVelocity).CopyTo(nextVelocityFrame, 0);
                    return DynValue.NewTuple(MakeCFrame(nextFrame), MakeCFrame(nextVelocityFrame));
                }
            }
        }
        throw new ScriptRuntimeException("SmoothDamp requires finite values of the same number, Vector2, Vector3, or rigid CFrame type.");
    }

    private bool TrySmoothDampComponents(DynValue value, out string kind, out double[] values)
    {
        if (value.Type == DataType.Number && double.IsFinite(value.Number)) { kind = "number"; values = [value.Number]; return true; }
        if (TryReadVector2(value, out var vector2)) { kind = "Vector2"; values = ToDouble(vector2); return true; }
        if (TryReadVector3(value, out var vector3) && IsFinite(vector3)) { kind = "Vector3"; values = [vector3.X, vector3.Y, vector3.Z]; return true; }
        kind = ""; values = []; return false;
    }

    private DynValue MakeSmoothDampComponents(string kind, double[] values) => kind switch
    {
        "number" => DynValue.NewNumber(values[0]),
        "Vector2" => Vector2Value(ToFloat(values)),
        _ => VectorValue(ToFloat(values))
    };

    private static double[] ToDouble(float[] values) => values.Select(v => (double)v).ToArray();
    private static float[] ToFloat(double[] values)
    {
        var result = values.Select(v => (float)v).ToArray();
        if (!result.All(float.IsFinite)) throw new ScriptRuntimeException("SmoothDamp vector result is out of range.");
        return result;
    }

    private static bool TrySmoothDampRotation(double[] vector, out float[] frame)
    {
        var angle = SmoothDampLength(vector);
        if (angle == 0) { frame = SceneNode.IdentityCFrame(); return true; }
        return CFrameAxisAngle.TryCreate(new Vector3((float)(vector[0] / angle), (float)(vector[1] / angle), (float)(vector[2] / angle)), angle, out frame);
    }

    private static double SmoothDampLength(double[] value)
    {
        var scale = value.Max(Math.Abs);
        if (scale == 0) return 0;
        return scale * Math.Sqrt(value.Sum(v => (v / scale) * (v / scale)));
    }

    private static double[] LimitSmoothDampLength(double[] value, double maximum)
    {
        if (double.IsPositiveInfinity(maximum)) return value;
        var length = SmoothDampLength(value);
        return length > maximum && length > 0 ? value.Select(v => v / length * maximum).ToArray() : value;
    }

    private static (double[] Value, double[] Velocity) DampLocalSpring(double[] current, double[] target, double[] velocity,
        double smoothTime, double maxSpeed, double dt)
    {
        if (dt == 0) return (current, velocity);
        if (maxSpeed == 0) return (current, new double[current.Length]);
        var omega = 2 / smoothTime;
        var scaledTime = omega * dt;
        var decay = Math.Exp(-scaledTime);
        var difference = current.Zip(target, (a, b) => a - b).ToArray();
        if (!difference.All(double.IsFinite)) throw new ScriptRuntimeException("SmoothDamp displacement is out of range.");
        var error = LimitSmoothDampLength(difference, maxSpeed * smoothTime);
        velocity = LimitSmoothDampLength(velocity, maxSpeed);
        var next = new double[current.Length];
        var nextVelocity = new double[current.Length];
        for (var i = 0; i < next.Length; i++)
        {
            var decayedTime = decay == 0 ? 0 : dt * decay;
            var decayedScaledTime = decay == 0 ? 0 : scaledTime * decay;
            var change = error[i] * ((1 + scaledTime) * decay - 1) + velocity[i] * decayedTime;
            if (decay == 0) change = -error[i];
            next[i] = current[i] + change;
            nextVelocity[i] = velocity[i] * (decay - decayedScaledTime) - error[i] * omega * decayedScaledTime;
        }
        var step = LimitSmoothDampLength(next.Zip(current, (a, b) => a - b).ToArray(), maxSpeed * dt);
        next = current.Zip(step, (a, b) => a + b).ToArray();
        nextVelocity = LimitSmoothDampLength(nextVelocity, maxSpeed);
        if (difference.Zip(next.Zip(target, (a, b) => a - b), (a, b) => a * b).Sum() < 0)
            return (target, new double[current.Length]);
        if (!next.All(double.IsFinite) || !nextVelocity.All(double.IsFinite))
            throw new ScriptRuntimeException("SmoothDamp result is out of range.");
        return (next, nextVelocity);
    }
}
