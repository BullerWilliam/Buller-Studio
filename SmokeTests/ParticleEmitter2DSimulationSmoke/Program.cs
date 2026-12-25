using BullerStudio.Models;

static void Check(bool yes, string message) { if (!yes) throw new Exception(message); }
static bool Near(double a, double b) => Math.Abs(a - b) < 1e-8;

var motion = new ParticleEmitter2DSettings
{
    Enabled = false, Speed = (-10, -10), Lifetime = (2, 2),
    Offset = (4, -10), Acceleration = (0, 20),
    Size = [new(0, 2), new(1, 10)], Transparency = [new(0, 0), new(1, 1)]
};
var sim = new ParticleEmitter2DSimulation(123, 3);
sim.Emit(1, motion);
sim.Step(.5, motion);
var particle = sim.Snapshot()[0];
Check(Near(particle.X, -1) && Near(particle.Y, -7.5) && Near(particle.VY, 10), "signed motion");
Check(Near(particle.Size, 4) && Near(particle.Transparency, .25), "sequence interpolation");
sim.Step(1.5, motion);
Check(sim.Count == 0, "expired particles");
var rate = new ParticleEmitter2DSettings { Rate = 2, Lifetime = (10, 10), Speed = (10, 10) };
sim.Step(.25, rate);
Check(sim.Count == 0, "fraction carried");
sim.Step(.75, rate);
Check(sim.Count == 2, "two emission times");
var snap = sim.Snapshot();
Check(Near(snap[0].Age, .5) && Near(snap[0].X, 5) && Near(snap[1].Age, 0), "birth timing");
sim.Step(.5, rate with { Enabled = false });
Check(sim.Count == 2 && Near(sim.Snapshot()[0].Age, 1), "disabled only stops new emissions");
sim.Step(1, rate with { TimeScale = 0 });
Check(Near(sim.Snapshot()[0].Age, 1), "zero time scale");
sim.Clear();
sim.Emit(3, rate with { Lifetime = (0, 0) });
Check(sim.Count == 0, "zero lifetime");
sim.Emit(12, rate);
Check(sim.Count == 3, "bounded capacity");
sim.Step(1, rate);
Check(sim.Count == 3, "rate capacity");
var before = sim.Snapshot().ToArray();
foreach (var invalid in new ParticleEmitter2DSettings[]
{
    rate with { Rate = double.PositiveInfinity }, rate with { TimeScale = 1e20 },
    rate with { Lifetime = (2, 1) }, rate with { SpreadAngle = 361 },
    rate with { Size = [new(0, 2), new(.5, 1), new(.5, 1), new(1, 2)] },
    rate with { Transparency = [new(0, -.1), new(1, 1)] }
})
{
    try { sim.Step(.2, invalid); throw new Exception("invalid settings accepted"); }
    catch (ArgumentException) { }
    Check(before.SequenceEqual(sim.Snapshot()), "invalid sequence cannot mutate particle state");
}
var a = new ParticleEmitter2DSimulation(123);
var b = new ParticleEmitter2DSimulation(123);
var varied = rate with { Lifetime = (2, 9), Speed = (-5, 30), SpreadAngle = 360,
    Spread = (300, 200), Size = [new(0, 4, 2), new(1, 8, 3)] };
a.Emit(4, varied); b.Emit(4, varied);
a.Step(.5, varied); b.Step(.5, varied);
Check(a.Snapshot().SequenceEqual(b.Snapshot()), "seeded reproducibility");
Check(a.Snapshot().All(p => double.IsFinite(p.X) && double.IsFinite(p.Size)), "finite state");
Console.WriteLine("PARTICLE_EMITTER_2D_SIM_OK");
