using System;
using System.Linq;
using UnityEditor;
using TMPro;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed class ScreenDesignerInspector : IDisposable
    {
        readonly ScreenDesignerIconPicker iconPicker=new ScreenDesignerIconPicker();
        readonly ScreenDesignerIconPicker childIconPicker=new ScreenDesignerIconPicker();
        int childIndex;
        readonly ScreenDesignerGroupAppearance groupAppearance=new ScreenDesignerGroupAppearance();
        int propertyTab=1;
        internal bool LayoutTab=>propertyTab==0;
        static readonly string[] PropertyTabs={"Layout","Style","Text","Icons","Effects","On Click","Data","Script"};
        public void Dispose(){iconPicker.Dispose();childIconPicker.Dispose();}
        static void DrawPalette(ScreenElement e,bool bound,BakedPalette defaultPalette)
        {
            if(bound)
            {
                bool assign=EditorGUILayout.Toggle("Override Palette",e.PaletteAssigned);
                if(!assign){e.PaletteAssigned=false;return;}
                if(!e.PaletteAssigned)e.Palette=defaultPalette;
                e.PaletteAssigned=true;
            }
            e.UseProjectPalette=EditorGUILayout.Toggle("Project Palette",e.UseProjectPalette);
            if(!e.UseProjectPalette)
            {
                if(!e.PaletteAssigned){e.Palette=defaultPalette;e.PaletteAssigned=true;}
                EditorPaletteSelector.Draw("Palette",ref e.Palette,ref e.CustomPalette);
            }
            else {e.PaletteAssigned=true;}

        }
        static void ColorOverride(string label,ref bool enabled,ref Color color)
        {
            enabled=EditorGUILayout.Toggle("Custom "+label,enabled);
            if(enabled)color=EditorGUILayout.ColorField(label,color);
        }
        static readonly UIBakedText.TextPalette[] textPresets=Enum.GetValues(typeof(UIBakedText.TextPalette)).Cast<UIBakedText.TextPalette>().Where(p=>p!=UIBakedText.TextPalette.Custom).ToArray();
        internal static string TextPresetName(UIBakedText.TextPalette preset)
        {
            switch(preset)
            {
                case UIBakedText.TextPalette.RoyalPurple:return "Deep Purple";
                case UIBakedText.TextPalette.CoinGold:return "Bright Gold";
                case UIBakedText.TextPalette.VictoryGold:return "Radiant Gold";
                case UIBakedText.TextPalette.DisabledGray:return "Muted Gray";
                default:return ScreenLayout.Nice(preset);
            }
        }
        static void DrawText(ScreenElement e,bool bound)
        {
            EditorGUILayout.LabelField("Text Appearance",EditorStyles.boldLabel);
            // Size is directly editable; changing it opts into a per-element override.
            EditorGUI.BeginChangeCheck();
            float size=EditorGUILayout.FloatField("Font Size",e.TextSize);
            bool auto=EditorGUILayout.Toggle("Auto Size (max)",e.TextAutoSize);
            if(EditorGUI.EndChangeCheck())
            {
                if(!float.IsNaN(size)&&!float.IsInfinity(size))e.TextSize=Mathf.Clamp(size,1,300);
                e.TextAutoSize=auto;e.CustomTextSize=true;
            }
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(e.CustomTextSize?"Custom size":bound?"Existing size":"Default size",EditorStyles.miniLabel);
            using(new EditorGUI.DisabledScope(!e.CustomTextSize))
                if(GUILayout.Button("Reset Size",GUILayout.Width(85)))
                {
                    e.CustomTextSize=false;e.TextSize=bound?e.EditDefaultTextSize:e.Kind==ScreenElementKind.Title?52:30;
                    e.TextAutoSize=!bound||e.EditDefaultTextAutoSize;
                }
            EditorGUILayout.EndHorizontal();
            var options=new[]{bound?"Keep Existing":"Default / Match Palette","Custom Color"}.Concat(textPresets.Select(TextPresetName)).ToArray();
            int current=e.CustomTextColor?1:e.TextPreset==UIBakedText.TextPalette.Custom?0:2+Mathf.Max(0,Array.IndexOf(textPresets,e.TextPreset));
            int next=ModularUIEffects.DesignerDropdown.Popup("Text Color / Preset",current,options);
            if(next!=current)
            {
                if(next==1&&current>=2)e.TextColor=ScreenElementDetails.PresetColor(e.TextPreset,e.TextColor);
                e.CustomTextColor=next==1;
                e.TextPreset=next>=2?textPresets[next-2]:UIBakedText.TextPalette.Custom;
            }
            if(e.CustomTextColor)e.TextColor=EditorGUILayout.ColorField("Text Color",e.TextColor);
            else if(ScreenElementDetails.HasTextPreset(e))
            {
                using(new EditorGUI.DisabledScope(true))
                    EditorGUILayout.ColorField("Base Tint",ScreenElementDetails.PresetColor(e.TextPreset,e.TextColor));
            }
            EditorGUI.BeginChangeCheck();
            var font=(TMP_FontAsset)EditorGUILayout.ObjectField("TMP Font",e.TextFont?e.TextFont:TMP_Settings.defaultFontAsset,typeof(TMP_FontAsset),false);
            if(EditorGUI.EndChangeCheck()){e.TextFont=font;e.CustomFont=true;}
            if(e.CustomFont)
            {
                if(GUILayout.Button("Use Default / Existing Font"))
                {e.CustomFont=false;e.TextFont=bound?e.EditOriginalFont:null;}
            }
            if(e.TextFont&&!ScreenDesignerFontPreview.Resolve(e.TextFont)&&(!ScreenElementDetails.HasTextPreset(e)||bound&&!e.EditUsesBakedText))
                EditorGUILayout.LabelField("Source font unavailable for preview; TMP asset is still applied.",EditorStyles.wordWrappedMiniLabel);
        }
        internal void Draw(ScreenLayout layout,ScreenDesignerCanvas canvas,BakedPalette defaultPalette,bool useIcons,MaterialSymbolStyle style,bool filled,bool editMode=false,ScreenFinish defaultFinish=ScreenFinish.Default,Action repaint=null,Action drawOnClick=null,AppProjectSettings dataSettings=null)
        {
            if(layout.Elements.Count==0)return;
            if(canvas.SelectionCount>1)
            {
                EditorGUILayout.LabelField(canvas.SelectionCount+" Elements Selected",EditorStyles.boldLabel);
                groupAppearance.Draw(layout,canvas,defaultFinish,repaint);
                EditorGUILayout.Space(6);
                if(layout.Elements.Any(e=>canvas.IsSelected(e)&&ModularUIComposite.Supports(e.Kind)))
                {
                    EditorGUILayout.LabelField("Button Interaction",EditorStyles.boldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if(GUILayout.Button("Enable")){canvas.SetInteraction(layout,true);repaint?.Invoke();}
                    if(GUILayout.Button("Disable")){canvas.SetInteraction(layout,false);repaint?.Invoke();}
                    EditorGUILayout.EndHorizontal();
                }
                DrawButtonParts(layout,canvas,defaultFinish,repaint);
                groupAppearance.DrawColorOverrides(layout,canvas,repaint);
                return;
            }
            if(canvas.Selected<0 || canvas.Selected>=layout.Elements.Count)return;
            var e=layout.Elements[canvas.Selected];
            bool bound=!string.IsNullOrEmpty(e.EditId);
            if(bound)EditorGUILayout.LabelField("Existing control · changes apply in place",EditorStyles.miniLabel);
            e.Name=EditorGUILayout.TextField("Name",e.Name);
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(ScreenLayout.Nice(e.Kind),EditorStyles.miniLabel);
            var tabs=e.Kind==ScreenElementKind.ScrollView?new[]{"Layout","Style","Text","Icons","Effects","On Click","Data","Script","Content"}:PropertyTabs;
            int shown=Mathf.Clamp(propertyTab,0,tabs.Length-1);
            propertyTab=GUILayout.SelectionGrid(shown,tabs,3);
            EditorGUILayout.Space(6);
            switch(shown)
            {
                case 7:
                    if(bound)EditorGUILayout.HelpBox("Edit script references in the original App Project, then regenerate the app.",MessageType.Info);
                    else if(e.Kind==ScreenElementKind.Background)EditorGUILayout.HelpBox("Backgrounds are managed by screen settings.",MessageType.Info);
                    else
                    {
                        if(e.Reference==null)e.Reference=new UIReferenceSettings();
                        UIReferenceEditor.Draw(e.Reference,e.Name,System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(layout.Elements,x=>x!=e),x=>x.Reference));
                        if(e.Reference.Enabled&&string.IsNullOrEmpty(e.ReferenceId))e.ReferenceId=System.Guid.NewGuid().ToString("N");
                        if(e.Reference.Enabled&&layout.Reference?.Enabled==true)
                        {
                            EditorGUILayout.LabelField("C# Reference",EditorStyles.miniLabel);
                            EditorGUILayout.SelectableLabel(layout.Reference.Name+"."+e.Reference.Name,EditorStyles.textField,GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        }
                    }
                    break;
                case 8:
                    if(bound)EditorGUILayout.HelpBox("Existing Scroll Views keep their contents. Edit list settings on the generated Modular UI Scroll List component; updated values apply in Play Mode.",MessageType.Info);
                    else
                    {
                        if(e.ScrollList==null)e.ScrollList=new ScrollListSettings();
                        string before=JsonUtility.ToJson(e.ScrollList);
                        ScrollListAuthoringGUI.Draw(e.ScrollList,dataSettings,(label,index,options)=>DesignerDropdown.Popup(label,index,options),(label,value)=>EditorGUILayout.ColorField(label,value),ModularUIThemeGenerator.Open);
                        if(before!=JsonUtility.ToJson(e.ScrollList))repaint?.Invoke();
                    }
                    break;
                case 0:
                    DrawGeometry(canvas,e,repaint);
                    EditorGUILayout.Space(8);
                    DrawActions(layout,canvas,editMode,repaint);
                    break;
                case 1:
                    DrawStyleProperties(layout,canvas,e,bound,defaultPalette,defaultFinish);
                    break;
                case 2:
                    DrawTextProperties(layout,canvas,e,bound,useIcons,defaultFinish);
                    break;
                case 3:
                    DrawIconProperties(canvas,e,bound,useIcons,style,filled,repaint);
                    break;
                case 4:
                    ScreenDesignerEffects.Draw(e,bound,layout,canvas.AnimationPreview,repaint);
                    break;
                case 5:
                    if(drawOnClick!=null)drawOnClick();
                    else EditorGUILayout.HelpBox("Navigation actions are available in App Project mode. Native Unity Button events are configured on the generated control.",MessageType.Info);
                    break;
                case 6:
                    if(dataSettings==null)EditorGUILayout.HelpBox("Data binding is available in App Project mode.",MessageType.Info);
                    else
                    {
                        if(e.DataBindings==null)e.DataBindings=new System.Collections.Generic.List<AppDataBinding>();
                        AppDataAuthoringGUI.DrawBindings(e.DataBindings,e.Kind,dataSettings);
                    }
                    break;
            }
        }
        internal static void DrawGroupTools(ScreenLayout layout,ScreenDesignerCanvas canvas,bool editMode,Action repaint)
        {
            if(canvas.SelectionCount<2)return;
            EditorGUILayout.Space(6);EditorGUILayout.LabelField(canvas.SelectionCount+" selected",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Turn off multi/box select to drag or resize.",EditorStyles.wordWrappedMiniLabel);
            DrawArrangement(layout,canvas,repaint);
            DrawActions(layout,canvas,editMode,repaint);
        }
        static void DrawTextProperties(ScreenLayout layout,ScreenDesignerCanvas canvas,ScreenElement e,bool bound,bool useIcons,ScreenFinish defaultFinish)
        {
            if(e.Kind==ScreenElementKind.Button || e.Kind==ScreenElementKind.Title || e.Kind==ScreenElementKind.Label || e.Kind==ScreenElementKind.Input || e.Kind==ScreenElementKind.Password || e.Kind==ScreenElementKind.Toggle)
                using(new EditorGUI.DisabledScope(bound&&!e.EditTextAllowed))e.Text=EditorGUILayout.TextField("Label / Placeholder",e.Text);
            if(ScreenAppearance.CanEditButtonText(e))
            {
                bool visible=ScreenAppearance.ButtonTextVisible(e,useIcons);
                bool nextVisible=EditorGUILayout.Toggle("Enable Text",visible);
                if(nextVisible!=visible)canvas.SetButtonPart(layout,0,nextVisible,defaultFinish);
            }
            if(ScreenElementDetails.HasText(e.Kind)&&(!bound||e.EditTypographyAllowed))DrawText(e,bound);
            if(!ScreenElementDetails.HasText(e.Kind)&&!ScreenAppearance.CanEditButtonText(e))
                EditorGUILayout.HelpBox("This element has no editable text.",MessageType.None);
        }
        static void DrawGeometry(ScreenDesignerCanvas canvas,ScreenElement e,Action repaint)
        {
            if(canvas.ContainerFor(e)!=null)canvas.DrawContainerMember(e,repaint);
            else
            {
                var b=e.Bounds;
                b.position=EditorGUILayout.Vector2Field("Position (X, Y)",b.position);
                b.size=EditorGUILayout.Vector2Field("Size (W, H)",b.size);
                e.Bounds=ScreenAppearance.Clamp(b);
            }
        }
        static void DrawStyleProperties(ScreenLayout layout,ScreenDesignerCanvas canvas,ScreenElement e,bool bound,BakedPalette defaultPalette,ScreenFinish defaultFinish)
        {
            if(!bound||e.EditStyleAllowed)DrawPalette(e,bound,defaultPalette);
            if(ScreenAppearance.Supports(e.Kind) && (!bound||e.EditStyleAllowed))
            {
                e.Shape=(ScreenShape)ModularUIEffects.DesignerDropdown.EnumPopup("Shape",e.Shape);
                var previousFinish=e.Finish;
                e.Finish=(ScreenFinish)ModularUIEffects.DesignerDropdown.EnumPopup("Style",e.Finish);
                if(previousFinish!=e.Finish&&ScreenAppearance.CanEditIconBackground(e)&&e.IconBackgroundOverride)
                {
                    var selected=ScreenAppearance.ResolvedFinish(e,defaultFinish);
                    e.IconFill=selected!=ScreenFinish.Outline;e.IconOutline=ScreenAppearance.DefaultOutline(selected);
                }
            }
            if(ScreenAppearance.Supports(e.Kind)&&(!bound||e.EditStyleAllowed))
            {
                EditorGUILayout.LabelField("Custom Colors",EditorStyles.boldLabel);
                ColorOverride("Fill Color",ref e.CustomFill,ref e.Fill);
                ColorOverride("Gradient Color",ref e.CustomBottom,ref e.Bottom);
                ColorOverride("Border Color",ref e.CustomBorder,ref e.Border);
            }
            if(ScreenAppearance.CanEditIconBackground(e))
            {
                EditorGUILayout.LabelField("Button Background",EditorStyles.boldLabel);
                var fallback=bound?ScreenFinish.Default:defaultFinish;
                bool showFill=ScreenAppearance.FillVisible(e,fallback),showOutline=ScreenAppearance.OutlineVisible(e,fallback);
                bool nextFill=EditorGUILayout.Toggle("Enable Fill",showFill);
                bool nextOutline=EditorGUILayout.Toggle("Enable Outline",showOutline);
                if(nextFill!=showFill)canvas.SetButtonPart(layout,1,nextFill,defaultFinish);
                if(nextOutline!=showOutline)canvas.SetButtonPart(layout,2,nextOutline,defaultFinish);
            }
            if(ModularUIComposite.Supports(e.Kind))
            {
                bool on=ScreenChildImages.ButtonEnabled(e),next=EditorGUILayout.Toggle("Enable Button",on);
                if(next!=on){canvas.RecordChange("Set Button Interaction");e.OverrideButtonInteraction=true;e.ButtonInteractionEnabled=next;}
            }
        }
        void DrawIconProperties(ScreenDesignerCanvas canvas,ScreenElement e,bool bound,bool useIcons,MaterialSymbolStyle style,bool filled,Action repaint)
        {
            if(e.Kind==ScreenElementKind.Button && (!bound||e.EditIconAllowed))
            {
                using(new EditorGUI.DisabledScope(!bound&&!useIcons&&!e.ForceIcon))
                {
                    e.IconEnabled=EditorGUILayout.Toggle("Show Icon",e.IconEnabled);
                    if(e.IconEnabled)
                    {
                        if(!bound)
                        {
                            bool own=EditorGUILayout.Toggle("Override Icon Variant",e.OverrideIconVariant);
                            if(own&&!e.OverrideIconVariant){e.EditIconStyle=style;e.EditIconFilled=filled;}
                            e.OverrideIconVariant=own;
                        }
                        if(bound||e.OverrideIconVariant)
                        {
                            e.EditIconStyle=(MaterialSymbolStyle)ModularUIEffects.DesignerDropdown.EnumPopup("Icon Style",e.EditIconStyle);
                            e.EditIconFilled=EditorGUILayout.Toggle("Filled Icon",e.EditIconFilled);
                        }
                        iconPicker.Draw(ScreenAppearance.IconName(e),!string.IsNullOrEmpty(e.Icon),ScreenAppearance.IconStyleFor(e,style),ScreenAppearance.IconFilledFor(e,filled),
                            ()=>{canvas.RecordChange("Auto Button Icon");e.Icon="";repaint?.Invoke();},
                            name=>{
                                if(canvas.SelectionCount!=1||!canvas.IsSelected(e)||e.Icon==name)return;
                                canvas.RecordChange("Select Button Icon");e.Icon=name;repaint?.Invoke();
                            });
                        e.IconPosition=(MaterialSymbolPosition)ModularUIEffects.DesignerDropdown.EnumPopup("Icon Position",e.IconPosition);
                        e.IconScale=EditorGUILayout.Slider("Icon Size",e.IconScale,.2f,.85f);
                        e.IconOffset=EditorGUILayout.Vector2Field("Icon Offset (X, Y)",e.IconOffset);
                        var previousIcon=e.IconPreset;var previousCustom=e.IconCustomPalette;
                        EditorPaletteSelector.Draw("Icon Palette",ref e.IconPreset,ref e.IconCustomPalette,false);
                        if(previousIcon!=e.IconPreset||previousCustom!=e.IconCustomPalette)
                        {
                            e.CustomIconColor=e.IconPreset==BakedPalette.Custom&&e.IconCustomPalette!=null;
                            if(e.CustomIconColor)e.IconColor=e.IconCustomPalette.accent;
                        }
                        ColorOverride("Icon Color",ref e.CustomIconColor,ref e.IconColor);
                    }
                }
            }
            if(ModularUIComposite.Supports(e.Kind))
            {
                if(!bound||e.EditChildImagesAllowed)DrawChildImages(e,canvas,repaint);
                else EditorGUILayout.HelpBox("Child images are controlled by a custom layout. Existing children are protected.",MessageType.None);
            }
        }
        void DrawChildImages(ScreenElement element,ScreenDesignerCanvas canvas,Action repaint)
        {
            EditorGUILayout.Space(5);EditorGUILayout.LabelField("Child Images / Icons",EditorStyles.boldLabel);
            var entries=element.ChildImages;
            int count=entries?.Count??0;
            using(new EditorGUI.DisabledScope(count>=ModularUIComposite.MaxChildImages))
                if(GUILayout.Button("Add Child Image"))
                {
                    canvas.RecordChange("Add Child Image");if(entries==null)element.ChildImages=entries=new System.Collections.Generic.List<ScreenChildImage>();
                    entries.Add(new ScreenChildImage());childIndex=entries.Count-1;repaint?.Invoke();return;
                }
            if(count==0)return;
            childIndex=Mathf.Clamp(childIndex,0,count-1);
            var names=entries.Select((item,i)=>(i+1)+". "+(item.UseSprite?(item.Sprite?item.Sprite.name:"Choose sprite"):item.Symbol)).ToArray();
            childIndex=ModularUIEffects.DesignerDropdown.Popup("Child",childIndex,names);
            if(GUILayout.Button("Remove Selected Child"))
            {canvas.RecordChange("Remove Child Image");entries.RemoveAt(childIndex);childIndex=Mathf.Max(0,childIndex-1);repaint?.Invoke();return;}
            var child=entries[childIndex].Copy();
            child.UseSprite=ModularUIEffects.DesignerDropdown.Popup("Source",child.UseSprite?1:0,new[]{"Google Icon","Sprite Asset"})==1;
            if(child.UseSprite)child.Sprite=(Sprite)EditorGUILayout.ObjectField("Sprite",child.Sprite,typeof(Sprite),false);
            else
            {
                child.Style=(MaterialSymbolStyle)ModularUIEffects.DesignerDropdown.EnumPopup("Icon Style",child.Style);
                child.Filled=EditorGUILayout.Toggle("Filled",child.Filled);
                // Keep the actual entry reference, not the temporary editable copy, in the popup callback.
                var target=entries[childIndex];
                childIconPicker.Draw(child.Symbol,child.Symbol!="home",child.Style,child.Filled,
                    ()=>child.Symbol="home",
                    name=>{
                        if(canvas.SelectionCount!=1||!canvas.IsSelected(element)||element.ChildImages==null||
                            !element.ChildImages.Contains(target)||target.UseSprite||target.Symbol==name)return;
                        canvas.RecordChange("Select Child Icon");target.Symbol=name;repaint?.Invoke();
                    });
                var beforePreset=child.Preset;var beforeCustom=child.CustomPalette;
                EditorPaletteSelector.Draw("Icon Palette",ref child.Preset,ref child.CustomPalette,false);
                if(beforePreset!=child.Preset||beforeCustom!=child.CustomPalette)child.Tint=child.Preset==BakedPalette.Custom&&child.CustomPalette!=null?child.CustomPalette.accent:Color.white;
            }
            var bounds=child.Bounds;
            bounds.position=EditorGUILayout.Vector2Field("Position (X, Y)",bounds.position);
            bounds.size=EditorGUILayout.Vector2Field("Size (W, H)",bounds.size);
            child.Bounds=ScreenAppearance.Clamp(bounds);
            child.Tint=EditorGUILayout.ColorField("Tint",child.Tint);
            if(!ScreenChildImages.Same(new System.Collections.Generic.List<ScreenChildImage>{entries[childIndex]},new System.Collections.Generic.List<ScreenChildImage>{child}))
            {canvas.RecordChange("Edit Child Image");entries[childIndex]=child;repaint?.Invoke();}
        }
        static void DrawButtonParts(ScreenLayout layout,ScreenDesignerCanvas canvas,ScreenFinish fallback,Action repaint)
        {
            int texts=layout.Elements.Count(e=>canvas.IsSelected(e)&&ScreenAppearance.CanEditButtonText(e));
            int backgrounds=layout.Elements.Count(e=>canvas.IsSelected(e)&&ScreenAppearance.CanEditIconBackground(e));
            if(texts+backgrounds==0)return;
            EditorGUILayout.LabelField("Selected Buttons",EditorStyles.boldLabel);
            DrawPart("Text",0,texts,layout,canvas,fallback,repaint);
            DrawPart("Fill",1,backgrounds,layout,canvas,fallback,repaint);
            DrawPart("Outline",2,backgrounds,layout,canvas,fallback,repaint);
        }
        static void DrawPart(string label,int part,int count,ScreenLayout layout,ScreenDesignerCanvas canvas,ScreenFinish fallback,Action repaint)
        {
            if(count==0)return;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(label+" ("+count+")",GUILayout.Width(86));
            if(GUILayout.Button("Enable")){canvas.SetButtonPart(layout,part,true,fallback);repaint?.Invoke();}
            if(GUILayout.Button("Disable")){canvas.SetButtonPart(layout,part,false,fallback);repaint?.Invoke();}
            EditorGUILayout.EndHorizontal();
        }
        static void DrawArrangement(ScreenLayout layout,ScreenDesignerCanvas canvas,Action repaint)
        {
            EditorGUILayout.LabelField("Arrange Selection",EditorStyles.boldLabel);
            void Button(string label,ScreenLayoutOperation operation)
            {if(GUILayout.Button(label)){canvas.ApplyLayout(layout,operation);repaint?.Invoke();}}
            EditorGUILayout.BeginHorizontal();
            Button("Left",ScreenLayoutOperation.AlignLeft);Button("Center",ScreenLayoutOperation.AlignCenter);Button("Right",ScreenLayoutOperation.AlignRight);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            Button("Top",ScreenLayoutOperation.AlignTop);Button("Middle",ScreenLayoutOperation.AlignMiddle);Button("Bottom",ScreenLayoutOperation.AlignBottom);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            Button("Match Width",ScreenLayoutOperation.EqualWidth);Button("Match Height",ScreenLayoutOperation.EqualHeight);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Match largest selected size",EditorStyles.miniLabel);
            using(new EditorGUI.DisabledScope(canvas.SelectionCount<3))
            {
                EditorGUILayout.BeginHorizontal();
                Button("Space Horiz.",ScreenLayoutOperation.DistributeHorizontal);Button("Space Vert.",ScreenLayoutOperation.DistributeVertical);
                EditorGUILayout.EndHorizontal();
            }
            if(!string.IsNullOrEmpty(canvas.LayoutStatus))EditorGUILayout.HelpBox(canvas.LayoutStatus,MessageType.Info);
        }
        static void DrawActions(ScreenLayout layout,ScreenDesignerCanvas canvas,bool editMode,Action repaint)
        {
            bool allowed=layout.Elements.Exists(e=>canvas.IsSelected(e)&&e.Kind!=ScreenElementKind.Background);
            bool group=canvas.SelectionCount>1;
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!allowed))
            {
                if(GUILayout.Button(editMode?(group?"Duplicate Layouts":"Duplicate Layout"):(group?"Duplicate All":"Duplicate")))
                {canvas.Duplicate(layout);repaint?.Invoke();}
                if(GUILayout.Button(editMode?"Disable on Apply":group?"Delete All":"Delete"))
                {
                    canvas.Delete(layout);repaint?.Invoke();
                }
            }
            EditorGUILayout.EndHorizontal();
            // Existing-scene hierarchy is unchanged by draft reordering.
            if(editMode)return;
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!canvas.CanMoveLayer(layout,-1)))
                if(GUILayout.Button("Send Back")){canvas.MoveLayer(layout,-1);repaint?.Invoke();}
            using(new EditorGUI.DisabledScope(!canvas.CanMoveLayer(layout,1)))
                if(GUILayout.Button("Bring Forward")){canvas.MoveLayer(layout,1);repaint?.Invoke();}
            EditorGUILayout.EndHorizontal();
        }
    }
}
