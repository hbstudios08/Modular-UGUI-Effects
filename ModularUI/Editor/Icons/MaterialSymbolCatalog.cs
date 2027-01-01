using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal enum MaterialSymbolStyle { Outlined, Rounded, Sharp }
    internal sealed class MaterialSymbolCatalog
    {
        readonly Dictionary<string,int> names=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly Dictionary<int,Vector2[][]> glyphs=new Dictionary<int,Vector2[][]>();
        public string[] Names { get; private set; }
        public Vector2[][] Get(string name) => names.TryGetValue(name,out int cp)?glyphs[cp]:null;
        public bool Has(string name) => names.ContainsKey(name);
        // Keep only the currently used variant in editor memory.
        static MaterialSymbolCatalog current;
        static MaterialSymbolStyle activeStyle;
        static bool activeFill;
        public static MaterialSymbolCatalog Load(MaterialSymbolStyle style,bool fill)
        {
            if(current!=null && style==activeStyle && fill==activeFill)return current;
            string file=style+(fill?"1":"0");
            string path="Assets/ModularUI/Editor/Icons/Data/"+file+".bytes";
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if(!asset)
            {
                path=AssetDatabase.FindAssets(file+" t:TextAsset").Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p=>p.EndsWith("/Editor/Icons/Data/"+file+".bytes",StringComparison.Ordinal));
                if(!string.IsNullOrEmpty(path))asset=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            }
            if(!asset)throw new InvalidOperationException("Missing Material Symbols catalog: "+file);
            var result=new MaterialSymbolCatalog();
            using(var memory=new MemoryStream(asset.bytes))
            using(var unzip=new GZipStream(memory,CompressionMode.Decompress))
            using(var reader=new BinaryReader(unzip))
            {
                if(new string(reader.ReadChars(4))!="MSYM")throw new InvalidDataException("Invalid Material Symbols data.");
                var units=reader.ReadUInt32();
                var count=reader.ReadUInt32();var aliasCount=reader.ReadUInt32();
                if(units==0 || count>20000 || aliasCount>30000)throw new InvalidDataException("Invalid catalog header.");
                for(int n=0;n<count;n++)
                {
                    int cp=reader.ReadInt32();int contours=reader.ReadUInt16();
                    var paths=new Vector2[contours][];
                    for(int j=0;j<contours;j++)
                    {
                        int points=reader.ReadUInt16();paths[j]=new Vector2[points];
                        for(int k=0;k<points;k++)paths[j][k]=new Vector2(reader.ReadInt16()/(float)units,reader.ReadInt16()/(float)units);
                    }
                    result.glyphs.Add(cp,paths);
                }
                for(int n=0;n<aliasCount;n++)
                {
                    int length=reader.ReadUInt16();
                    string name=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(length));
                    int cp=reader.ReadInt32();
                    if(result.glyphs.ContainsKey(cp))result.names.Add(name,cp);
                }
            }
            result.Names=result.names.Keys.OrderBy(n=>n,StringComparer.Ordinal).ToArray();
            activeStyle=style;activeFill=fill;current=result;return result;
        }
    }
}
