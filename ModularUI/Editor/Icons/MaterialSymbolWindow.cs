using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed class MaterialSymbolWindow : EditorWindow
    {
        [SerializeField] MaterialSymbolStyle style;
        [SerializeField] bool filled,autoAtlas=true,arrangeLabel=true;
        [SerializeField] string query="",selected="home";
        [SerializeField] Color tint=Color.white;
        [SerializeField] int sizeIndex=1,displaySize=48;
        [SerializeField] MaterialSymbolPosition position;
        [SerializeField] float iconScale=.64f;
        string[] results=Array.Empty<string>();string filterKey,previewKey,status;
        Texture2D preview;
        Texture2D[] thumbnails=Array.Empty<Texture2D>();
        GUIContent[] tileContent=Array.Empty<GUIContent>();
        string tileKey;
        Vector2 scroll;
        int page;
        const int PageSize=30;
        static readonly int[] Sizes={64,128,256};
        [MenuItem("ModularUI/Icon Library",false,42)]
        public static void Open()
        {
            var w=GetWindow<MaterialSymbolWindow>("Icon Library");w.minSize=new Vector2(440,550);w.Show();
        }
        void OnEnable(){Selection.selectionChanged+=Repaint;}
        void OnDisable(){Selection.selectionChanged-=Repaint;ClearPreview();ClearTiles();}
        void ClearPreview(){if(preview)DestroyImmediate(preview);preview=null;previewKey=null;}
        void ClearTiles(){foreach(var t in thumbnails)if(t)DestroyImmediate(t);thumbnails=Array.Empty<Texture2D>();tileContent=Array.Empty<GUIContent>();tileKey=null;}
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            try{DrawWindow();}finally{EditorGUILayout.EndScrollView();}
        }
        void DrawWindow()
        {
            EditorGUILayout.LabelField("Google Material Symbols",EditorStyles.largeLabel);
            style=(MaterialSymbolStyle)ModularUIEffects.DesignerDropdown.EnumPopup("Style",style);
            filled=EditorGUILayout.Toggle("Filled",filled);
            query=EditorGUILayout.TextField("Search",query);
            var key=style+"|"+filled+"|"+query;
            try
            {
                var catalog=MaterialSymbolCatalog.Load(style,filled);
                if(filterKey!=key)
                {
                    filterKey=key;page=0;
                    var terms=query.Replace('_',' ').Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                    results=catalog.Names.Where(n=>terms.All(t=>n.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
                }
                int pages=Mathf.Max(1,(results.Length+PageSize-1)/PageSize);page=Mathf.Clamp(page,0,pages-1);
                EditorGUILayout.BeginHorizontal();
                using(new EditorGUI.DisabledScope(page==0)){if(GUILayout.Button("Previous",GUILayout.Width(76)))page--;}
                GUILayout.Label(results.Length+" icons · "+(page+1)+"/"+pages,EditorStyles.centeredGreyMiniLabel);
                using(new EditorGUI.DisabledScope(page>=pages-1)){if(GUILayout.Button("Next",GUILayout.Width(76)))page++;}
                EditorGUILayout.EndHorizontal();
                if(results.Length>0)
                {
                    var items=results.Skip(page*PageSize).Take(PageSize).ToArray();
                    int index=Array.IndexOf(items,selected);
                    string tiles=key+"|"+page;
                    if(tileKey!=tiles)
                    {
                        ClearTiles();
                        thumbnails=new Texture2D[items.Length];tileContent=new GUIContent[items.Length];
                        for(int i=0;i<items.Length;i++)
                        {
                            thumbnails[i]=MaterialSymbolRasterizer.Render(catalog.Get(items[i]),32);
                            tileContent[i]=new GUIContent(items[i].Replace('_',' '),thumbnails[i],items[i]);
                        }
                        tileKey=tiles;
                    }
                    var tileStyle=new GUIStyle(GUI.skin.button){imagePosition=ImagePosition.ImageAbove,fontSize=9,clipping=TextClipping.Clip,fixedHeight=54};
                    int clicked=GUILayout.SelectionGrid(index,tileContent,5,tileStyle);
                    if(clicked>=0 && clicked<items.Length)selected=items[clicked];
                }
                else {ClearTiles();EditorGUILayout.HelpBox("No matching icons.",MessageType.None);}
                if(!catalog.Has(selected)){EditorGUILayout.HelpBox("Choose an icon.",MessageType.Info);return;}
                DrawSelected(catalog);
                sizeIndex=ModularUIEffects.DesignerDropdown.Popup("Sprite Resolution",Mathf.Clamp(sizeIndex,0,2),new[]{"64 px","128 px","256 px"});
                tint=EditorGUILayout.ColorField("Tint / Alpha",tint);
                autoAtlas=EditorGUILayout.Toggle("Create Shared Atlas",autoAtlas);
                EditorGUILayout.LabelField("Existing icon atlas includes all generated icons.",EditorStyles.miniLabel);
                var target=Selection.activeGameObject;
                Button button=target?target.GetComponent<Button>():null;
                bool canEdit=MaterialSymbolPlacement.SceneEditingAllowed;
                using(new EditorGUI.DisabledScope(!canEdit))
                {
                    if(GUILayout.Button("Generate Sprite Asset"))Run(()=>{var sprite=Save();Selection.activeObject=sprite;EditorGUIUtility.PingObject(sprite);});
                    displaySize=EditorGUILayout.IntSlider("Standalone UI Size",displaySize,16,256);
                    if(GUILayout.Button("Create Standalone Icon"))Run(()=>ModularUICreateMenu.CreateMaterialSymbol(MaterialSymbolPlacement.ValidTarget(target)?target:null,Save(),tint,displaySize));
                    EditorGUILayout.Space(4);
                    position=(MaterialSymbolPosition)ModularUIEffects.DesignerDropdown.EnumPopup("Button Position",position);
                    iconScale=EditorGUILayout.Slider("Relative Icon Size",iconScale,.2f,.85f);
                    arrangeLabel=EditorGUILayout.Toggle("Arrange Direct TMP Label",arrangeLabel);
                    using(new EditorGUI.DisabledScope(!button || !MaterialSymbolPlacement.ValidTarget(target)))
                        if(GUILayout.Button("Add / Update Selected Button"))Run(()=>
                        {
                            var sprite=Save();
                            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Add Button Icon");
                            try{MaterialSymbolPlacement.AddToButton(button,sprite,tint,position,iconScale,arrangeLabel);EditorSceneManager.MarkSceneDirty(target.scene);Undo.CollapseUndoOperations(undo);}
                            catch{Undo.RevertAllDownToGroup(undo);throw;}
                        });
                }
                if(!button)EditorGUILayout.LabelField("Select a Unity Button to add its icon.",EditorStyles.miniLabel);
            }
            catch(Exception e){EditorGUILayout.HelpBox(e.Message,MessageType.Error);}
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.None);
        }
        Sprite Save()=>MaterialSymbolAssets.GetOrCreate(selected,style,filled,Sizes[Mathf.Clamp(sizeIndex,0,2)],autoAtlas);
        void Run(Action action){try{action();status="Ready: "+selected;}catch(Exception e){status=e.Message;Debug.LogException(e);}}
        void DrawSelected(MaterialSymbolCatalog catalog)
        {
            string key=style+"|"+filled+"|"+selected;
            if(previewKey!=key)
            {
                ClearPreview();preview=MaterialSymbolRasterizer.Render(catalog.Get(selected),128);previewKey=key;
            }
            var r=GUILayoutUtility.GetRect(100,92,GUILayout.ExpandWidth(true));
            var square=new Rect(r.center.x-40,r.y+2,80,80);
            if(Event.current.type==EventType.Repaint)
            {
                EditorGUI.DrawRect(square,new Color(.18f,.18f,.18f));
                var old=GUI.color;GUI.color=tint;GUI.DrawTexture(square,preview,ScaleMode.ScaleToFit,true);GUI.color=old;
            }
            EditorGUILayout.LabelField(selected,EditorStyles.centeredGreyMiniLabel);
        }
    }
}
