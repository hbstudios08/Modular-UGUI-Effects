using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ModularUIEffects;

namespace ModularUISprites
{
    public static class SpriteGeneratorValidation
    {
        internal static void ValidateShapeStyles()
        {
            var sizes=new[]{new Vector3(64,64,0),new Vector3(128,128,20),new Vector3(192,96,46)};
            foreach(var size in sizes)
            {
                int w=(int)size.x,h=(int)size.y;
                var pixels=CanonicalShapeMasks.Pixels(w,h,size.z);
                var center=pixels[(h/2)*w+w/2];
                var border=pixels[(h/2)*w+2];
                var bevel=pixels[(h-7)*w+w/2];
                if(pixels.Length!=w*h||pixels[0].a!=0||center.a!=255||center.r!=255||center.g!=0||
                   border.a!=255||border.g<240||bevel.b==0)
                    throw new InvalidOperationException("Standard shape channel validation failed: "+size);
            }
            foreach(BakedAppearanceStyle style in Enum.GetValues(typeof(BakedAppearanceStyle)))
            {
                if(style==BakedAppearanceStyle.Custom)continue;
                var data=new UIBakedSprite.StyleData{fill=new Color(.3f,.6f,.45f,.7f),border=new Color(.8f,.4f,.2f,.8f),generatedPalette="Validation"};
                var fill=data.fill;var edge=data.border;data.fillGradient.bottom=fill;
                BakedAppearance.Apply(data,style);
                var copy=JsonUtility.FromJson<UIBakedSprite.StyleData>(JsonUtility.ToJson(data));
                if(copy.appearanceStyle!=style||copy.fill!=fill||copy.border!=edge||copy.generatedPalette!="Validation"||
                   copy.borderEnabled!=BakedAppearance.NeedsBorder(style)||copy.bevelLighting!=BakedAppearance.NeedsBevel(style))
                    throw new InvalidOperationException("Appearance style validation failed: "+style);
            }
            var legacy=new UIBakedSprite.StyleData();
            JsonUtility.FromJsonOverwrite("{\"version\":1}",legacy);
            if(legacy.appearanceStyle!=BakedAppearanceStyle.Custom||legacy.outlineOnly)
                throw new InvalidOperationException("Legacy style defaults changed.");
            GameObject test=null;
            try
            {
                test=new GameObject("Shape Style Validation",typeof(RectTransform),typeof(Image));
                test.hideFlags=HideFlags.HideAndDontSave;test.SetActive(false);
                var sprite=test.AddComponent<UIBakedSprite>();
                foreach(var builtin in new[]{BakedPalette.MetallicBlack,BakedPalette.LiquidGlass})
                {
                    var fill=new BakedGradient();var border=new BakedGradient();
                    BakedGradient.ApplyPalette(builtin,fill,border,out var top,out var rim);
                    bool glass=builtin==BakedPalette.LiquidGlass;
                    if(glass?(top.a>=1||top.a<=0||fill.bottom.a>=1||fill.mode!=BakedGradientMode.Vertical):
                        (top.a!=1||fill.bottom.a!=1||!fill.Metallic||!border.Metallic))
                        throw new InvalidOperationException("Invalid palette defaults: "+builtin);
                    foreach(ModularPaletteRole role in Enum.GetValues(typeof(ModularPaletteRole)))
                    {
                        string name=builtin.ToString()+role;
                        if(!ModularPresetLibrary.ApplyTintStyle(sprite,name)||sprite.SelectedPalette!=builtin||sprite.CurrentPreset!=name)
                            throw new InvalidOperationException("Missing or invalid preset: "+name);
                        var low=sprite.fillGradient.EvaluateFill(sprite.FillColor,Vector2.zero);
                        var high=sprite.fillGradient.EvaluateFill(sprite.FillColor,Vector2.one);
                        if(glass?(low.a<=0||high.a>=1||low.a>=high.a):(low.a!=1||high.a!=1))
                            throw new InvalidOperationException("Palette opacity mismatch: "+name);
                        if(role==ModularPaletteRole.Button && (sprite.FillColor!=top||sprite.BorderColor!=rim))
                            throw new InvalidOperationException("Palette Button defaults do not match: "+name);
                    }
                }
                var palette=new ModularUIColorPalette{name="ValidationPalette"};
                sprite.ImportStyleJson(palette.StyleJson(ModularPaletteRole.Button),palette.StyleName(ModularPaletteRole.Button));
                sprite.ApplyAppearanceStyle(BakedAppearanceStyle.Metallic);
                if(sprite.GeneratedPalette!=palette.name||sprite.CurrentPreset!="Metallic"||sprite.FillColor!=palette.primary)
                    throw new InvalidOperationException("Generated palette identity or style snapshot lost.");
                if(!sprite.TryRestoreClassicAppearance()||sprite.AppearanceStyle!=BakedAppearanceStyle.Custom||
                    sprite.CurrentPreset!=palette.StyleName(ModularPaletteRole.Button))
                    throw new InvalidOperationException("Original named style recovery failed.");
                sprite.FillAlpha=.62f;sprite.FillBrightness=1.35f;sprite.BorderStrength=.43f;
                string original=sprite.ExportStyleJson();
                sprite.ApplyAppearanceStyle(BakedAppearanceStyle.DeepBevel);
                sprite.ApplyAppearanceStyle(BakedAppearanceStyle.Glossy);
                if(!sprite.HasClassicAppearanceBackup||!sprite.TryRestoreClassicAppearance()||
                    original!=sprite.ExportStyleJson()||sprite.CurrentPreset!="Custom")
                    throw new InvalidOperationException("Original custom tint recovery failed.");
                sprite.ApplyAppearanceStyle(BakedAppearanceStyle.Metallic);
                sprite.SetOutlineStyle(true);
                sprite.ImportPaletteStyleJson(palette.StyleJson(ModularPaletteRole.Panel),palette.StyleName(ModularPaletteRole.Panel));
                if(!sprite.OutlineOnly||sprite.AppearanceStyle!=BakedAppearanceStyle.Metallic||sprite.GeneratedPalette!=palette.name)
                    throw new InvalidOperationException("Recoloring discarded the active appearance.");
                if(!sprite.TryRestoreClassicAppearance()||sprite.OutlineOnly||sprite.FillColor!=palette.surface||
                    sprite.CurrentPreset!=palette.StyleName(ModularPaletteRole.Panel))
                    throw new InvalidOperationException("Original tint restoration used a stale palette.");
            }
            finally{if(test)UnityEngine.Object.DestroyImmediate(test);}
        }
        internal static void Validate()
        {
            Texture2D t=null,sheet=null;
            try
            {
                var recipe=new SpriteRecipe{width=64,height=64,padding=8,cornerRadius=8,borderWidth=0,fill="Solid",color=Color.white};
                t=SpriteRendererCore.Generate(recipe);
                if(t.width!=64||t.height!=64||t.GetPixel(0,0).a>.01f||t.GetPixel(32,32).a<.95f)throw new InvalidOperationException("Sprite generation test failed.");
                var settings=new SpriteSheetSettings{frames=5,columns=3,gap=2,margin=2,animation="Rotation"};
                var layout=SpriteSheetLayout.Create(recipe,settings);
                if(layout.Rows!=2||layout.Width!=200||layout.Height!=134||layout.FrameRect(0).y<=layout.FrameRect(3).y)throw new InvalidOperationException("Sheet layout test failed.");
                sheet=SpriteSheetRenderer.Generate(recipe,settings);
                if(sheet.width!=layout.Width||sheet.height!=layout.Height)throw new InvalidOperationException("Sprite sheet generation test failed.");
                ValidateShapeStyles();
                Debug.Log("Modular UI Sprite Generator: shape, transparency, sheet layout and style data tests passed. Import/slicing still requires an actual asset export.");
            }
            catch(Exception e){Debug.LogException(e);}
            finally{if(t!=null)UnityEngine.Object.DestroyImmediate(t);if(sheet!=null)UnityEngine.Object.DestroyImmediate(sheet);}
        }
    }
}
