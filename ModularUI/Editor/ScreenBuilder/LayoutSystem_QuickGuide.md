# Hybrid Layout System — first implementation

## Both builders
1. Choose Free, Horizontal, Vertical or Grid in Layout Containers.
2. Create Empty Container, then drag toolbox controls into its green outline. Alternatively multi-select existing controls and select Group Selection into Layout.
3. Choose a container in the right-side Layout Containers properties. Set position/size (normalized), padding and spacing, responsive checkbox, columns and optional custom portrait bounds. Runtime: press Apply Layout Changes.
4. Select Members, Add Selected, Ungroup Selected or Remove Container. Removing the container retains its controls. Use layer ordering to reorder members.
5. Use Preview Orientation to check screen landscape/portrait without rebuilding the screen. Horizontal stays in one row in portrait by default; enable Stack in Portrait to switch to a column. Grid has separate portrait columns. Enable Custom Portrait Bounds to give a navigation row or grid a suitably sized portrait area. Free children keep their relative position/size. Their local coordinates can be edited in element properties.

## Examples
- Navigation bar: select four buttons, group as Horizontal. Set equal spacing, enable Responsive, set portrait bounds to a taller sidebar. Preview portrait.
- Shop grid: create an empty Grid, add products from the toolbox. Landscape columns 4, portrait columns 2.
- Custom hero card: group an image and label into Free; move and resize each with local position and size.

## Install and test
Close Unity and extract this archive. Run Update_ModularUI.cmd for existing installations or Install_ModularUI.cmd for a new project. Runtime Designer requires runtime-screens; editor Screen Builder requires runtime-screens and icons. Existing layouts do not need migration.
Test a new custom screen with all four modes; generate it and inspect native layout slots; resize Game view; export a runtime definition, open the Runtime Visual Designer, group/ungroup and check save/load and undo. Test hiding automatic members and actual build on Android. Existing screen Edit Existing mode deliberately skips generated container branches. Fixed-size sections use their own aspect. This release does not include nested containers, fit content, unequal child weights or dragging grouped children directly. Containers can be dragged by their title or border and resized from the bottom-right handle. Actual Unity compilation and visual/device validation are still required.
