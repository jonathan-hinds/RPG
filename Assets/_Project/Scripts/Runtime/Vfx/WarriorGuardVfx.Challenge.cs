using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorGuardVfx
    {
        static Transform HeadBone(Transform root)
        {
            var anim=root.GetComponentInChildren<Animator>();
            if (anim && anim.isHuman && anim.GetBoneTransform(HumanBodyBones.Head) is Transform bone) return bone;
            foreach (var joint in root.GetComponentsInChildren<Transform>())
                if (!joint.TryGetComponent<Renderer>(out _) &&
                    (joint.name=="head.x" || joint.name.EndsWith("head",System.StringComparison.OrdinalIgnoreCase)) &&
                    joint.position.y>root.position.y+.2f) return joint;
            return null;
        }

        const float MarkLifetime = 1.064f;
        const float MarkFade = .086f;
        const int MarkCount = 4;
        const float MarkInterval = .14f;
        const float OrbitDegreesPerSecond = 450f;
        Transform casterHead;
        MeshRenderer[] marks;
        ArmorSurface casterCoating;

        void Challenge(float t, float range, Camera cameraView)
        {
            // Both reactions follow the same release clock. Only the Warrior gets the ring.
            float strength = Fade((t-2.46f)/.54f);
            var brow = RageSteam(actor,casterHead,height,t,strength,range,ref casterCoating);
            Wobble(t,brow,cameraView);

            if (!victim || !victim.gameObject.activeInHierarchy)
            {
                coating?.Draw(70,props);
                return;
            }
            RageSteam(victim,head,otherHeight,t,strength,range,ref coating);
        }

        void HideMarks()
        {
            if (marks == null) return;
            foreach (var mark in marks)
                if (mark && mark.enabled) mark.enabled = false;
        }

        void Wobble(float t, Vector3 brow, Camera cameraView)
        {
            if (t <= 0 || t >= MarkLifetime)
            {
                HideMarks();
                return;
            }
            if (marks == null)
            {
                marks = new MeshRenderer[MarkCount];
                for (int i=0; i<MarkCount; i++)
                    marks[i] = ChallengeMark.Create(transform);
            }

            var view = cameraView ? cameraView.transform.rotation : Quaternion.LookRotation(facing);
            // Center the ring on the sightline to this head, including off-axis casters.
            if (cameraView && !cameraView.orthographic)
            {
                var lineOfSight = brow-cameraView.transform.position;
                if (lineOfSight.sqrMagnitude > .01f)
                    view = Quaternion.FromToRotation(view*forward,lineOfSight)*view;
            }
            float scale = .5f*Fade((t-MarkLifetime+MarkFade)/MarkFade)*Clamp(height*.49f,.79f,1.04f);
            float radius = Clamp(height*.295f,.46f,.62f);
            // Start on the left and follow the ring. Share the orbital clock
            // so the marks stay a quarter turn apart as they arrive.
            float orbit = PI + t*OrbitDegreesPerSecond*Deg2Rad;
            var center = brow + up*(height*.12f) + view*up*.415f;
            var depth = Quaternion.AngleAxis(-24, right)*forward;
            for (int i=0; i<MarkCount; i++)
            {
                var mark = marks[i];
                if (!mark) continue;
                float age = t-i*MarkInterval;
                mark.enabled = age > 0;
                if (!mark.enabled) continue;
                float pop = SmoothStep(0,1,age/.069f)*(1+.19f*Exp(-Pow((age-.076f)/.043f,2)));
                float size = scale*pop;
                float angle = orbit + i*2*PI/MarkCount;
                // Adjacent strokes on the same side swing together to avoid crossing.
                float beat = t*39 + .24f*Sin(23*t) + .85f*Cos(angle);
                float bounce = .033f*Cos(beat*2);
                var offset = radius*(right*Cos(angle) + depth*Sin(angle)) + up*bounce;
                var tilt = Quaternion.Euler(4*Cos(beat),12*Cos(beat),-18*Sin(beat)-10*Cos(angle));
                mark.transform.SetPositionAndRotation(center+view*offset,view*tilt);
                float stretch = .07f*Cos(2*beat);
                mark.transform.localScale = new Vector3(1-stretch,1+stretch,1)*size;
            }
        }

        Vector3 RageSteam(Transform subject, Transform anchor, float stature, float age,
            float strength, float range, ref ArmorSurface layer)
        {
            float surge=Exp(-age*5);
            float pulse=.5f+.5f*Sin(age*10+.6f*Sin(age*8));
            Vector3 foot=subject.position;
            Vector3 brow=anchor && anchor.position.y>foot.y+.22f*stature ?
                anchor.position+up*.081f*stature : foot+up*.89f*stature;
            float h=Clamp(brow.y-foot.y,.47f,stature*1.15f);

            // A moment of double vision on the animated surface. The character
            // and its collision, movement and animation remain untouched.
            if (range<32 && layer==null)
            {
                layer=new ArmorSurface(transform,subject,steel);
                layer.Fit();
            }
            float shudder=Sin(age*24+.64f*Sin(age*12))*(.014f+.129f*surge+.051f*pulse*pulse);
            props.SetVector(Feet,new Vector4(foot.x,foot.y,foot.z,1/h));
            props.SetVector(Phase,new Vector4(age,3,strength*(.84f+surge*.79f+pulse*.38f),shudder));
            layer?.Draw(range,props);
            var side=Cross(up,facing);
            if(age<.46f)
            {
                fx.Glow(brow,h*.56f,Density.Heat,.86f*surge);
                for(int i=0;i<(fx.Distant?10:32);i++)
                {
                    float u=age/(.18f+.25f*Seed(i));
                    if (u>=1) continue;
                    float a=i*2.4f;
                    Vector3 d=(side*Cos(a)+up*Sin(a))*.36f+facing*(.21f+Seed(i+43)*.42f);
                    fx.Fleck(brow+h*(d*(1-Pow(1-u,2))-up*.16f*u*u),-d*h*.16f,.012f*h,
                        new Color(3.25f,.135f,.025f,Fade(u)));
                }
            }

            // The pressure rebounds off the shoulders in dark crimson folds.
            for(int i=0;i<(fx.Distant?2:5);i++)
            {
                float a=i*2.4f;
                var d=Radial(a);
                float roll=Sin(age*5+i);
                var root=Vector3.Lerp(foot,brow,.37f)+h*d*(.24f+.033f*roll);
                var curl=h*(up*(.68f+.17f*roll)+d*(.09f+.24f*surge)+side*.12f*roll);
                fx.Plume(root,curl,h*(.145f+.046f*pulse),Density.Blood,age*.6f,
                    strength*(.045f+.139f*surge+.038f*pulse),i*.61f);
            }

            // Steam tears off the brow in uneven gusts. The first puff is blown
            // backwards by the voice, later ones curl against the character's turn.
            Vector3 rightward=Cross(up,subject.forward);
            for(int i=0;i<(fx.Distant?2:5);i++)
            {
                float u=Repeat(age*1.54f+i*.207f,1);
                float drift=Sin(age*3.7f+i*2.4f);
                var root=brow+h*(rightward*(.134f*drift)+up*(u*.31f-.065f)+facing*(surge*.25f));
                var flow=h*(up*(.24f+.19f*u)+rightward*(.205f*drift)+facing*(.29f*surge+.07f));
                fx.Plume(root,flow,h*(.132f+.161f*u),Density.Wind,age*.44f,
                    strength*Sin(PI*u)*(.36f+surge+.48f*pulse),i*.371f);
            }
            // Tiny flecks lift off the silhouette, then lose their heat.
            for(int i=0;i<(fx.Distant?7:25);i++)
            {
                float u=Repeat(age*(.87f+.41f*Seed(i))+Seed(i+7),1);
                float a=i*2.4f;
                var d=Radial(a);
                var p=Vector3.Lerp(foot,brow,u)+h*(d*(.17f+Seed(i+3)*.19f)+up*.18f);
                fx.Fleck(p,h*(d*.012f+down*.044f),.011f*h,new Color(3.55f,.146f,.028f,strength*Sin(u*PI)));
            }
            return brow;
        }
    }
}
