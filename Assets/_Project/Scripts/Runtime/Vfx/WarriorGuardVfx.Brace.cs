using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorGuardVfx
    {
        void Brace(float t,float range)
        {
            const float landing=.54f;
            float age=t-landing;
            float fall=Clamp01((t-.36f)/.18f);
            float sink=SmoothStep(0,1,(age-.045f)/.44f);
            float weight=fall*fall*fall;
            float strike=Exp(-Abs(age)*17);
            var floor=origin+facing*(height*.49f);
            float y=.79f+.043f*Sin(7*t)-.38f*weight-.96f*sink;
            var rotation=Quaternion.LookRotation(facing)*Quaternion.Euler(-16*Fade(t/.41f)+4*strike,0,0);
            Shield(floor+up*(height*y),rotation,.84f*height,
                new Vector4(t,1,sink<1 ? Clamp01(t/.235f) : 0,strike));
            if(age>=0)
            {
                fx.Project(floor,1.66f,Surface.Fault,age,Fade(age/.83f),Clamp01(age*5),strike);
                fx.Glow(floor+up*.27f,1.54f,Density.Cold,strike);
                for(int i=0;i<(fx.Distant ? 4 : 10);i++)
                {
                    var d=Radial(i*2.4f);
                    fx.Plume(floor+d*age*.95f,d*(.27f+age*1.77f)+up*(.19f+.41f*age),.32f+.46f*age,
                        Density.Dust,age,.95f*Fade(age/.72f),i);
                }
                for(int i=0;i<(fx.Distant ? 13 : 41);i++)
                {
                    var d=Radial(2.4f*i);
                    var p=floor+age*(d*(1+Seed(i)*3.8f)+up*(1.43f+4.3f*Seed(i+51)-8.7f*age));
                    if(p.y<floor.y) continue;
                    var q=Quaternion.AngleAxis(age*(120+Seed(i+3)*840),d);
                    float size=.023f+.084f*Seed(i+10);
                    fx.Rubble(p,q*right*size,q*up*size*1.2f,new Color(.26f,.18f,.13f,Fade(age)));
                }
                // Waterline of light travels from the buried shield to the feet and up the actual armor.
                var foot=actor.position;
                for(int i=0;i<(fx.Distant ? 19 : 58);i++)
                {
                    float u=Clamp01((age-.38f*Seed(i))/.71f);
                    if(u<=0 || u>=1) continue;
                    var p=Vector3.Lerp(floor,foot,SmoothStep(0,1,u*2.9f));
                    p+=height*(Radial(2.4f*i+2*u)*(.21f+.11f*Sin(PI*u))+up*(.034f+u*u));
                    fx.Fleck(p,down*height*(.024f+.054f*u),.014f,new Color(.32f,2.85f,1.93f,Sin(PI*u)));
                }
            }
            props.SetVector(Feet,new Vector4(actor.position.x,actor.position.y,actor.position.z,1/height));
            props.SetVector(Phase,new Vector4(t,0,0,0));
            coating.Draw(age<.04f ? 70 : range,props);
        }
    }
}
