using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class MageSpellVfx
    {
        void Kindle(Vector3 p, float t, float fade)
        {
            float size = (.18f+.27f*SmoothStep(0,1,t/duration))*fade;
            draw.Plume(p-up*size*.69f,up*size*2.5f,size,Density.Flame,t,fade);
            draw.Glow(p,size*2,Density.Heat,.8f*fade);
            for (int i=0;i<22;i++)
            {
                float u=Repeat(t*(.68f+Hash(i)) + Hash(i+3),1);
                Vector3 d=Radial(i*2.4f+u*2)+up*(Hash(i+30)-.6f);
                draw.Fleck(p+size*d*(1.95f-1.7f*u),d*.08f,size*.028f,Amber(Sin(PI*u)*fade));
            }
        }

        void Comet(Vector3 p, Vector3 dir, float t)
        {
            // Constrain the tail at launch so it never shoots through the caster.
            float length=Min(3.7f,.46f+Distance(ctx.SourcePosition,p));
            Vector3 x=Cross(dir,Abs(dir.y)>.96f?right:up).normalized, y=Cross(x,dir);
            draw.Plume(p-dir*.6f,dir*1.18f,.615f,Density.Blast,t,1);
            draw.Plume(p+dir*.38f,-dir*length,.68f,Density.Flame,t,1);
            draw.Glow(p,1.35f,Density.Heat,.98f);
            draw.Project(p,2.4f,Surface.Light,t,.56f);
            if (draw.Distant) return;
            for (int i=0;i<58;i++)
            {
                float u=Repeat(t*3+Hash(i+51),1);
                Vector3 q=p-dir*(u*length)+(x*Cos(i)+y*Sin(i))*(.23f+u*Hash(i)*.68f);
                draw.Fleck(q,-dir*(.025f+.09f*Hash(5+i)),.01f+.016f*Hash(i),Amber((1-u)*.78f));
            }
        }

        void Flash(float t)
        {
            Vector3 target=Target;
            Vector3 delta=target-center;
            if (t<.2f)
            {
                float a=1-t/.2f;
                draw.Glow(center,1.16f,Density.Heat,a*1.8f);
                // A short burst at the palm keeps the release legible at range.
                Vector3 jet = ClampMagnitude(delta, .95f);
                draw.Plume(center - jet * .24f, jet, .34f, Density.Flame, t, a);
            }
            if (t>=.035f) Detonate(target,t-.035f,.86f,true);
        }

        void Detonate(Vector3 p, float t, float size, bool blast)
        {
            float u=Clamp01(t/(blast?.53f:.79f)), pressure=1-Pow(1-Clamp01(t/.29f),4);
            float scale=size*(.22f+1.25f*pressure);
            float heat=1-SmoothStep(0,1,u);
            if (u<1)
            {
                Vector3 drift=up*t*.84f;
                draw.Plume(p+drift-up*scale,up*(scale*2),scale,Density.Blast,t,heat);
                draw.Glow(p,scale*2.05f,Density.Heat,1.4f*heat);
                if (!draw.Distant)
                {
                    for(int i=0;i<4;i++)
                    {
                        Vector3 axis=Radial(i*2.4f)+up*(.28f+Hash(i));
                        if (blast) axis = axis*.7f + (p-center).normalized*.69f;
                        draw.Plume(p+axis*.24f,axis*scale*1.46f,.61f*scale,Density.Flame,t,heat,i*.236f);
                    }
                }
            }
            Sparks(p,t,96,size,Amber(1),-.85f);
            draw.Project(p-up*.76f,size*2.85f,Surface.Light,t,heat);
        }

        void InvokeFire(float t, float fade)
        {
            if (!ctx.Source) return;
            float u=Clamp01(t/duration);
            Vector3 core=ctx.Source.position+up*(1.25f+u*1.12f)+ctx.Source.forward*.3f;
            Kindle(core,t,fade);
            for(int i=0;i<2;i++)
            {
                Transform hand=hands ? (i==0?hands.LeftHandAnchor:hands.RightHandAnchor) : null;
                Vector3 p=hand ? hand.position : ctx.Source.TransformPoint(new Vector3(i==0?-.43f:.43f,1.1f,.38f));
                draw.Plume(p-up*.15f,up*.91f,.28f,Density.Flame,t,fade,i);
            }
            if (ctx.HasGroundTarget)
                draw.Project(ctx.TargetPosition,radius,Surface.Aim,t,u*fade*.73f);
        }

        void Erupt(float t)
        {
            float fade=1-SmoothStep(0,1,(t-duration)/.7f);
            float pulse=Max(0,1-(t-pulseAt)/.48f);
            float blast=1-SmoothStep(0,1,(t-.14f)/.91f);
            float spread=1-Pow(1-Clamp01(t/.42f),3);
            draw.Project(center,radius,Surface.Cinders,t,fade,spread,blast+pulse);
            if (blast>0)
            {
                float height=7.25f*SmoothStep(.28f,1,t/.26f);
                draw.Plume(center-up*.6f,up*height,2.78f,Density.Flame,t,blast);
                draw.Glow(center+up*.65f,3.7f,Density.Heat,blast*.76f);
                Sparks(center,t,125,2.85f,Amber(1),.3f);
            }
            int jets=draw.Distant?4:12;
            for (int i=0;i<jets;i++)
            {
                float a=i*2.4f;
                Vector3 dir=Radial(a);
                float h=1.05f+.7f*Sin(4*t+i)+.62f*Hash(i)+pulse*.9f+blast*(1.25f+2.19f*Hash(i+3));
                Vector3 p=GroundPoint(i,dir,radius*(.38f+.48f*Hash(i+7)));
                float strength=fade*SmoothStep(0,1,(t-Hash(i)*.16f)/.18f);
                draw.Plume(p-up*.27f,(up+Radial(a+1.46f)*.32f)*h,1.12f+blast*.22f,Density.Flame,t,strength,i*.131f);
            }
            for(int i=0;i<(draw.Distant?36:169);i++)
            {
                float u=Repeat(t*(.47f+.65f*Hash(i))+Hash(i+34),1);
                Vector3 p=center+Radial(i*2.4f+.51f*u)*radius*(.13f+.8f*Hash(i+3))*spread;
                p+=up*(u*u*(1.44f+3.2f*Hash(i+2))+.1f);
                draw.Fleck(p,(-up+Radial(i*2.4f))*(.05f+blast*.18f),.009f+.029f*Hash(i),Amber((1-u)*fade));
            }
            foreach (var hit in contacts)
            {
                float age=t-hit.time;
                if (!hit.target || age>.48f) continue;
                Sparks(hit.target.position+up*.66f,age,13,.56f,Amber(1-age/.48f));
            }
        }
    }
}
