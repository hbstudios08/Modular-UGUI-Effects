using System;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    public static class SpriteGeneratorValidation
    {
        [MenuItem("Tools/Modular UI/Validate Generator Installation")]
        static void Validate()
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
                Debug.Log("Modular UI Sprite Generator: shape, transparency and sheet layout tests passed. Import/slicing still requires an actual asset export.");
            }
            catch(Exception e){Debug.LogException(e);}
            finally{if(t!=null)UnityEngine.Object.DestroyImmediate(t);if(sheet!=null)UnityEngine.Object.DestroyImmediate(sheet);}
        }
    }
}
