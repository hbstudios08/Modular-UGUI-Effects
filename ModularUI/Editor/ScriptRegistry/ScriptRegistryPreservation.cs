using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ScriptRegistryPreservation
    {
        const string Folder="Assets/ModularUIRegisteredScripts";
        const string PathName=Folder+"/link.xml";

        public static bool Ensure(ModularUIScriptRegistry registry)
        {
            if(!registry||Application.isPlaying||!registry.gameObject.scene.IsValid())return false;
            var types=new HashSet<Type>();
            foreach(var script in registry.UniqueScripts(out _))types.Add(script.GetType());
            if(types.Count==0)return true;
            try
            {
                if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","ModularUIRegisteredScripts");
                var doc=File.Exists(PathName)?XDocument.Load(PathName):new XDocument(new XElement("linker"));
                if(doc.Root==null||doc.Root.Name!="linker")throw new InvalidOperationException("Existing link.xml has an unexpected format.");
                bool changed=!File.Exists(PathName);
                foreach(var type in types.OrderBy(t=>ScriptMethodResolver.ScriptId(t),StringComparer.Ordinal))
                {
                    string assembly=type.Assembly.GetName().Name;
                    string fullName=type.FullName.Replace('+','/');
                    var a=doc.Root.Elements("assembly").FirstOrDefault(x=>(string)x.Attribute("fullname")==assembly);
                    if(a==null){a=new XElement("assembly",new XAttribute("fullname",assembly));doc.Root.Add(a);changed=true;}
                    var t=a.Elements("type").FirstOrDefault(x=>(string)x.Attribute("fullname")==fullName);
                    if(t==null)
                    {
                        a.Add(new XElement("type",new XAttribute("fullname",fullName),new XAttribute("preserve","methods")));
                        changed=true;
                    }
                    else if((string)t.Attribute("preserve")!="all"&&(string)t.Attribute("preserve")!="methods")
                    {t.SetAttributeValue("preserve","methods");changed=true;}
                }
                if(changed){doc.Save(PathName);AssetDatabase.ImportAsset(PathName);}
                return true;
            }
            catch(Exception ex){Debug.LogError("Could not prepare registered scripts for IL2CPP: "+ex.Message,registry);return false;}
        }
    }
}
