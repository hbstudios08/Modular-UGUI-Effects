# Live effects editor

Start with UISpriteEffectsInspector.cs for module controls, EffectModuleDiscovery.cs for discovery, SpriteEffectsBaker.cs for export, UIEffectsOptimization.cs for performance. Runtime effect contracts: Runtime/LiveEffects/AGENTS.md. Keep multi-select, Undo, preset round-trip and shader integration.

Particles are authored separately in Editor/Particles; keep the legacy module deserializable and offer migration, not new particle controls in the live effects Inspector.
