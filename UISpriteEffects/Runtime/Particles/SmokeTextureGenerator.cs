using UnityEngine;

namespace ModularUIEffects
{
    public static class SmokeTextureGenerator
    {
        public static Texture2D Create()
        {
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n;
                float dx=2*u-1,dy=2*v-1;
                float edge=Mathf.Pow(Mathf.Clamp01(1-dx*dx-dy*dy),2);
                float warp=Mathf.PerlinNoise(u*3+12,v*3+6)-.5f;
                float noise=.56f*Mathf.PerlinNoise(u*3+warp*1.6f+8,v*3+4)+.29f*Mathf.PerlinNoise(u*7+2,v*7+warp*2+11)+.15f*Mathf.PerlinNoise(u*15+9,v*15+3);
                float alpha=edge*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.8f,noise));
                pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
    }
}
