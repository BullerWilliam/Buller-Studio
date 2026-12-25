namespace BullerStudio.Models;

public readonly record struct ParticleEmitter2DKeypoint(double Time, double Value, double Envelope = 0);
public readonly record struct ParticleEmitter2DSnapshot(double Age, double Lifetime, double X, double Y,
    double VX, double VY, double Size, double Transparency);

public sealed record ParticleEmitter2DSettings
{
    public bool Enabled { get; init; } = true;
    public double Rate { get; init; } = 5;
    public double TimeScale { get; init; } = 1;
    public (double Min, double Max) Lifetime { get; init; } = (1, 1);
    public (double Min, double Max) Speed { get; init; } = (0, 0);
    public (double X, double Y) Acceleration { get; init; }
    public (double X, double Y) Offset { get; init; }
    public (double X, double Y) Spread { get; init; }
    public double Angle { get; init; }
    public double SpreadAngle { get; init; }
    public IReadOnlyList<ParticleEmitter2DKeypoint> Size { get; init; } = [new(0, 4), new(1, 4)];
    public IReadOnlyList<ParticleEmitter2DKeypoint> Transparency { get; init; } = [new(0, 0), new(1, 0)];
}

public sealed class ParticleEmitter2DSimulation
{
    private sealed class Particle
    {
        public double Age, Lifetime, X, Y, VX, VY;
        public required double[] SizeSamples;
        public required double[] TransparencySamples;
        public required ParticleEmitter2DKeypoint[] Size;
        public required ParticleEmitter2DKeypoint[] Transparency;
    }

    private readonly Random random;
    private readonly List<Particle> particles = [];
    private readonly int capacity;
    private double carry;
    public int Count => particles.Count;

    public ParticleEmitter2DSimulation(int seed = 1, int capacity = 10000)
    {
        if (capacity is < 1 or > 10000) throw new ArgumentOutOfRangeException(nameof(capacity));
        random = new(seed);
        this.capacity = capacity;
    }

    public static void ValidateSettings(ParticleEmitter2DSettings settings) => Validate(settings);

    public void Clear()
    {
        particles.Clear();
        carry = 0;
    }

    public IReadOnlyList<ParticleEmitter2DSnapshot> Snapshot()
        => particles.Select(p => new ParticleEmitter2DSnapshot(p.Age, p.Lifetime, p.X, p.Y, p.VX, p.VY,
            Evaluate(p.Size, p.SizeSamples, p.Age / p.Lifetime),
            Evaluate(p.Transparency, p.TransparencySamples, p.Age / p.Lifetime))).ToArray();

    public void Emit(int count, ParticleEmitter2DSettings settings)
    {
        if (count is < 0 or > 10000) throw new ArgumentOutOfRangeException(nameof(count));
        var (size, transparency) = Validate(settings);
        for (var i = 0; i < count && Count < capacity; i++)
            Spawn(settings, size, transparency, 0);
    }

    public void Step(double seconds, ParticleEmitter2DSettings settings)
    {
        if (!InRange(seconds, 0, 10)) throw new ArgumentOutOfRangeException(nameof(seconds));
        var (size, transparency) = Validate(settings);
        var dt = seconds * settings.TimeScale;
        if (dt == 0) return;
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            if (p.Age + dt >= p.Lifetime) particles.RemoveAt(i);
            else Move(p, dt, settings.Acceleration);
        }

        if (!settings.Enabled || settings.Rate == 0)
        {
            carry = 0;
            return;
        }

        var oldCarry = carry;
        var expected = oldCarry + settings.Rate * dt;
        var count = (int)Math.Floor(expected + 1e-10);
        carry = Math.Clamp(expected - count, 0, 1);
        for (var i = 0; i < count && Count < capacity; i++)
        {
            var birthTime = (i + 1 - oldCarry) / settings.Rate;
            var age = Math.Clamp(dt - birthTime, 0, dt);
            Spawn(settings, size, transparency, age);
        }
    }

    private void Spawn(ParticleEmitter2DSettings settings, ParticleEmitter2DKeypoint[] size,
        ParticleEmitter2DKeypoint[] transparency, double age)
    {
        var life = Sample(settings.Lifetime);
        if (life <= age) return;
        var speed = Sample(settings.Speed);
        var angle = (settings.Angle + (random.NextDouble() - .5) * settings.SpreadAngle) * Math.PI / 180;
        var particle = new Particle
        {
            Lifetime = life,
            X = settings.Offset.X + (random.NextDouble() - .5) * settings.Spread.X,
            Y = settings.Offset.Y + (random.NextDouble() - .5) * settings.Spread.Y,
            VX = speed * Math.Cos(angle),
            VY = speed * Math.Sin(angle),
            Size = size,
            Transparency = transparency,
            SizeSamples = SampleSequence(size, 0, 100000),
            TransparencySamples = SampleSequence(transparency, 0, 1)
        };
        Move(particle, age, settings.Acceleration);
        particles.Add(particle);
    }

    private double Sample((double Min, double Max) range) => range.Min + (range.Max - range.Min) * random.NextDouble();
    private double[] SampleSequence(ParticleEmitter2DKeypoint[] points, double min, double max)
        => points.Select(p => Math.Clamp(p.Value + (2 * random.NextDouble() - 1) * p.Envelope, min, max)).ToArray();

    private static void Move(Particle p, double dt, (double X, double Y) acceleration)
    {
        p.X += p.VX * dt + .5 * acceleration.X * dt * dt;
        p.Y += p.VY * dt + .5 * acceleration.Y * dt * dt;
        p.VX += acceleration.X * dt;
        p.VY += acceleration.Y * dt;
        p.Age += dt;
    }

    private static double Evaluate(ParticleEmitter2DKeypoint[] points, double[] samples, double t)
    {
        t = Math.Clamp(t, 0, 1);
        for (int i = 1; i < points.Length; i++)
        {
            if (t > points[i].Time) continue;
            var fraction = (t - points[i - 1].Time) / (points[i].Time - points[i - 1].Time);
            return samples[i - 1] + (samples[i] - samples[i - 1]) * fraction;
        }
        return samples[^1];
    }

    private static (ParticleEmitter2DKeypoint[], ParticleEmitter2DKeypoint[]) Validate(ParticleEmitter2DSettings s)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (!InRange(s.Rate, 0, 1000) || !InRange(s.TimeScale, 0, 10) ||
            !ValidRange(s.Lifetime, 0, 120) || !ValidRange(s.Speed, -100000, 100000) ||
            !InRange(s.Acceleration.X, -100000, 100000) || !InRange(s.Acceleration.Y, -100000, 100000) ||
            !InRange(s.Offset.X, -100000, 100000) || !InRange(s.Offset.Y, -100000, 100000) ||
            !InRange(s.Spread.X, 0, 100000) || !InRange(s.Spread.Y, 0, 100000) ||
            !InRange(s.Angle, -360000, 360000) || !InRange(s.SpreadAngle, 0, 360))
            throw new ArgumentOutOfRangeException(nameof(s));
        return (ValidateSequence(s.Size, 100000), ValidateSequence(s.Transparency, 1));
    }

    private static bool ValidRange((double Min, double Max) r, double min, double max)
        => InRange(r.Min, min, max) && InRange(r.Max, r.Min, max);
    private static bool InRange(double x, double min, double max) => double.IsFinite(x) && x >= min && x <= max;

    private static ParticleEmitter2DKeypoint[] ValidateSequence(IReadOnlyList<ParticleEmitter2DKeypoint> points, double maximum)
    {
        if (points is null || points.Count is < 2 or > 64) throw new ArgumentException("Invalid particle sequence.");
        var copy = points.ToArray();
        if (copy[0].Time != 0 || copy[^1].Time != 1) throw new ArgumentException("Particle sequence must span 0 to 1.");
        for (var i = 0; i < copy.Length; i++)
        {
            var point = copy[i];
            if (!InRange(point.Time, 0, 1) || !InRange(point.Value, 0, maximum) ||
                !InRange(point.Envelope, 0, maximum) || (i > 0 && point.Time <= copy[i - 1].Time))
                throw new ArgumentException("Invalid particle sequence.");
        }
        return copy;
    }
}
