# Standalone particle editor

ModularUIParticlesInspector.cs owns the preset dropdown, emitter settings, JSON import/export, preview and playback controls. Preset discovery uses existing ModularPresetPicker and Resources/ModularUI/Particles. ParticleComponentMigration.cs moves embedded settings into a new standalone component with Undo and prefab override recording. No automatic migration or atlas changes. ParticleValidation.cs checks preset serialization and component lifecycle in Unity Edit Mode. See ../../Runtime/Particles/AGENTS.md.

Validation is accessed from Dev and Updates, not the Hierarchy context menu.

GameObject/Modular UI/Add Component/UI Particles attaches the standalone component. Keep both MenuItem priorities at 10 for Hierarchy context propagation and use the context target or current selection. Legacy migration remains separate.
