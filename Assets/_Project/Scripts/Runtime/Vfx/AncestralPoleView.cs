using RPGClone.Abilities;
using Unity.Netcode;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // The pole's pose is a projection of the last confirmed order and movement transition.
    // Neither animation completion nor frame rate can select an aura.
    public sealed class AncestralPoleView : MonoBehaviour
    {
        const float Height = .64f, Impact = .39f, Lock = .68f;
        static readonly Material[] wood = new Material[4];
        static readonly Mesh[] models = new Mesh[4];
        static readonly int Phase = Shader.PropertyToID("_Phase");
        readonly Renderer[] carvings = new Renderer[4];
        MaterialPropertyBlock properties;
        MageSpellRenderer fx;
        TotemPole pole;
        double lastGroundChange;
        Vector3 ground, follow;
        float yaw;
        bool initialized;
        Transform root;

        internal static void Project(Transform actor, TotemPole state)
        {
            if (!actor.TryGetComponent(out AncestralPoleView view))
            {
                if (state.order == 0) return;
                view = actor.gameObject.AddComponent<AncestralPoleView>();
            }
            view.pole = state;
            view.enabled = state.order != 0;
        }

        void LateUpdate()
        {
            if (pole.order == 0 || !NetworkManager.Singleton) return;
            Draw(pole, NetworkManager.Singleton.ServerTime.Time, Time.deltaTime, Camera.main);
        }

        void OnDisable()
        {
            if (root) root.gameObject.SetActive(false);
            if (fx)
            {
                if (Application.isPlaying) fx.Recycle();
                else DestroyImmediate(fx.gameObject);
                fx = null;
            }
            initialized = false;
        }

        void OnDestroy() => ReleaseGeometry();

        public void ReleaseGeometry()
        {
            OnDisable();
            if (!root) return;
            if (Application.isPlaying) Destroy(root.gameObject);
            else DestroyImmediate(root.gameObject);
        }

        Renderer Carving(int index)
        {
            if (carvings[index]) return carvings[index];
            var animal = Totem.All[index];
            if (!wood[index])
            {
                string path = "Totems/" + animal.Beast;
                models[index] = Resources.Load<GameObject>(path).GetComponentInChildren<MeshFilter>().sharedMesh;
                wood[index] = new Material(Resources.Load<Shader>("Totems/Ancestor"));
                wood[index].SetTexture("_Wood", Resources.Load<Texture2D>(path + "Wood"));
                wood[index].SetTexture("_Paint", Resources.Load<Texture2D>("Totems/" + animal.Element));
                wood[index].SetTexture("_Field", Turbulence);
                wood[index].SetFloat("_Wolf", index==0 ? 1 : 0);
            }
            var obj = new GameObject(animal.Title);
            obj.transform.SetParent(root, false);
            obj.AddComponent<MeshFilter>().sharedMesh = models[index];
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = wood[index];
            return carvings[index] = renderer;
        }

        static float Ease(float u) => SmoothStep(0, 1, u);
        static float Seed(int i) => Repeat(Sin(i*17.61f+4.9f)*5431.54f,1);
        static Vector3 Outward(float a) => new(Cos(a),0,Sin(a));
        static int Count(int order) => order >= 1000 ? 4 : order >= 100 ? 3 : order >= 10 ? 2 : order > 0 ? 1 : 0;
        static int Slot(int order, int digit)
        {
            for (int level = Count(order)-1; order != 0; order /= 10, level--)
                if (order % 10 == digit) return level;
            return -1;
        }

        static Vector3 Floor(Vector3 p)
        {
            float best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(p+up*1.4f, down, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.normal.y > .53f && hit.point.y > best && !hit.collider.GetComponentInParent<Combat.MMOCombatant>())
                    best = hit.point.y;
            if (!float.IsNegativeInfinity(best)) p.y = best-.025f;
            return p;
        }

        public void Draw(TotemPole state, double now, float dt, Camera cameraView)
        {
            if (!root)
            {
                root = new GameObject("Ancestral pole").transform;
                properties = new MaterialPropertyBlock();
            }
            if (!fx && Supported()) fx = Acquire();
            if (state.order == 0) { root.gameObject.SetActive(false); return; }
            float t = (float)(now % 1024), cast = Max(0,(float)(now-state.castAt));
            float age = state.changedAt == 0 ? 100 : Max(0,(float)(now-state.changedAt));
            float heading = transform.eulerAngles.y;
            Vector3 target = transform.position + TotemPole.Offset(heading);
            if (!initialized || lastGroundChange != state.changedAt)
            {
                ground = state.changedAt == 0 ? target : Floor(state.anchor);
                lastGroundChange = state.changedAt;
            }
            if (!initialized) { follow = target; yaw = heading; initialized = true; }
            pole = state;
            follow = Vector3.Lerp(follow, target, 1-Exp(-dt*9));
            yaw = LerpAngle(yaw, heading, 1-Exp(-dt*8));
            float floatHeight = .52f+.074f*Sin(2.31f*t);
            Vector3 start = follow + up*floatHeight;
            float flight;
            if (state.planted)
            {
                float drop = Clamp01((age-.13f)/(Impact-.13f));
                flight = 1-drop*drop*drop;
                start = Vector3.Lerp(start,ground+up*(floatHeight+.105f),Ease(age/.135f));
                start = Vector3.Lerp(ground,start,flight);
            }
            else
            {
                flight = Ease(age/.39f);
                float rush = Ease((age-.22f)/.69f);
                start = Vector3.Lerp(ground+up*(flight*.84f),start,rush)+up*(Sin(PI*rush)*.54f);
            }
            var rot = Quaternion.Euler(0,LerpAngle(state.yaw,yaw,flight)+180,flight*Sin(1.77f*t)*2.8f);
            float distance = cameraView ? Distance(cameraView.transform.position,start) : 0;
            root.gameObject.SetActive(distance < 76);
            fx?.Begin(distance > 23);
            if (distance >= 76) { fx?.Finish(); return; }

            int count = Count(state.order);
            float reveal = state.planted ? Ease((age-Impact+.05f)/.65f) : 1-Ease(age/.38f);
            for (int i=0;i<4;i++)
            {
                int slot = Slot(state.order,i+1);
                if (slot < 0) { if (carvings[i]) carvings[i].enabled = false; continue; }
                int old = Slot(state.previous,i+1);
                var carving = Carving(i);
                carving.enabled = true;
                float level = old < 0 ? slot : Lerp(old,slot,Ease((cast-.19f)/.26f));
                float presence = 1, pulse = 0, solid = Clamp01(reveal*count-slot);
                Vector3 axis = rot*up;
                Vector3 pos = start+axis*(Height*level);
                Quaternion spin = rot;
                if (slot == count-1 && cast < 1.12f)
                {
                    float pull = Pow(Clamp01((cast-.41f)/.27f),2.6f);
                    float outwards = old < 0 ? 1 : Ease(cast/.18f);
                    float side = (1-pull)*outwards;
                    float rise = old < 0 ? 1 : Ease((cast-.14f)/.31f);
                    float lift = (.17f+.16f*Ease(cast/.43f))*side;
                    pos = start + axis*(Height*Lerp(old,slot,rise)+lift) - rot*right*(.83f*side);
                    spin *= Quaternion.Euler(0,side*(44-60*Ease(cast/.38f)),side*12);
                    presence = old < 0 ? Ease(cast/.32f) : 1;
                    pulse = Exp(-Abs(cast-Lock)*17);
                    solid *= old < 0 ? Ease((cast-Lock)/.4f) : 1-Ease(cast/.13f)+Ease((cast-Lock)/.4f);
                    if (fx) Manifest(pos,cast,pulse);
                }
                carving.transform.SetPositionAndRotation(pos,spin);
                carving.transform.localScale = one*Height;
                properties.SetVector(Phase,new Vector4(solid,presence,t,pulse));
                carving.SetPropertyBlock(properties);
            }
            if (fx)
            {
                if (state.planted && age >= Impact)
                {
                    fx.Project(ground,.43f,Surface.Fault,0,.8f,.78f);
                    if (age < Impact+1) Land(age-Impact);
                }
                // The blue front sheds sparks as it passes each joint.
                if (reveal > 0 && reveal < 1)
                {
                    var seam = start+rot*up*(Height*count*reveal);
                    fx.Glow(seam,.5f,Density.Cold,.52f);
                    for(int i=0;i<(fx.Distant?7:24);i++)
                    {
                        float u=Repeat(age*3+Seed(i),1);
                        var dir=Outward(i*2.4f);
                        fx.Fleck(seam+dir*(.14f+.21f*u)+up*(u*u*.4f),down*.053f,.012f,
                            new Color(.34f,1.6f,2.55f,Sin(PI*u)));
                    }
                }
                if (flight > 0 && !fx.Distant && (count > 1 || cast >= Lock))
                    for (int i=0;i<16;i++)
                    {
                        float u = Repeat(t*.39f+Seed(i),1);
                        Vector3 p=start+Outward(i*2.4f+u*1.8f)*(.18f+.125f*Seed(i+24))+up*(u*Height*count);
                        fx.Fleck(p,down*.038f,.009f,new Color(.26f,1.72f,2.93f,flight*Sin(PI*u)));
                    }
                fx.Finish();
            }
        }

        void Manifest(Vector3 p, float t, float pulse)
        {
            float power = Sin(PI*Clamp01(t/.65f));
            fx.Glow(p+up*.3f,.62f,Density.Cold,.75f*power);
            if (power > .02f)
                for (int j=0;j<(fx.Distant?1:4);j++)
                {
                    var radial=Outward(j*1.57f+t*3.1f);
                    fx.Plume(p+radial*.2f-down*.03f,up*(.54f+.18f*Seed(j+11))-radial*.12f,
                        .155f,Density.Hoarfrost,t,.59f*power,j);
                }
            fx.Glow(p,.73f,Density.Cold,pulse);
            for (int i=0;i<(fx.Distant?10:34);i++)
            {
                var d=Outward(i*2.4f+t*.8f);
                float u=Clamp01((t-.14f*Seed(i))/.51f);
                float age=t-Lock;
                if (age<0)
                    fx.Fleck(p+d*(.18f+.6f*(1-u)*(1-u))+up*(Seed(i+13)*.72f),
                        (d-down*.5f)*.084f,.013f,new Color(.27f,2.15f,3.46f,Sin(PI*u)));
                else
                {
                    var v=d*(.7f+Seed(i+2)*1.6f)+up*Seed(i);
                    fx.Fleck(p+age*v, v*.036f,.014f,new Color(.4f,2.36f,3.15f,1-Ease(age/.35f)));
                }
            }
        }

        void Land(float age)
        {
            for (int i=0;i<(fx.Distant?4:10);i++)
            {
                var d=Outward(i*2.4f);
                fx.Plume(ground+d*age*.73f,d*(.16f+age*1.3f)+up*(.095f+.32f*age),
                    .17f+.32f*age,Density.Dust,age,.91f*(1-Ease(age/.86f)),i);
            }
            for (int i=0;i<(fx.Distant?9:28);i++)
            {
                var d=Outward(i*2.4f);
                var p=ground+age*(d*(1+Seed(i)*2.4f)+up*(1.21f+2.4f*Seed(i+33)-7.8f*age));
                if (p.y<ground.y) continue;
                var q=Quaternion.AngleAxis(age*(270+Seed(i+3)*690),d);
                float size=.012f+.047f*Seed(i+9);
                fx.Rubble(p,q*right*size,q*up*size*1.2f,new Color(.29f,.18f,.094f,1-Ease(age)));
            }
        }
    }
}
