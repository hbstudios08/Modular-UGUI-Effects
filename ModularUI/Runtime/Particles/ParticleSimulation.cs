using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed class ParticleSimulation
    {
        public readonly List<UIParticleData> particles = new List<UIParticleData>();
        public float elapsed, distance;
        float carry;
        bool emitted;
        public bool emitting = true;
        public void Reset(ParticleSettings s, Rect rect)
        {
            particles.Clear(); elapsed = carry = 0; emitted = false; emitting = true;
            distance = Perimeter(rect,s) * Mathf.Repeat(s.startPosition,1);
        }
        static float Radius(Rect r, ParticleSettings s) => Mathf.Clamp(s.cornerRadius,0,Mathf.Min(r.width,r.height)*.5f);
        static Rect Border(Rect r, ParticleSettings s)
        {
            float o = Mathf.Max(-Mathf.Min(r.width,r.height)*.5f + .001f,s.borderOffset);
            return Rect.MinMaxRect(r.xMin-o,r.yMin-o,r.xMax+o,r.yMax+o);
        }
        public static float Perimeter(Rect rect, ParticleSettings s)
        {
            var r=Border(rect,s); float a=Radius(r,s);
            return Mathf.Max(.001f,2*(r.width+r.height-4*a)+2*Mathf.PI*a);
        }
        public static Vector2 PathPoint(Rect rect, ParticleSettings s, float d)
        {
            var r=Border(rect,s); float a=Radius(r,s), w=r.width-2*a,h=r.height-2*a, arc=a*Mathf.PI*.5f;
            d=Mathf.Repeat(d,Perimeter(rect,s));
            if(d<w)return new Vector2(r.xMin+a+d,r.yMax); d-=w;
            if(d<arc)return Arc(new Vector2(r.xMax-a,r.yMax-a),a,90-d/a*Mathf.Rad2Deg); d-=arc;
            if(d<h)return new Vector2(r.xMax,r.yMax-a-d); d-=h;
            if(d<arc)return Arc(new Vector2(r.xMax-a,r.yMin+a),a,-d/a*Mathf.Rad2Deg); d-=arc;
            if(d<w)return new Vector2(r.xMax-a-d,r.yMin); d-=w;
            if(d<arc)return Arc(new Vector2(r.xMin+a,r.yMin+a),a,-90-d/a*Mathf.Rad2Deg); d-=arc;
            if(d<h)return new Vector2(r.xMin,r.yMin+a+d); d-=h;
            return a>0?Arc(new Vector2(r.xMin+a,r.yMax-a),a,180-d/a*Mathf.Rad2Deg):new Vector2(r.xMin,r.yMax);
        }
        static Vector2 Arc(Vector2 c,float r,float deg) => c+r*new Vector2(Mathf.Cos(deg*Mathf.Deg2Rad),Mathf.Sin(deg*Mathf.Deg2Rad));
        static float Range(float a,float b) => Random.Range(Mathf.Min(a,b),Mathf.Max(a,b));
        void Spawn(ParticleSettings s, Rect rect, float d)
        {
            if(particles.Count>=Mathf.Clamp(s.maxParticles,1,UIEffectsQuality.ParticleLimit))return;
            Vector2 pos=rect.center;
            switch(s.shape)
            {
                case "top": pos=new Vector2(Random.Range(rect.xMin,rect.xMax),rect.yMax);break;
                case "bottom": pos=new Vector2(Random.Range(rect.xMin,rect.xMax),rect.yMin);break;
                case "box": pos+=new Vector2(Random.Range(-s.width*.5f,s.width*.5f),Random.Range(-s.height*.5f,s.height*.5f));break;
                case "circle": pos+=Random.insideUnitCircle*Mathf.Max(0,s.radius);break;
                case "ring": pos+=Random.insideUnitCircle.normalized*Mathf.Max(0,s.radius);break;
                case "rectangle": pos=PathPoint(rect,s,d);break;
            }
            particles.Add(new UIParticleData { position=pos+s.emitterOffset, velocity=new Vector2(Range(s.velocityMin.x,s.velocityMax.x),Range(s.velocityMin.y,s.velocityMax.y)), lifetime=Mathf.Max(.01f,Range(s.lifetimeMin,s.lifetimeMax)), size=Mathf.Max(0,Range(s.sizeMin,s.sizeMax)), angle=Random.Range(0f,360f), spin=Range(s.rotationMin,s.rotationMax), phase=Random.Range(0f,6.283f), color=s.rainbow?Random.ColorHSV(0,1,.7f,1,.9f,1):s.color });
        }
        public void Step(ParticleSettings s,Rect rect,float dt)
        {
            dt=Mathf.Clamp(dt,0,.1f);
            int limit=Mathf.Clamp(s.maxParticles,1,UIEffectsQuality.ParticleLimit);
            if(particles.Count>limit)particles.RemoveRange(limit,particles.Count-limit);
            float oldDistance=distance; distance=Mathf.Repeat(distance+dt*s.pathSpeed*(s.clockwise?1:-1),Perimeter(rect,s));
            for(int i=particles.Count-1;i>=0;i--)
            {
                var p=particles[i];p.age+=dt;
                if(p.age>=p.lifetime){particles[i]=particles[particles.Count-1];particles.RemoveAt(particles.Count-1);continue;}
                p.velocity+=s.acceleration*dt;
                p.position+=(p.velocity+Vector2.right*(Mathf.Sin(p.phase+p.age*s.noiseFrequency*6.283f)*s.noise))*dt;
                p.angle+=p.spin*dt;particles[i]=p;
            }
            if(emitting && (s.loop || elapsed<Mathf.Max(.01f,s.duration)))
            {
                if(!emitted){for(int i=0;i<Mathf.Clamp(s.burst,0,Mathf.Clamp(s.maxParticles,1,UIEffectsQuality.ParticleLimit));i++)Spawn(s,rect,oldDistance);emitted=true;}
                carry+=Mathf.Clamp(s.emission,0,16000)*dt;int count=Mathf.FloorToInt(carry);carry-=count;
                for(int i=0;i<count;i++)Spawn(s,rect,oldDistance+dt*s.pathSpeed*(s.clockwise?1:-1)*(i+1f)/count);
            }
            elapsed+=dt;
        }
    }
}
