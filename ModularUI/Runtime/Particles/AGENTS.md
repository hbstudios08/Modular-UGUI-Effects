# Particles

UIParticleEngine.cs owns the runtime lifecycle, ParticleSimulation.cs owns simulation and ParticleSettings.cs owns serialization. Preset JSON lives in Resources/ModularUI/Particles. Atmospheric effects are in Runtime/Overlays; inspect only for atmosphere changes.

- `UIParticleEngine` owns native UI particles; atmospheric overlays remain separate. Animated particles and atmosphere are runtime effects, not static generator exports.
