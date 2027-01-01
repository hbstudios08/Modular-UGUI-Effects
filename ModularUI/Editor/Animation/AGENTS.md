# Animator editor tools

ModularUIAnimatorInspector.cs exposes relevant preset fields, Play Mode preview and an Undo-aware GameObject/Modular UI/Add Component/Animate menu for selected UI objects. Runtime logic lives in ../../Runtime/Animation/ModularUIAnimator.cs. Do not change other toolkit features to extend the animator. AnimatorValidation.cs contains a non-destructive edit-mode math and component lifecycle smoke check and a Play Mode lifecycle check.

Validation is accessed from Dev and Updates, not the Hierarchy context menu.

Animate uses explicit menu priority 10 for Hierarchy propagation and MenuCommand.context for right-click targets. Keep its validator at the same priority. Existing animators are not duplicated.
