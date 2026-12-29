using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class UIBakedSpriteInspector
    {
        static string StyleDisplay(UIBakedSprite sprite)
        {
            if(sprite.OutlineOnly)return "Outline";
            string preset=sprite.CurrentPreset;
            if(sprite.AppearanceStyle!=BakedAppearanceStyle.Custom)
                return preset=="Custom"?"Custom (Universal)":"Universal "+BakedAppearance.Label(sprite.AppearanceStyle);
            var image=sprite.GetComponent<UnityEngine.UI.Image>();
            string classic=image?BakedAtlasPicker.ClassicLabel(image.sprite):null;
            if(classic!=null)return preset=="Custom"?classic+" (Custom)":classic;
            string generated=sprite.GeneratedPalette;
            if(!string.IsNullOrEmpty(generated)&&preset.StartsWith(generated+" ",System.StringComparison.Ordinal))
                return preset.Substring(generated.Length+1);
            return ObjectNames.NicifyVariableName(preset);
        }
        void AddAppearanceEntries(GenericMenu menu)
        {
            atlasPicker.AddClassicFinishes(menu,targets,ApplyClassicFinish);
            bool allOutline=true,allFilled=true;
            foreach(var obj in targets)
            {
                if(((UIBakedSprite)obj).OutlineOnly)allFilled=false;
                else allOutline=false;
            }
            if(atlasPicker.CanApplyStyle(targets,BakedAppearanceStyle.Custom,true))
                menu.AddItem(new GUIContent("Outline","Transparent center; existing baked border only."),allOutline,()=>ApplyOutline(true));
            else menu.AddDisabledItem(new GUIContent("Outline (needs border mask)"));
            if(allFilled)menu.AddDisabledItem(new GUIContent("Filled (already filled)"));
            else menu.AddItem(new GUIContent("Filled","Restore the existing fill and lighting."),false,()=>ApplyOutline(false));
            menu.AddSeparator("");
            foreach(BakedAppearanceStyle style in System.Enum.GetValues(typeof(BakedAppearanceStyle)))
            {
                if(style==BakedAppearanceStyle.Custom)continue;
                var selected=style;bool active=true;
                foreach(var obj in targets)
                {
                    var t=(UIBakedSprite)obj;
                    if(t.OutlineOnly||t.CurrentPreset!=BakedAppearance.Label(style))active=false;
                }
                var label="Universal Styles/"+BakedAppearance.Label(style);
                if(atlasPicker.CanApplyStyle(targets,style))
                    menu.AddItem(new GUIContent(label),active,()=>ApplyAppearance(selected));
                else menu.AddDisabledItem(new GUIContent(label+" (needs compatible mask)"));
            }
            menu.AddSeparator("");
        }
        void ApplyAppearance(BakedAppearanceStyle style)
        {
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Apply "+BakedAppearance.Label(style)+" Style");
            try
            {
                if(!atlasPicker.PrepareStyleMasks(targets,style))return;
                ApplyAppearanceToTargets(style);
            }
            finally{Undo.CollapseUndoOperations(group);serializedObject.Update();Repaint();}
        }
        void ApplyAppearanceToTargets(BakedAppearanceStyle style)
        {
            foreach(var obj in targets)
            {
                if(!obj)continue;
                var sprite=(UIBakedSprite)obj;var image=sprite.GetComponent<UnityEngine.UI.Image>();
                Undo.RecordObjects(new Object[]{sprite,image},"Apply Appearance Style");
                sprite.ApplyAppearanceStyle(style);Persist(sprite,image);
            }
        }
        sealed class ClassicTint
        {
            internal string json,name;
        }
        // The last named role is retained by universal style selection. Recover
        // that exact original palette recipe first, or a matching role baseline.
        static ClassicTint FindClassicTint(UIBakedSprite sprite)
        {
            string previous=sprite.AppliedStyleName;
            var role=GuessRole(sprite);
            if(!string.IsNullOrEmpty(sprite.GeneratedPalette))
            {
                var palette=ModularUIColorPalette.Load(sprite.GeneratedPalette);
                if(palette==null)return null;
                foreach(ModularPaletteRole r in System.Enum.GetValues(typeof(ModularPaletteRole)))
                    if(previous==palette.StyleName(r)){role=r;break;}
                return new ClassicTint{json=palette.StyleJson(role),name=palette.StyleName(role)};
            }
            var assets=ModularPresetLibrary.TintStyles(sprite.SelectedPalette);
            if(!string.IsNullOrEmpty(previous))
            {
                var matches=System.Array.FindAll(assets,a=>a.name==previous);
                if(matches.Length==1)return new ClassicTint{json=matches[0].text,name=matches[0].name};
                if(matches.Length>1)return null; // do not guess between duplicate custom presets
            }
            if(sprite.SelectedPalette==BakedPalette.Custom)return null;
            string baseline=sprite.SelectedPalette.ToString()+role;
            var fallback=System.Array.FindAll(assets,a=>a.name==baseline);
            return fallback.Length==1?new ClassicTint{json=fallback[0].text,name=fallback[0].name}:null;
        }
        void ApplyClassicFinish(Sprite source)
        {
            var sprites=System.Array.ConvertAll(targets,obj=>(UIBakedSprite)obj);
            var oldUniversal=System.Array.FindAll(sprites,s=>s&&s.AppearanceStyle!=BakedAppearanceStyle.Custom);
            var recipes=System.Array.ConvertAll(oldUniversal,s=>FindClassicTint(s));
            int available=0;
            for(int i=0;i<oldUniversal.Length;i++)if(oldUniversal[i].HasClassicAppearanceBackup||recipes[i]!=null)available++;
            bool restore=false;
            if(oldUniversal.Length>0&&available>0)
            {
                string note=available==oldUniversal.Length?"":" "+(oldUniversal.Length-available)+" object(s) have no matching palette preset and will retain their current tint.";
                int choice=EditorUtility.DisplayDialogComplex("Restore original finish",
                    "The previous Universal Style changed the tint, border and lighting controls. Restore the saved pre-universal tint, or the last named palette recipe/matching role baseline on "+available+" object(s) to recover the original look? This replaces their current tint/effect edits, but is Undoable."+note,
                    "Restore palette look","Cancel","Keep current tint");
                if(choice==1)return;
                restore=choice==0;
            }
            else if(oldUniversal.Length>0&&!EditorUtility.DisplayDialog("Original finish",
                "No matching original palette recipe was found. The original mask will be restored, but the current tint and lighting will be kept. Choose a Palette Style manually if needed.",
                "Use original mask","Cancel"))return;

            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Apply Original Mask Finish");
            try
            {
                atlasPicker.AssignFinish(targets,source);
                foreach(var sprite in sprites)
                {
                    if(!sprite)continue;
                    var image=sprite.GetComponent<UnityEngine.UI.Image>();
                    if(!image)continue;
                    Undo.RecordObjects(new Object[]{sprite,image},"Apply Original Mask Finish");
                    int index=System.Array.IndexOf(oldUniversal,sprite);
                    var recipe=index>=0?recipes[index]:null;
                    bool restored=restore&&sprite.TryRestoreClassicAppearance();
                    if(!restored)
                    {
                        if(restore&&recipe!=null)sprite.ImportStyleJson(recipe.json,recipe.name);
                        else sprite.UseClassicAppearance();
                    }
                    Persist(sprite,image);
                }
            }
            finally{Undo.CollapseUndoOperations(group);serializedObject.Update();Repaint();}
        }
        void ApplyOutline(bool value)
        {
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName(value?"Apply Outline Style":"Restore Filled Style");
            try
            {
                if(value&&!atlasPicker.PrepareStyleMasks(targets,BakedAppearanceStyle.Custom,true))return;
                Undo.RecordObjects(targets,value?"Apply Outline Style":"Restore Filled Style");
                foreach(var obj in targets)
                {
                    if(!obj)continue;
                    var sprite=(UIBakedSprite)obj;
                    var image=sprite.GetComponent<UnityEngine.UI.Image>();
                    if(!image)continue;
                    Undo.RecordObject(image,value?"Apply Outline Style":"Restore Filled Style");
                    sprite.SetOutlineStyle(value);
                    if(value)SlicedOutlineOptimizer.TryOptimize(sprite);
                    Persist(sprite,image);
                }
            }
            finally{Undo.CollapseUndoOperations(group);serializedObject.Update();Repaint();}
        }
    }
}
