using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
using ModularUISprites;

namespace ModularUIEffects
{
    internal sealed class BakedAtlasPicker
    {
        const string DefaultAtlas = "Assets/ModularUIAtlases/BakedMasks.spriteatlasv2";
        string selectedPath;
        readonly Dictionary<string, Sprite[]> catalog = new Dictionary<string, Sprite[]>();
        readonly Dictionary<string, Sprite[]> geometryCatalog = new Dictionary<string, Sprite[]>();
        bool dirty = true;

        public void Invalidate() { dirty = true; }

        static bool IsMask(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            return imp != null && imp.textureType == TextureImporterType.Sprite && !imp.sRGBTexture &&
                !imp.alphaIsTransparency && imp.textureCompression == TextureImporterCompression.Uncompressed &&
                (path.EndsWith("_TintMask.png", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith("Assets/ModularUIAtlases/DefaultSprites/Masks/", StringComparison.Ordinal));
        }

        static bool IsNormal(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            return imp != null && imp.textureType == TextureImporterType.Sprite && imp.sRGBTexture;
        }

        internal static Dictionary<string, Sprite[]> Discover(bool masks)
        {
            var result = new Dictionary<string, Sprite[]>();
            var paths = AssetDatabase.FindAssets("t:SpriteAtlas").Concat(AssetDatabase.FindAssets("t:SpriteAtlasAsset"))
                .Select(AssetDatabase.GUIDToAssetPath).Distinct();
            foreach (var path in paths)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
                if (!atlas) continue;
                var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
                if ((importer != null ? importer.textureSettings.sRGB : atlas.GetTextureSettings().sRGB) == masks) continue;
                var sprites = new HashSet<Sprite>();
                foreach (var packable in atlas.GetPackables())
                {
                    if (!packable) continue;
                    var p = AssetDatabase.GetAssetPath(packable);
                    if (packable is Sprite single)
                    {
                        if (masks ? IsMask(p) : IsNormal(p)) sprites.Add(single);
                        continue;
                    }
                    var files = AssetDatabase.IsValidFolder(p)
                        ? AssetDatabase.FindAssets("t:Texture2D", new[] { p }).Select(AssetDatabase.GUIDToAssetPath)
                        : new[] { p };
                    foreach (var file in files)
                        if (masks ? IsMask(file) : IsNormal(file))
                            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>()) sprites.Add(sprite);
                }
                if (sprites.Count == 0) continue;
                result[path] = sprites.OrderBy(s => s.name, StringComparer.OrdinalIgnoreCase).ThenBy(s => AssetDatabase.GetAssetPath(s)).ToArray();
            }
            return result;
        }

        void Refresh()
        {
            if (!dirty) return;
            dirty = false;
            catalog.Clear(); geometryCatalog.Clear();
            foreach (var entry in Discover(true)) catalog.Add(entry.Key, entry.Value);
        }

        public void Draw(UnityEngine.Object[] targets)
        {
            Refresh();
            var images = targets.OfType<UIBakedSprite>().Select(t => t.GetComponent<Image>()).Where(i => i != null).ToArray();
            if (images.Length == 0) return;
            var first = images[0].sprite;
            bool mixed = images.Any(i => i.sprite != first);
            if (selectedPath == null || !catalog.ContainsKey(selectedPath))
                selectedPath = catalog.Keys.FirstOrDefault(p => !mixed && catalog[p].Contains(first)) ??
                    (catalog.ContainsKey(DefaultAtlas) ? DefaultAtlas : catalog.Keys.OrderBy(p => p).FirstOrDefault());
            using (new EditorGUILayout.VerticalScope())
            {
                if (catalog.Count == 0)
                    EditorGUILayout.HelpBox("Create default UI atlases from Tools > Modular UI > Create Default UI Atlases.", MessageType.Info);
                else
                {
                    var paths = catalog.Keys.OrderBy(p => p).ToArray();
                    int index = Array.IndexOf(paths, selectedPath);
                    int next = ModularUIEffects.DesignerDropdown.Popup("Atlas", Mathf.Max(0, index), paths.Select(p => p.Substring(p.LastIndexOf('/') + 1) + (paths.Count(other => other.Substring(other.LastIndexOf('/') + 1) == p.Substring(p.LastIndexOf('/') + 1)) > 1 ? " — " + p : "")).ToArray());
                    bool atlasChanged = paths[next] != selectedPath;
                    selectedPath = paths[next];
                    var sprites = catalog[selectedPath];
                    if (atlasChanged && sprites.Length > 0 && (mixed || !sprites.Contains(first)))
                    {
                        var choices=SelectedShapeChoices();
                        var preferred=choices.FirstOrDefault(s=>Geometry(s)==Geometry(first))??
                            choices.FirstOrDefault(s=>Geometry(s)=="Rounded Rectangle")??choices.First();
                        SelectShape(images,preferred);
                        first=images[0].sprite;
                        mixed = false;
                    }
                    if (images.Any(i => i.overrideSprite != i.sprite && i.overrideSprite != null))
                        EditorGUILayout.HelpBox("An Image override sprite is active. Selecting a shape clears the current override. Selectable Sprite Swap can set it again.", MessageType.Info);
                    if (!mixed && first && !sprites.Contains(first)) EditorGUILayout.LabelField("Current sprite is outside selected atlas", EditorStyles.miniLabel);

                }

            }
        }

        // Only known toolkit-owned mask paths are grouped. A custom sprite called
        // "SoftButton" elsewhere retains its own independent geometry.
        static bool DefaultMask(Sprite sprite)
        {
            if(!sprite)return false;
            string path=AssetDatabase.GetAssetPath(sprite);
            return !string.IsNullOrEmpty(path)&&string.Equals(System.IO.Path.GetDirectoryName(path).Replace('\\','/'),CanonicalShapeMasks.Folder,StringComparison.Ordinal)
                &&path.EndsWith("_TintMask.png",StringComparison.OrdinalIgnoreCase);
        }
        static string MaskName(Sprite sprite)
        {
            if(!sprite)return "";
            string name=DefaultMask(sprite)?System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(sprite)):sprite.name;
            return name.EndsWith("_TintMask",StringComparison.OrdinalIgnoreCase)?name.Substring(0,name.Length-9):name;
        }
        static string Geometry(Sprite sprite)
        {
            if(!sprite)return "None";
            if(DefaultMask(sprite))
            {
                string maskName=MaskName(sprite);
                if(IsCircleOutlineVariant(maskName))return "Circle";
                switch(maskName)
                {
                    case CanonicalShapeMasks.Rectangle:case "Rectangle":case "RectangleOutline":return "Rectangle";
                    case CanonicalShapeMasks.RoundedRectangle:case "RoundedRectangle":case "SoftButton":case "RoundedBevelButton":
                    case "InputField":case "SoftPanel":case "FramedPanel":case "RoundedOutline":return "Rounded Rectangle";
                    case CanonicalShapeMasks.Pill:case "Pill":case "PillButton":return "Pill";
                    case "CircleButton":case "OutlinedCircle":case "Circle":return "Circle";
                    case "CircleRing":return "Ring";
                    case "ArcRing":return "Arc Ring";
                    case "DropdownArrow":return "Arrow";
                    case "Checkmark":return "Checkmark";
                }
            }
            // Asset identity also distinguishes sprite sub-assets in the same texture.
            // Avoid Unity's obsolete instance-ID API in newer editor versions.
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId)
                && !string.IsNullOrEmpty(guid))
                return "Custom:" + guid + ":" + localId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return "Custom:Transient:" + sprite.GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        static bool IsCircleOutlineVariant(string name)
        {
            if(string.IsNullOrEmpty(name)||!name.StartsWith("CircleOutline_",StringComparison.Ordinal))return false;
            return name.EndsWith("px",StringComparison.Ordinal);
        }
        static bool IsCircleOutlineSource(Sprite sprite)
        {
            if(!DefaultMask(sprite))return false;
            string name=MaskName(sprite);
            return name=="CircleButton"||name=="OutlinedCircle"||IsCircleOutlineVariant(name);
        }
        static int CircleOutlineWidth(Sprite sprite)
        {
            if(!IsCircleOutlineSource(sprite))return 0;
            string name=MaskName(sprite);
            if(name=="CircleButton"||name=="OutlinedCircle")return 6;
            string number=name.Substring("CircleOutline_".Length,name.Length-"CircleOutline_".Length-2);
            return int.TryParse(number,out int width)?width:0;
        }
        internal bool SupportsCircleOutlineThickness(UnityEngine.Object[] targets)
        {
            var selected=targets.OfType<UIBakedSprite>().ToArray();
            return selected.Length>0&&selected.All(t=>t&&t.OutlineOnly&&t.GetComponent<Image>()&&IsCircleOutlineSource(t.GetComponent<Image>().sprite));
        }
        internal int CurrentCircleOutlineThickness(UnityEngine.Object[] targets,out bool mixed)
        {
            var widths=targets.OfType<UIBakedSprite>().Select(t=>CircleOutlineWidth(t.GetComponent<Image>()?t.GetComponent<Image>().sprite:null)).Distinct().ToArray();
            mixed=widths.Length>1;
            return widths.Length==1?widths[0]:6;
        }
        internal bool CircleOutlineThicknessSpritesReady
        {
            get
            {
                foreach(int width in DefaultUIAtlasCreator.CircleOutlineThicknesses)
                    if(!AssetDatabase.LoadAssetAtPath<Sprite>(DefaultUIAtlasCreator.CircleOutlinePath(width)))return false;
                return AssetDatabase.LoadAssetAtPath<Sprite>(DefaultUIAtlasCreator.RootForEditor+"/Masks/CircleButton_TintMask.png")!=null;
            }
        }
        internal void CreateCircleOutlineThicknessSprites()
        {
            DefaultUIAtlasCreator.CreateCircleOutlineVariants();
            Invalidate();
        }
        internal void ApplyCircleOutlineThickness(UnityEngine.Object[] targets,int thickness)
        {
            string path=thickness==6
                ?DefaultUIAtlasCreator.RootForEditor+"/Masks/CircleButton_TintMask.png"
                :DefaultUIAtlasCreator.CircleOutlinePath(thickness);
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite)
            {
                EditorUtility.DisplayDialog("Circle outline sprites missing","Create Default UI Atlases first to generate the pre-baked circle outline thickness sprites.","OK");
                return;
            }
            var images=targets.OfType<UIBakedSprite>().Select(t=>t.GetComponent<Image>()).Where(i=>i).ToArray();
            if(images.Length>0)Assign(images,sprite);
            Invalidate();
        }
        static string ShapeLabel(Sprite sprite)
        {
            string geometry=Geometry(sprite);
            return geometry.StartsWith("Custom:",StringComparison.Ordinal)?ObjectNames.NicifyVariableName(MaskName(sprite)):geometry;
        }
        static int Preference(Sprite sprite)
        {
            string name=MaskName(sprite);
            if(IsCircleOutlineVariant(name))return 3;
            switch(name)
            {
                case CanonicalShapeMasks.Rectangle:case CanonicalShapeMasks.RoundedRectangle:case CanonicalShapeMasks.Pill:return 0;
                case "CircleButton":case "CircleRing":case "ArcRing":case "SoftButton":case "PillButton":case "Rectangle":return 1;
                default:return 2;
            }
        }
        static Sprite[] ShapeChoices(Sprite[] sprites) => sprites.Where(s=>s).GroupBy(Geometry)
            .Select(g=>g.OrderBy(Preference).First()).OrderBy(s=>Geometry(s).StartsWith("Custom:",StringComparison.Ordinal)?1:0)
            .ThenBy(ShapeLabel,StringComparer.OrdinalIgnoreCase).ToArray();
        Sprite[] SelectedSprites()
        {
            Refresh();
            return selectedPath!=null&&catalog.TryGetValue(selectedPath,out var choices)?choices:Array.Empty<Sprite>();
        }
        Sprite[] SelectedShapeChoices()
        {
            var sprites=SelectedSprites();
            if(selectedPath==null||sprites.Length==0)return Array.Empty<Sprite>();
            if(!geometryCatalog.TryGetValue(selectedPath,out var choices))
                geometryCatalog[selectedPath]=choices=ShapeChoices(sprites);
            return choices;
        }
        static bool HasChannels(Sprite sprite,bool border,bool bevel)
        {
            if(!sprite)return false;
            if(!border&&!bevel)return true;
            // Custom masks are not inspected or regenerated. Their author controls
            // which RGB roles exist, so generic styles remain available for them.
            if(!DefaultMask(sprite)||Geometry(sprite).StartsWith("Custom:",StringComparison.Ordinal))return true;
            string name=MaskName(sprite);
            if(IsCircleOutlineVariant(name))return true;
            switch(name)
            {
                case CanonicalShapeMasks.Rectangle:case CanonicalShapeMasks.RoundedRectangle:case CanonicalShapeMasks.Pill:
                case "SoftButton":case "RoundedBevelButton":case "PillButton":case "CircleButton":
                case "FramedPanel":case "CircleRing":case "ArcRing":return true;
                case "InputField":case "OutlinedCircle":return !bevel;
                case "SoftPanel":return !border;
                default:return false;
            }
        }
        Sprite FindCompatible(Sprite sprite,bool border,bool bevel)
        {
            if(HasChannels(sprite,border,bevel))return sprite;
            return SelectedSprites().Where(s=>Geometry(s)==Geometry(sprite)&&HasChannels(s,border,bevel)).OrderBy(Preference).FirstOrDefault();
        }
        Sprite PreferredStyleSource(Sprite sprite,bool border,bool bevel)
        {
            if(DefaultMask(sprite))
            {
                // On an explicit universal-style choice use the standard geometry
                // when available (not the old mask's baked shadow/bevel treatment).
                var standard=SelectedSprites().Where(s=>DefaultMask(s)&&Geometry(s)==Geometry(sprite)&&
                    (Preference(s)==0 || MaskName(s)=="CircleButton" || MaskName(s)=="CircleRing" || MaskName(s)=="ArcRing")&&HasChannels(s,border,bevel))
                    .OrderBy(Preference).FirstOrDefault();
                if(standard)return standard;
            }
            return FindCompatible(sprite,border,bevel);
        }
        internal bool CanApplyStyle(UnityEngine.Object[] targets,BakedAppearanceStyle style,bool outline=false)
        {
            bool border=outline||BakedAppearance.NeedsBorder(style),bevel=!outline&&BakedAppearance.NeedsBevel(style);
            if(!border&&!bevel)return true;
            return targets.OfType<UIBakedSprite>().All(t=>FindCompatible(t.GetComponent<Image>().sprite,border,bevel));
        }
        internal bool PrepareStyleMasks(UnityEngine.Object[] targets,BakedAppearanceStyle style,bool outline=false)
        {
            bool border=outline||BakedAppearance.NeedsBorder(style),bevel=!outline&&BakedAppearance.NeedsBevel(style);
            var images=targets.OfType<UIBakedSprite>().Select(t=>t.GetComponent<Image>()).Where(i=>i).ToArray();
            var replacements=images.Select(i=>outline?FindCompatible(i.sprite,border,bevel):PreferredStyleSource(i.sprite,border,bevel)).ToArray();
            if(replacements.Any(s=>!s))
            {
                EditorUtility.DisplayDialog("Style unavailable","This shape has no compatible baked border or bevel data. Run Safe Migration to create the reusable default masks, or use a compatible custom mask.","OK");
                return false;
            }
            for(int i=0;i<images.Length;i++)if(images[i].sprite!=replacements[i])Assign(new[]{images[i]},replacements[i]);
            return true;
        }

        public void DrawShape(Rect rect, UnityEngine.Object[] targets)
        {
            var images = targets.OfType<UIBakedSprite>().Select(t => t.GetComponent<Image>()).Where(i => i != null).ToArray();
            if(images.Length==0)return;
            var first=images[0].sprite;
            bool mixed=images.Any(i=>Geometry(i.sprite)!=Geometry(first));
            var sprites=SelectedShapeChoices();
            string label=mixed?"Mixed":ShapeLabel(first);
            if(GUI.Button(rect,new GUIContent("Shape: "+label,"Geometry only; choose a finish in Style."),EditorStyles.popup))
            {
                var menu=new GenericMenu();
                if(sprites.Length==0)menu.AddDisabledItem(new GUIContent("No compatible masks"));
                foreach(var sprite in sprites)
                {
                    var choice=sprite;
                    string name=Geometry(sprite).StartsWith("Custom:",StringComparison.Ordinal)?"Custom/"+ShapeLabel(sprite):ShapeLabel(sprite);
                    if(sprites.Count(s=>ShapeLabel(s)==ShapeLabel(sprite))>1&&Geometry(sprite).StartsWith("Custom:",StringComparison.Ordinal))
                        name+=" ("+AssetDatabase.GetAssetPath(sprite).Replace('/','\u2215')+")";
                    menu.AddItem(new GUIContent(name),!mixed&&Geometry(first)==Geometry(choice),()=>SelectShape(images,choice));
                }
                menu.ShowAsContext();
            }
        }
        void SelectShape(Image[] images,Sprite choice)
        {
            if(!choice || images.All(i=>Geometry(i.sprite)==Geometry(choice)&&SelectedSprites().Contains(i.sprite)))return;
            // Ensure known default geometry has the channels necessary for each
            // current generic style. Do not silently make an outlined graphic vanish.
            var replacements=new Sprite[images.Length];bool reset=false;
            for(int i=0;i<images.Length;i++)
            {
                var tint=images[i].GetComponent<UIBakedSprite>();
                bool border=tint&&(tint.OutlineOnly||BakedAppearance.NeedsBorder(tint.AppearanceStyle));
                bool bevel=tint&&!tint.OutlineOnly&&BakedAppearance.NeedsBevel(tint.AppearanceStyle);
                var source=choice;
                if(tint&&tint.AppearanceStyle==BakedAppearanceStyle.Custom&&!tint.OutlineOnly&&DefaultMask(choice))
                    source=FindClassicForShape(images[i].sprite,choice)??choice;
                replacements[i]=FindCompatible(source,border,bevel);
                if(!replacements[i])reset=true;
            }
            if(reset&&!EditorUtility.DisplayDialog("Change shape","The selected geometry does not have the channels required by the current style. Switch the affected graphics to Flat?","Use Flat","Cancel"))return;
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Change Modular UI Shape");
            try
            {
                for(int i=0;i<images.Length;i++)
                {
                    if(!replacements[i])
                    {
                        var tint=images[i].GetComponent<UIBakedSprite>();
                        Undo.RecordObjects(new UnityEngine.Object[]{tint,images[i]},"Use Flat Style");
                        tint.ApplyAppearanceStyle(BakedAppearanceStyle.Flat);
                        EditorUtility.SetDirty(tint);PrefabUtility.RecordPrefabInstancePropertyModifications(tint);
                        EditorUtility.SetDirty(images[i]);PrefabUtility.RecordPrefabInstancePropertyModifications(images[i]);
                    }
                    Assign(new[]{images[i]},replacements[i]?replacements[i]:choice);
                }
            }
            finally{Undo.CollapseUndoOperations(group);}
        }
        // The original masks are finishes, not approximations of universal effects.
        // These labels are derived from assets, so existing objects/prefabs are
        // recognized without changing serialized appearance or sprite references.
        internal static string ClassicLabel(Sprite sprite)
        {
            if(!DefaultMask(sprite))return null;
            switch(MaskName(sprite))
            {
                case "SoftButton":case "PillButton":case "CircleButton":return "Soft Bevel";
                case "RoundedBevelButton":return "Deep Bevel";
                case "SoftPanel":return "Soft Panel";
                case "FramedPanel":return "Framed";
                case "InputField":return "Thin Border";
                case "OutlinedCircle":return "Solid Border";
                case "Rectangle":return "Flat";
                default:return null;
            }
        }
        Sprite FindClassicForShape(Sprite current,Sprite choice)
        {
            string geometry=Geometry(choice),previous=ClassicLabel(current);
            var variants=SelectedSprites().Where(s=>Geometry(s)==geometry&&ClassicLabel(s)!=null);
            if(previous!=null)
            {
                var match=variants.FirstOrDefault(s=>ClassicLabel(s)==previous);
                if(match)return match;
            }
            // Standard default for a new shape when using original/palette styles.
            string preferred=geometry=="Rectangle"?"Flat":"Soft Bevel";
            return variants.FirstOrDefault(s=>ClassicLabel(s)==preferred);
        }
        internal void AddClassicFinishes(GenericMenu menu,UnityEngine.Object[] targets,Action<Sprite> apply)
        {
            var images=targets.OfType<UIBakedSprite>().Select(t=>t.GetComponent<Image>()).Where(i=>i).ToArray();
            if(images.Length==0||images.Any(i=>Geometry(i.sprite)!=Geometry(images[0].sprite)))return;
            string geometry=Geometry(images[0].sprite);
            foreach(var sprite in SelectedSprites().Where(s=>Geometry(s)==geometry&&ClassicLabel(s)!=null)
                .OrderBy(s=>ClassicLabel(s),StringComparer.OrdinalIgnoreCase))
            {
                var choice=sprite;
                string label=ClassicLabel(choice);
                bool active=images.All(i=>i.sprite==choice&&i.GetComponent<UIBakedSprite>().AppearanceStyle==BakedAppearanceStyle.Custom&&!i.GetComponent<UIBakedSprite>().OutlineOnly);
                menu.AddItem(new GUIContent(label,"Original mask: "+MaskName(choice)+". Keeps original baked geometry and palette settings."),active,()=>apply(choice));
            }
        }
        internal void AssignFinish(UnityEngine.Object[] targets,Sprite sprite)
        {
            var images=targets.OfType<UIBakedSprite>().Select(t=>t.GetComponent<Image>()).Where(i=>i&&i.sprite!=sprite).ToArray();
            if(images.Length>0)Assign(images,sprite);
        }

        static void Assign(Image[] images, Sprite sprite)
        {
            if (!sprite) return;
            Undo.RecordObjects(images, "Apply Atlas Shape");
            foreach (var image in images)
            {
                if (!image) continue;
                var owner=image.GetComponent<ModularUIImage>();
                var tint=image.GetComponent<UIBakedSprite>();
                if(tint)Undo.RecordObject(tint,"Apply Atlas Shape");
                if(owner && owner.Initialized)ModularUIImageInspector.Record(owner,"Apply Atlas Shape");
                bool previousCircular=ModularUIRangeControl.IsRadialShape(image.sprite);
                image.overrideSprite = null;
                var serializedImage = new SerializedObject(image);
                serializedImage.Update();
                var source = serializedImage.FindProperty("m_Sprite");
                if (source != null)
                {
                    source.objectReferenceValue = sprite;
                    serializedImage.ApplyModifiedProperties();
                }
                image.sprite = sprite;
                if (image.type == Image.Type.Simple || image.type == Image.Type.Sliced)
                    image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                if(previousCircular || ModularUIRangeControl.IsRadialShape(sprite))image.preserveAspect=ModularUIRangeControl.IsRadialShape(sprite);
                image.SetAllDirty();
                if(tint){tint.RestoreOutlineCenterIfIncompatible();tint.Refresh();}
                if(owner && owner.Initialized && owner.ResolveMode()!=ModularImageMode.LiveEffects)
                {
                    owner.CaptureCurrentSource();owner.Refresh();
                    ModularUIImageInspector.Persist(owner);
                }
                if(tint)
                {
                    SlicedOutlineOptimizer.TryOptimize(tint);
                    EditorUtility.SetDirty(tint);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tint);
                }
                EditorUtility.SetDirty(image);
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            }
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
