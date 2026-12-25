# ParticleEmitter2D runtime smoke

This fixture verifies the bounded local ParticleEmitter2D subset: typed property construction and inheritance, GUI-parent compatibility, rate/emit stepping, signed acceleration, sequence sampling, Clear/FastForward, clone properties, atomic rejection of invalid ranges, internal snapshot state, and GameProjectStore SaveAsync/LoadAsync persistence. It does not claim renderer, flipbook, lighting, network, or Roblox fluid parity.

Official reference used for the class surface: https://create.roblox.com/docs/reference/engine/classes/ParticleEmitter2D
The implementation is intentionally a bounded local simulation and does not claim renderer or network parity.
