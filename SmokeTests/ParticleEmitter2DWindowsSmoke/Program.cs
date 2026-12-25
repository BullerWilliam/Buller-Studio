using BullerStudio.Models;
var simulation = new ParticleEmitter2DSimulation(7, 128);
simulation.Emit(1, new ParticleEmitter2DSettings { Speed = (-10, -10), Lifetime = (1, 1) });
if (simulation.Snapshot().Count != 1 || simulation.Snapshot()[0].VX >= 0) throw new Exception("signed speed");
Console.WriteLine("PARTICLE_EMITTER_2D_WINDOWS_COMPILE_OK");
