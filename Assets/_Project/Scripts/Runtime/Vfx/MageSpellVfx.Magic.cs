using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class MageSpellVfx
    {
        // Cache ground contact once per eruption location, never probe per spark.
        Vector3[] groundPoints;
        static readonly RaycastHit[] hits = new RaycastHit[16];
        Vector3 GroundPoint(int index, Vector3 dir, float distance)
        {
            groundPoints ??= new Vector3[48];
            if (groundPoints[index] != zero) return groundPoints[index];
            Vector3 point = center + dir*distance;
            int count = Physics.RaycastNonAlloc(point+up*3,down,hits,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float closest = 6;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if (hit.normal.y < .35f || hit.distance >= closest || hit.collider.GetComponentInParent<Characters.MMOCharacterIdentity>()) continue;
                closest=hit.distance;
                point=hit.point;
            }
            return groundPoints[index]=point;
        }

        void Freeze(float t)
        {
            float front=Clamp01(t/WaveTime);
            float fade=1-SmoothStep(0,1,(t-.43f)/.94f);
            if (fade>0)
            {
                draw.Project(center,radius,Surface.Rime,t,fade,front);
                draw.Glow(center+up*.25f,2.8f,Density.Cold,Max(0,1-t*2));
                // Successive outcrops break the front into uneven ridges.
                for(int i=0;i<(draw.Distant?20:48);i++)
                {
                    float a=i*2.4f;
                    float fraction=.23f+.74f*Hash(i+91);
                    float age=t-WaveTime*fraction;
                    if (age<0 || age>.82f) continue;
                    float h=SmoothStep(.01f,1,age/.095f)*(1-SmoothStep(0,1,(age-.21f)/.61f));
                    Vector3 d=Radial(a);
                    Vector3 p=GroundPoint(i,d,fraction*radius)-up*.09f;
                    float size=(.53f+Hash(i)*1.05f)*h;
                    Vector3 axis=(d*.56f+up*(.56f+Hash(i+45)*.58f))*size;
                    draw.Crystal(p,axis,.18f*size,Ice(h),a);
                    if (draw.Distant) continue;
                    draw.Crystal(p+Radial(a+1.58f)*.16f,(d+.45f*up)*size*.64f,.12f*size,Ice(h),a+.42f);
                    draw.Crystal(p-d*.21f,(d*.24f+up)*size*.52f,.09f*size,Ice(h),a);
                    draw.Fleck(p+axis*1.35f,-axis*.27f,.045f*h,Ice(h));
                }
                // Wind-blown spindrift follows the advancing edge.
                for(int i=0;i<(draw.Distant?35:147);i++)
                {
                    float u=t-.32f*Hash(i);
                    if (u<0 || u>.55f) continue;
                    Vector3 d=Radial(i*2.4f);
                    Vector3 p=center+d*radius*Min(1,front)*(.62f+.4f*Hash(i+2));
                    p+=up*(.32f+u*(4+Hash(i)*3)-u*u*10);
                    draw.Fleck(p,-d*(.06f+.67f*Hash(i+11))*(1-u),.014f+.037f*Hash(i),Ice(fade*(1-u/.55f)));
                }
            }
            foreach(var hit in contacts)
            {
                float age=t-hit.time;
                if (!hit.target || age<0 || age>duration) continue;
                float h=SmoothStep(.04f,1,age/.14f)*Clamp01((duration-age)*4);
                Vector3 p=hit.target.position;
                Sparks(p+up*.5f,age,24,.68f,Ice(1));
                for(int i=0;i<8;i++)
                {
                    Vector3 d=Radial(i*PI*.25f);
                    draw.Crystal(p+d*.34f,(up*(.55f+Hash(i)*.46f)-d*.13f)*h,.123f*h,Ice(h),i);
                }
            }
        }

        void Ward(float t)
        {
            Vector3 torso=transform.position;
            float growth=SmoothStep(0,1,t/.37f);
            float fade=1-SmoothStep(0,1,(t-.78f)/.75f);
            float radiusScale=(1.16f-.25f*growth)*(.54f+.46f*fade);
            float rotation=t*.79f+2.1f*growth;
            draw.Glow(torso,1.64f,Density.Violet,fade*.69f);
            // Six convex wards sweep upwards and settle around the torso.
            for (int i=0;i<6;i++)
            {
                float a=rotation+i*PI/3;
                float amount=SmoothStep(0,1,(t-.037f*(i%3))/.34f)*fade;
                if (amount<.002f) continue;
                float tilt=.14f*Sin(t*4+i*PI);
                Vector3 crest=torso+Radial(a)*radiusScale*.98f+up*(.27f+tilt);
                draw.Crystal(crest-up*.145f,up*.29f,.075f,new Color(.18f,.16f,1.6f,amount),a);
                for(int j=0;j<=26;j++)
                {
                    float u=j/26f;
                    float y=-.96f+1.93f*u+tilt;
                    float span=.51f*Pow(Max(.0001f,Sin(PI*u)),.75f)*(.79f+.21f*Cos(PI*3*u));
                    float r=(.5f+.45f*Sin(PI*u))*radiusScale;
                    float facing=a+.21f*Sin(PI*(u-.66f));
                    Vector3 mid=torso+up*y;
                    draw.Panel(mid+Radial(facing-span)*r,mid+Radial(facing)*(r+.091f*Sin(PI*u)),
                        mid+Radial(facing+span)*r,u,amount,t);
                }
            }
            for(int i=0;i<3;i++)
            {
                for(int j=0;j<=38;j++)
                {
                    float u=j/38f;
                    float a=rotation+2.094f*i+u*5;
                    float h=Repeat(t*.84f+i*.33f,1);
                    Vector3 p=torso+Radial(a)*radiusScale*(.87f+.25f*Sin(PI*u))+up*(h*1.65f-1.1f+.72f*u);
                    draw.Strand(p,Radial(a+PI*.5f),.015f*Sin(PI*u),Ice(.68f*fade*Sin(PI*h)),j==0);
                }
            }
            Sparks(torso-up*.86f,t,46,.77f,Violet(fade),1.2f);
        }

        void Barrage(float t, float fade)
        {
            if (!ctx.Source) return;
            Vector3 target=Target, focus=ctx.Source.position+up*1.45f;
            Vector3 forwardDir=(target-focus).normalized;
            Vector3 side=Cross(up,forwardDir).normalized;
            float lead=Clamp(Distance(focus,target)/18.2f,.24f,.68f);
            int count=Max(1,RoundToInt(duration/interval));
            float ramp=SmoothStep(0,1,t/.26f)*fade;
            for(int i=0;i<count;i++)
            {
                float fireAt=(i+1)*interval-lead;
                float theta=(i%2==0?1:-1)*((i/2)+1)*.49f;
                if (i==count-1) theta=0;
                Vector3 dir=side*Sin(theta)+up*Cos(theta);
                Vector3 socket=focus+dir*(1.04f+.09f*Sin(6*t+i))-.21f*forwardDir;
                if (t<fireAt && i>=confirmed)
                {
                    float hot=Clamp01(1-(fireAt-t)*2.6f);
                    Vector3 axis=forwardDir*(.34f+.41f*hot)*ramp;
                    draw.Crystal(socket-axis*.45f,axis,.144f*ramp,new Color(.19f,.14f,1.44f,ramp),t*3+i);
                    draw.Glow(socket,.48f+.35f*hot,Density.Violet,ramp);
                    for(int j=0;j<=14;j++)
                    {
                        float u=j/14f, a=(u-.5f)*.56f+theta;
                        Vector3 q=focus+(side*Sin(a)+up*Cos(a))*(1.18f+.094f*Sin(PI*u))-.24f*forwardDir;
                        draw.Strand(q,side*Cos(a)-up*Sin(a),.025f*Sin(PI*u),Violet(ramp),j==0);
                    }
                }
                else if (!interrupted && i>=confirmed && t<=fireAt+lead+.16f)
                {
                    float u=Clamp01((t-fireAt)/lead);
                    float alpha=fade*Clamp01(1-(t-fireAt-lead)/.16f);
                    Vector3 curve=dir*(i==count-1?1.2f:1.56f);
                    Vector3 delta=target-socket;
                    Vector3 head=socket+delta*u+curve*Sin(PI*u);
                    Vector3 tangent=(delta+curve*(PI*Cos(PI*u))).normalized;
                    float size=i==count-1?1.39f:1;
                    draw.Plume(head+tangent*.21f,-tangent*(2.2f*size),.73f*size,Density.Aether,t,alpha);
                    draw.Glow(head,.95f*size,Density.Violet,alpha);
                    if (!draw.Distant)
                    {
                        for (int j=0;j<36;j++)
                        {
                            float s=Max(0,u-.38f*Hash(j));
                            Vector3 q=socket+delta*s+curve*Sin(PI*s);
                            q+=(up*Sin(j*2.4f)+side*Cos(j*2.4f))*Hash(j+6)*.48f;
                            draw.Fleck(q,-tangent*(.04f+.16f*Hash(j+2)),.021f,Violet(alpha));
                        }
                    }
                    for (int k=0;k<(draw.Distant?2:5);k++)
                    {
                        for(int j=0;j<=24;j++)
                        {
                            float v=j/24f;
                            float s=Max(0,u-.58f*v);
                            float a=v*9+k*1.57f-12*t;
                            Vector3 q=socket+delta*s+curve*Sin(PI*s);
                            if (k>0) q+=(side*Sin(a)+up*Cos(a))*.27f*Sin(PI*v);
                            Color c=k==0 ? new Color(.12f,.68f,2,alpha*(1-v)) : Violet(alpha*(1-v));
                            draw.Strand(q,delta+curve*(PI*Cos(PI*s)),size*(k==0?.085f:.026f)*(1-v),c,j==0);
                        }
                    }
                }
            }
            float hitAge=t-arcHit;
            if (hitAge<.52f)
            {
                float size=confirmed>=count?1.47f:1;
                draw.Glow(target,size*1.66f,Density.Violet,(1-hitAge/.52f)*2);
                Sparks(target,hitAge,56,size,Violet(fade),-.85f);
            }
        }
    }
}
