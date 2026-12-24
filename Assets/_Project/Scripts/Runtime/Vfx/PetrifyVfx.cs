using System.Collections.Generic;
using UnityEngine;
using RPGClone.Buffs;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // The actor, hit boxes, targeting and navigation never follow the visual drop.
    public sealed class PetrifyVfx : MonoBehaviour
    {
        private static Mesh basalt;
        private static Material rune;
        private const float Landing = .88f;
        private readonly List<Renderer> hidden = new();
        private MaterialPropertyBlock props;
        private MMOCharacterBuffController buffs;
        private MageSpellRenderer fx;
        private MeshRenderer block;
        private float height, start, released = -1f;
        private Vector3 origin;
        private Quaternion heading;

        private void Awake()
        {
            buffs = GetComponent<MMOCharacterBuffController>();
            // Remote avatars can be instantiated from a local avatar mid-spell.
            if (!buffs || !buffs.IsPetrified) { enabled = false; Destroy(this); return; }
            Initialize();
        }

        private void Initialize()
        {
            props = new MaterialPropertyBlock();
            start = Time.time;
            origin = transform.position;
            heading = Quaternion.Euler(0,transform.eulerAngles.y+13f,0);
            if (Supported()) fx = Acquire();
            if (!basalt) basalt = CutStone();
            if (!rune)
            {
                var shader = Resources.Load<Shader>("Mage/Runestone");
                rune = new Material(shader ? shader : Shader.Find("Universal Render Pipeline/Lit"));
                if (fx && shader) rune.SetTexture("_Field", Turbulence);
            }
            var root = new GameObject("Runestone");
            root.AddComponent<MeshFilter>().sharedMesh = basalt;
            block = root.AddComponent<MeshRenderer>();
            block.sharedMaterial = rune;
            block.enabled = false;
            height = 0;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is not (MeshRenderer or SkinnedMeshRenderer) || r.forceRenderingOff || r.TryGetComponent<TextMesh>(out _)) continue;
                if (r.enabled && r.gameObject.activeInHierarchy && r is SkinnedMeshRenderer)
                    height = Max(height, r.bounds.max.y - origin.y);
                hidden.Add(r);
            }
            if (height < .6f && TryGetComponent(out Collider body)) height = body.bounds.size.y;
            height = Clamp(height < .6f ? 1.9f : height, .95f, 5f);
        }

        private void LateUpdate()
        {
            if (buffs && buffs.IsPetrified)
            {
                if (released >= 0f) { released = -1f; start = Time.time; }
                origin = transform.position;
            }
            else if (released < 0f) released = Time.time;
            float exit = released < 0f ? -1f : Time.time-released;
            if (exit > .85f) { Destroy(this); return; }
            Draw(Time.time-start,exit);
        }

        private void OnDisable()
        {
            foreach (var r in hidden) if (r) r.forceRenderingOff = false;
            hidden.Clear();
            if (fx) fx.Recycle();
            if (block) { block.enabled = false; Destroy(block.gameObject); }
            if (block) Destroy(this);
        }

        private static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
        private static float Rand(int index) => Repeat(Sin(index*53.27f + .36f)*171.61f,1);

        // Time is local to the visual. Only the replicated debuff can hold the form.
        private void Draw(float age, float exit)
        {
            bool formed = exit < 0 && age > .065f;
            foreach (var r in hidden) if (r) r.forceRenderingOff = formed;
            float impact = age-Landing;
            float fall = Clamp01(1+impact/.43f);
            float lift = 1-fall*fall;
            float settle = impact < 0 ? 0 : Exp(-impact*21f)*Sin(impact*41f);
            float pulse = 1f+.24f*Sin(age*3.1f)+2.4f*Exp(-Abs(impact)*7);
            block.enabled = formed;
            block.transform.localScale = new Vector3(1.11f,.94f,1.11f)*height;
            block.transform.SetPositionAndRotation(origin+up*(lift-.025f-.031f*settle)*height,
                heading*Quaternion.Euler(-7*lift+settle*5,22*lift,4*lift-settle*3));
            props.SetFloat("_Pulse",pulse);
            block.SetPropertyBlock(props);
            if (!fx) return;
            bool far = Camera.main && (Camera.main.transform.position-origin).sqrMagnitude > 34*34;
            fx.Begin(far);
            if (exit >= 0 || age < 1.05f) Smoke(exit >= 0 ? exit : age, exit >= 0);
            if (formed)
            {
                fx.Project(origin,height*.76f,Surface.Scuff, .76f,.85f-.65f*lift,1);
                fx.Glow(block.transform.position+up*height*.51f, height*.89f,Density.Violet,.39f*pulse);
                if (impact >= 0 && impact < 1.48f) Debris(impact,false);
                for (int i=0;i<(far?5:22);i++)
                {
                    float u=Repeat(age*.53f+Rand(i),1);
                    var pos=block.transform.position+height*(Radial(i*2.4f+age*.31f)*(.37f+.13f*Rand(i+2))+up*u);
                    fx.Fleck(pos,down*height*.034f,height*.005f,new Color(.82f,.45f,3,Sin(u*PI)));
                }
            }
            else if (exit >= 0) Debris(exit,true);
            fx.Finish();
        }

        private void Smoke(float t, bool breaking)
        {
            float spread=1-Exp(-12*t);
            float fade=1-SmoothStep(0,1,InverseLerp(.12f,breaking ? .72f : .74f,t));
            fx.Glow(origin+up*height*.62f,height*1.45f,Density.Violet,Max(0,2-7*t));
            for (int i=0;i<(fx.Distant?6:13);i++)
            {
                float k=Rand(i);
                float radius=height*(.24f+spread*(.29f+k*.28f));
                var center=origin+height*(Radial(i*2.4f)*spread*(.16f+.57f*k)+
                    up*(.2f+Rand(i+13)*(breaking ? .83f : 1.31f)+t*.46f));
                fx.Plume(center-up*radius,up*radius*2,radius,Density.Smoke,t*.54f,fade*fade,i*.083f);
            }
        }

        private void Debris(float t, bool breaking)
        {
            float u=Clamp01(t/(breaking ? .84f : 1.45f));
            float push=1-Exp(-5*t);
            float fade=(1-u)*(1-u);
            if (!breaking)
            {
                for (int i=0;i<(fx.Distant?6:14);i++)
                {
                    float v=Rand(i);
                    var p=origin+Radial(i*2.4f)*height*(.21f+push*(.57f+.54f*v));
                    float h=height*(.21f+push*(.15f+.54f*v));
                    fx.Plume(p+up*.01f-up*h*.26f,up*h,height*(.29f+.33f*push),Density.Dust,t*.55f,fade*2.25f,v);
                }
            }
            for (int i=0;i<(fx.Distant?14:52);i++)
            {
                var v=Radial(i*2.4f);
                float k=Rand(i+4), speed=Rand(i+1);
                float y=(breaking ? .25f+.71f*k : 0)+t*(.55f+1.49f*k)-4.7f*t*t;
                float width=height*(breaking ? .102f : .058f)*(.19f+.81f*k)*(1-u);
                var p=origin+height*(v*(.25f+speed*push*(breaking ? .66f : 1.02f))+up*Max(.008f,y));
                Quaternion spin=Quaternion.Euler(375*k,315*speed,640*Min(t,.4f)*k);
                fx.Rubble(p,spin*right*width,spin*up*width*.84f,new Color(.21f,.16f,.23f,1-u));
                if (breaking && y>0) fx.Fleck(p,v*width,width*.22f,new Color(1.6f,.4f,4,fade));
            }
        }

        // Four hewn faces, chipped corners and a sloped crown. Separate triangle
        // vertices preserve edge normals for depth and shadows.
        private static Mesh CutStone()
        {
            var points=new List<Vector3>();
            Vector3[] ring=null;
            void Layer(float y,float width,float cut,float rough)
            {
                var next=new Vector3[8];
                for (int i=0;i<8;i++)
                {
                    float a=i/2*PI*.5f;
                    next[i]=Radial(a)*(width+.021f*Rand(i+points.Count))+
                        Radial(a+PI*.5f)*((i%2==0?-1:1)*(width-cut))+
                        up*(y+rough*(Rand(i+points.Count)-.5f));
                }
                for (int i=0;i<8;i++)
                {
                    int j=(i+1)%8;
                    if (ring==null) { points.Add(zero); points.Add(next[i]); points.Add(next[j]); }
                    else
                    {
                        points.Add(ring[i]); points.Add(next[i]); points.Add(next[j]);
                        points.Add(ring[i]); points.Add(next[j]); points.Add(ring[j]);
                    }
                    if (y>.95f) { points.Add(up*1.01f); points.Add(next[j]); points.Add(next[i]); }
                }
                ring=next;
            }
            Layer(-.08f,.268f,.081f,0);
            Layer(.09f,.323f,.076f,.083f);
            Layer(.17f,.283f,.068f,.058f);
            Layer(.84f,.266f,.058f,.11f);
            Layer(.93f,.217f,.075f,.103f);
            Layer(.98f,.125f,.042f,.038f);
            var mesh=new Mesh { name="Hewn basalt" };
            var indices=new int[points.Count];
            for(int i=0;i<indices.Length;i++) indices[i]=i;
            mesh.SetVertices(points);
            mesh.triangles=indices;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
