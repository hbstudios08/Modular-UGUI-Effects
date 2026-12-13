using UnityEngine;
namespace ModularUISprites
{
    public static class SpritePresets
    {
        public static readonly string[] Names={"Purple Gold Button","Gold Border","Gold Coin","Glow","Golden Spark","Heart","Metallic Panel","Soft Particle","Pill Button","Diamond","Star","White Rounded Rectangle","White Border Mask","White Spark Mask","White Circle","White Pill"};
        public static SpriteRecipe Create(int i)
        {
            var r=new SpriteRecipe{neutralEffectBase=false,name=Names[Mathf.Clamp(i,0,Names.Length-1)].Replace(" ","")};
            switch(i)
            {
                case 1:r.width=512;r.height=320;r.fillEnabled=false;r.cornerRadius=18;r.borderWidth=6;break;
                case 2:r.width=r.height=256;r.shape="Ellipse";r.fill="Metallic";r.borderWidth=9;r.borderFill="Solid";break;
                case 3:r.width=r.height=256;r.shape="Ellipse";r.fillEnabled=false;r.borderWidth=0;r.glowEnabled=true;r.padding=126;r.glowRadius=124;break;
                case 4:r.width=r.height=256;r.shape="Spark";r.fill="Metallic";r.borderWidth=0;r.glowEnabled=true;r.padding=24;r.glowRadius=20;break;
                case 5:r.width=r.height=256;r.shape="Heart";r.fill="Vertical Gradient";r.top=new Color(1,.4f,.48f);r.bottom=new Color(.65f,.015f,.12f);r.borderWidth=0;break;
                case 6:r.width=512;r.height=320;r.fill="Metallic";r.borderWidth=0;break;
                case 7:r.width=r.height=128;r.shape="Ellipse";r.padding=63;r.fillEnabled=false;r.borderWidth=0;r.glowEnabled=true;r.glowRadius=62;r.glowColor=Color.white;break;
                case 8:r.cornerRadius=100;r.nineSlice=true;r.slice=new Vector4(96,96,96,96);r.height=224;break;
                case 9:r.width=r.height=256;r.shape="Diamond";r.fill="Metallic";break;
                case 10:r.width=r.height=256;r.shape="Star";r.fill="Metallic";r.borderWidth=3;break;
                case 11:r.width=128;r.height=128;r.fill="Solid";r.color=Color.white;r.borderWidth=0;r.padding=2;r.cornerRadius=16;r.slice=new Vector4(24,24,24,24);break;
                case 12:r.width=512;r.height=320;r.fillEnabled=false;r.borderWidth=6;r.borderFill="Solid";r.borderColor=Color.white;r.padding=12;r.cornerRadius=18;break;
                case 13:r.width=r.height=128;r.shape="Spark";r.fill="Solid";r.color=Color.white;r.borderWidth=0;r.padding=8;break;
                case 14:r.name="White_Circle";r.width=r.height=128;r.shape="Ellipse";r.fill="Solid";r.color=Color.white;r.borderWidth=0;r.padding=2;r.cornerRadius=0;r.nineSlice=false;r.slice=Vector4.zero;break;
                case 15:r.name="White_Pill";r.width=256;r.height=128;r.shape="Rounded Rectangle";r.fill="Solid";r.color=Color.white;r.borderWidth=0;r.padding=2;r.cornerRadius=62;r.nineSlice=true;r.slice=new Vector4(65,0,65,0);break;
            }
            if(i==11||i==14||i==15){r.neutralEffectBase=true;r.preserveOuterEffectsAtZeroPadding=true;r.borderFill="Solid";r.borderColor=Color.white;r.autoSlice=r.nineSlice;}
            return r;
        }
    }
}
