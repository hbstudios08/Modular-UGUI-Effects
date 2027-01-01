using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    [Serializable]
    public sealed class UIReferenceSettings
    {
        public bool Enabled;
        public string Name="";
        public List<string> Aliases=new List<string>();
        public UIReferenceSettings Copy()=>new UIReferenceSettings{Enabled=Enabled,Name=Name,Aliases=Aliases==null?new List<string>():new List<string>(Aliases)};
        public bool Matches(string name)=>Enabled&&(Name==name||(Aliases!=null&&Aliases.Contains(name)));
        public void Rename(string name)
        {
            if(!UIReferenceNames.Valid(name))throw new ArgumentException("Use a unique script name containing letters, digits and underscores, starting with a letter.");
            if(Aliases==null)Aliases=new List<string>();
            if(Name==name)return;
            Aliases.Remove(name);
            if(UIReferenceNames.Valid(Name)&&!Aliases.Contains(Name))Aliases.Add(Name);
            Name=name;
        }
    }
    public static class UIReferenceNames
    {
        // Generated classes reserve these names (including inherited object members).
        static readonly HashSet<string> Reserved=new HashSet<string>(StringComparer.Ordinal)
        {"UI","Back","Controller","Bind","Show","Hide","Toggle","GameObject","IsBuilt","Id","Get","GetType","Equals","GetHashCode","ToString","ReferenceEquals","MemberwiseClone","Finalize","ScreenId"};
        public static bool Valid(string name)
        {
            if(string.IsNullOrEmpty(name)||name.Length>64||name.StartsWith("_MUI",StringComparison.Ordinal)||Reserved.Contains(name))return false;
            if(!Letter(name[0])&&name[0]!='_')return false;
            foreach(char c in name)if(!Letter(c)&&!(c>='0'&&c<='9')&&c!='_')return false;
            return true;
        }
        static bool Letter(char c)=>(c>='a'&&c<='z')||(c>='A'&&c<='Z');
        public static string Suggest(string display)
        {
            var result="";
            foreach(char c in display??"")if(Letter(c)||c>='0'&&c<='9'||c=='_')result+=c;
            if(result.Length==0)result="Element";
            if(!Letter(result[0])&&result[0]!='_')result="UI_"+result;
            if(result.Length>58)result=result.Substring(0,58);
            if(!Valid(result))result="Ref_"+result;
            if(result.Length>58)result=result.Substring(0,58);
            return result;
        }
        public static string Unique(string display,IEnumerable<UIReferenceSettings> existing)
        {
            var root=Suggest(display);var name=root;int i=2;
            var used=new HashSet<string>(StringComparer.Ordinal);
            foreach(var r in existing)if(r!=null&&r.Enabled){used.Add(r.Name);if(r.Aliases!=null)foreach(var a in r.Aliases)used.Add(a);}
            while(used.Contains(name))name=root+(i++).ToString();
            return name;
        }
        public static void Validate(IEnumerable<UIReferenceSettings> settings)
        {
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var r in settings)
            {
                if(r==null||!r.Enabled)continue;
                if(!Valid(r.Name)||!names.Add(r.Name))throw new ArgumentException("Invalid or duplicate script reference: "+r.Name);
                if(r.Aliases==null)continue;
                if(r.Aliases.Count>64)throw new ArgumentException("Too many aliases for "+r.Name);
                foreach(var a in r.Aliases)if(!Valid(a)||!names.Add(a))throw new ArgumentException("Invalid or duplicate script reference alias: "+a);
            }
        }
    }
}
