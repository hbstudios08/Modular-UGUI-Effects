using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUISprites
{
    public interface ISpriteModuleGUI { void DrawSettings(SpriteRecipe recipe); }
    public interface ISpriteShape { string Name { get; } float Distance(Vector2 p, Vector2 half, SpriteRecipe r); }
    public interface ISpriteFill { string Name { get; } Color Sample(Vector2 uv, SpriteRecipe r, bool border); }
    public interface ISpriteLayer { int Order { get; } Color Apply(Color below, PixelContext p, SpriteRecipe r); }
    public struct PixelContext
    {
        public Vector2 Position, UV, Half;
        public float Distance;
        public ISpriteShape Shape;
        public ISpriteFill Fill, BorderFill;
    }
    public static class SpriteModules
    {
        public static readonly ISpriteShape[] Shapes = Discover<ISpriteShape>();
        public static readonly ISpriteFill[] Fills = Discover<ISpriteFill>();
        public static readonly ISpriteLayer[] Layers = Discover<ISpriteLayer>().OrderBy(x=>x.Order).ThenBy(x=>x.GetType().FullName).ToArray();
        static T[] Discover<T>()
        {
            var list = new List<T>();
            foreach(var t in TypeCache.GetTypesDerivedFrom<T>())
            {
                if(t.IsAbstract || t.IsInterface || t.ContainsGenericParameters || t.GetConstructor(Type.EmptyTypes)==null) continue;
                try { list.Add((T)Activator.CreateInstance(t)); } catch(Exception e) { Debug.LogException(e); }
            }
            return list.ToArray();
        }
        public static ISpriteShape Shape(string name) => Shapes.FirstOrDefault(x=>x.Name==name) ?? Shapes.First(x=>x.Name=="Rounded Rectangle");
        public static ISpriteFill Fill(string name) => Fills.FirstOrDefault(x=>x.Name==name) ?? Fills.First(x=>x.Name=="Solid");
    }
    public static class SpriteMath
    {
        public static Vector2 Abs(Vector2 p) => new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y));
        public static float Coverage(float d,float feather) => Mathf.Clamp01(.5f-d/Mathf.Max(.01f,feather));
        public static Color Over(Color a,Color b,float coverage)
        {
            float ba=Mathf.Clamp01(b.a*coverage), aa=Mathf.Clamp01(a.a), alpha=ba+aa*(1-ba);
            if(alpha<=.000001f) return Color.clear;
            return new Color((b.r*ba+a.r*aa*(1-ba))/alpha,(b.g*ba+a.g*aa*(1-ba))/alpha,(b.b*ba+a.b*aa*(1-ba))/alpha,alpha);
        }
        public static float Polygon(Vector2 p,Vector2[] vertices)
        {
            float d=float.MaxValue; bool inside=false;
            for(int i=0,j=vertices.Length-1;i<vertices.Length;j=i++)
            {
                Vector2 a=vertices[j],b=vertices[i],e=b-a,v=p-a;
                d=Mathf.Min(d,(v-e*Mathf.Clamp01(Vector2.Dot(v,e)/Mathf.Max(.00001f,e.sqrMagnitude))).sqrMagnitude);
                if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return Mathf.Sqrt(d)*(inside?-1:1);
        }
    }
}
