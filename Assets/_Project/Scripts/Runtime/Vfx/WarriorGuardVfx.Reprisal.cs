using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorGuardVfx
    {
        static Vector3 RadialInShield(float a) => new(Cos(a),Sin(a),0);

        void Reprisal(float t)
        {
            const float lockTime=.32f, launch=.39f, contact=.525f;
            float age=t-contact;
            float rush=Clamp01((t-launch)/(contact-launch));
            float assembled=SmoothStep(0,1,t/lockTime);
            float snap=Exp(-Abs(t-lockTime)*33);
            var startPoint=origin+up*height*.56f;
            // Aim through the windup, then leave the debris at the point of impact.
            if (age<0 && victim && victim.gameObject.activeInHierarchy)
            {
                hit=victim.position+up*(.54f*otherHeight);
                var toward=ProjectOnPlane(hit-startPoint,up);
                if (toward.sqrMagnitude>.04f) facing=toward.normalized;
            }
            var reach=Min(3f,ProjectOnPlane(hit-startPoint,up).magnitude);
            var endPoint=startPoint+facing*reach+up*Clamp(hit.y-startPoint.y,-.42f,.42f);
            // Seat the boss, pull back against the shield arm, then release.
            var guard=startPoint+facing*Min(.79f-.21f*assembled+.042f*snap,reach);
            var p=Vector3.Lerp(guard,endPoint,rush*rush);
            var rotation=Quaternion.LookRotation(facing)*Quaternion.Euler(
                -21*(1-assembled),-32*(1-rush),-64*(1-assembled)+rush*20);
            float flash=Exp(-Abs(age)*(age<0 ? 55 : 21));
            float size=height*.68f;
            if(t>0 && age<.32f)
            {
                plate.enabled=true;
                plate.transform.SetPositionAndRotation(p,rotation);
                plate.transform.localScale=one*size;
                props.SetVector(Phase,new Vector4(t,2,.046f*snap+flash,Clamp01(age/.273f)));
                plate.SetPropertyBlock(props);
            }
            else plate.enabled=false;
            if (age<0)
            {
                // Small hot filings converge at each join. A single flash marks the lock.
                if(t<launch)
                {
                    fx.Glow(p,size*.93f,Density.Heat,.47f*snap+.37f*Sin(PI*assembled));
                    for(int i=0;i<(fx.Distant?12:48);i++)
                    {
                        float u=Clamp01((t-.16f*Seed(i))/.21f);
                        var d=rotation*RadialInShield(i*2.4f+.51f*u);
                        var velocity=(d+facing*(Seed(i+43)-.5f))*size;
                        var point=p+d*size*.39f+velocity*.6f*(1-u);
                        if(u>0 && u<1) fx.Fleck(point,velocity*.13f,.012f,
                            new Color(3.2f,1.31f,.32f,Sin(u*PI)));
                    }
                }
                if (rush>0) fx.Plume(p,facing*-Min(1.65f,Distance(startPoint,p)),.81f,Density.Wind,t,1.19f*rush);
                return;
            }
            fx.Glow(endPoint,1.68f,Density.Heat,1.45f*flash);
            fx.Plume(endPoint-facing*.27f,facing*(.75f+age*4),.56f+age*1.42f,Density.Bronze,age,Fade(age/.38f));
            // Offset arcs stand perpendicular to the hit. Heavier fragments lag behind the sparks.
            for(int i=0;i<5 && age<.42f;i++)
            {
                float u=age/.42f;
                float r=.23f+1.27f*(1-Pow(1-u,3));
                for(int j=0;j<=17;j++)
                {
                    float v=j/17f;
                    var d=rotation*Quaternion.Euler(0,0,i*72+v*64+u*36)*up;
                    var tip=endPoint+d*r+facing*(u*.71f+.1f*Sin(v*PI));
                    float a=Sin(v*PI)*Fade(u);
                    fx.Bevel(tip,tip-d*.088f-facing*.16f,tip-d*.27f-facing*.61f,
                        new Color(3.5f,2.18f,1.05f,a),new Color(2.2f,.35f,.042f,a),v,j==0);
                }
            }
            for(int i=0;i<(fx.Distant ? 23 : 84);i++)
            {
                bool chip=i%4==0;
                float u=age/((chip ? .5f : .14f)+.35f*Seed(i+81));
                if(u>=1) continue;
                var d=rotation*Quaternion.Euler(0,0,137.51f*i)*up;
                var speed=(d*(1.7f+Seed(i)*6.9f)+facing*(Seed(i+50)*6-2))*(chip ? .59f : 1);
                var point=endPoint+d*.36f+age*(speed-up*age*6.9f);
                if (point.y<origin.y) continue;
                if(chip)
                    fx.Fragment(point,Quaternion.AngleAxis(age*670,d)*facing*.12f,.047f*Fade(u),
                        new Color(.78f,.39f,.12f,Fade(u)),true);
                else fx.Fleck(point,-speed*.047f,.018f*Fade(u),new Color(3.4f,.78f,.084f,Fade(u)));
            }
        }
    }
}
