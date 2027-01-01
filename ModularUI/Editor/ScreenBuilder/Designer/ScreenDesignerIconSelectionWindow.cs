using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // A draft-only picker. It never generates a sprite or modifies Unity's scene selection.
    internal sealed class ScreenDesignerIconSelectionWindow : EditorWindow
    {
        const int PageSize=30;
        static readonly string[] Popular={"home","play_arrow","settings","person","shopping_cart","arrow_back","close","check","search","favorite","star","groups","emoji_events","redeem","menu","add","edit","delete","login","logout","visibility","notifications","volume_up","music_note","lock","info","help","share","refresh","more_horiz","sports_esports","touch_app"};

        MaterialSymbolStyle style;
        bool filled;
        string search="",selected="",filterKey,tileKey;
        string[] results=Array.Empty<string>();
        Texture2D[] textures=Array.Empty<Texture2D>();
        GUIContent[] tiles=Array.Empty<GUIContent>();
        Action<string> accept;
        Vector2 scroll;
        int page;

        internal static ScreenDesignerIconSelectionWindow Open(string current,MaterialSymbolStyle style,bool filled,Action<string> accept)
        {
            var host=EditorWindow.focusedWindow;
            var window=CreateInstance<ScreenDesignerIconSelectionWindow>();
            window.style=style;window.filled=filled;window.selected=current??"";window.accept=accept;
            window.titleContent=new GUIContent("Select Google Icon");
            window.minSize=new Vector2(430,440);
            // Center over the designer rather than opening beyond the far-right inspector.
            var size=new Vector2(560,555);
            if(host){var area=host.position;window.position=new Rect(area.center-size*.5f,size);}
            window.ShowUtility();window.Focus();
            return window;
        }

        void OnDisable(){ClearTiles();accept=null;}
        void ClearTiles()
        {
            foreach(var texture in textures)if(texture)DestroyImmediate(texture);
            textures=Array.Empty<Texture2D>();tiles=Array.Empty<GUIContent>();tileKey=null;
        }
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            if(accept==null){EditorGUILayout.HelpBox("The source designer is no longer available. Reopen the icon picker.",MessageType.Info);if(GUILayout.Button("Close"))Close();return;}
            if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){Event.current.Use();Close();return;}
            try
            {
                var catalog=MaterialSymbolCatalog.Load(style,filled);
                EditorGUILayout.LabelField("Google Material Symbols",EditorStyles.largeLabel);
                EditorGUILayout.LabelField(ScreenLayout.Nice(style)+(filled?" · Filled":" · Unfilled"),EditorStyles.miniLabel);
                search=EditorGUILayout.TextField("Search Icons",search);
                string filter=search??"";
                if(filterKey!=filter)
                {
                    filterKey=filter;page=0;scroll=Vector2.zero;
                    var terms=filter.Replace('_',' ').Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                    var matches=catalog.Names.Where(n=>terms.All(t=>n.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0));
                    results=terms.Length==0?Popular.Where(n=>catalog.Has(n)).Concat(matches).Distinct(StringComparer.Ordinal).ToArray():matches.ToArray();
                }
                int pages=Mathf.Max(1,(results.Length+PageSize-1)/PageSize);
                page=Mathf.Clamp(page,0,pages-1);
                EditorGUILayout.BeginHorizontal();
                using(new EditorGUI.DisabledScope(page==0))
                    if(GUILayout.Button("Previous",GUILayout.Width(80))){page--;scroll=Vector2.zero;}
                GUILayout.Label(results.Length+" icons · "+(page+1)+"/"+pages,EditorStyles.centeredGreyMiniLabel,GUILayout.ExpandWidth(true));
                using(new EditorGUI.DisabledScope(page>=pages-1))
                    if(GUILayout.Button("Next",GUILayout.Width(80))){page++;scroll=Vector2.zero;}
                EditorGUILayout.EndHorizontal();

                scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.ExpandHeight(true));
                try
                {
                    if(results.Length==0){ClearTiles();EditorGUILayout.HelpBox("No matching icons.",MessageType.None);}
                    else
                    {
                        var items=results.Skip(page*PageSize).Take(PageSize).ToArray();
                        string key=filter+"|"+page;
                        if(tileKey!=key)
                        {
                            ClearTiles();textures=new Texture2D[items.Length];tiles=new GUIContent[items.Length];
                            for(int i=0;i<items.Length;i++)
                            {
                                textures[i]=MaterialSymbolRasterizer.Render(catalog.Get(items[i]),32);
                                tiles[i]=new GUIContent(items[i].Replace('_',' '),textures[i],items[i]);
                            }
                            tileKey=key;
                        }
                        var tileStyle=new GUIStyle(GUI.skin.button){imagePosition=ImagePosition.ImageAbove,fontSize=10,clipping=TextClipping.Clip,fixedHeight=66};
                        int before=Array.IndexOf(items,selected);
                        int picked=GUILayout.SelectionGrid(before,tiles,position.width>=550?5:4,tileStyle);
                        if(picked>=0&&picked<items.Length)selected=items[picked];
                    }
                }
                finally{EditorGUILayout.EndScrollView();}
                GUILayout.Label("Selected: "+(string.IsNullOrEmpty(selected)?"None":selected.Replace('_',' ')),EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                bool cancel=GUILayout.Button("Cancel",GUILayout.Height(30));
                bool confirm;
                using(new EditorGUI.DisabledScope(!catalog.Has(selected)))
                    confirm=GUILayout.Button("Select Icon",GUILayout.Height(30));
                EditorGUILayout.EndHorizontal();
                if(cancel){Close();return;}
                if(confirm)
                {
                    var callback=accept;accept=null;callback?.Invoke(selected);Close();
                }
            }
            catch(Exception ex){EditorGUILayout.HelpBox(ex.Message,MessageType.Warning);}
        }
    }
}
