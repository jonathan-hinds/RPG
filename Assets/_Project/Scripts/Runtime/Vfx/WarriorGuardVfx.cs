using RPGClone.Abilities;
using RPGClone.Multiplayer;
using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // Cosmetic only. The server has already accepted the release, including target and prerequisites.
    public sealed partial class WarriorGuardVfx : MonoBehaviour
    {
        static Material steel;
        static readonly int Feet = Shader.PropertyToID("_Feet"), Phase = Shader.PropertyToID("_Phase");
        MageSpellRenderer fx;
        MaterialPropertyBlock props;
        ArmorSurface coating;
        Renderer plate;
        Transform actor, victim, head;
        Vector3 origin, facing, hit;
        float start, height, otherHeight;
        string skill;

        internal static void Play(string id, Transform caster, Transform target, Vector3 endpoint)
        {
            if (!caster || MMORealmConfiguration.IsServerProcess || !Supported()) return;
            if (!steel)
            {
                var shader = Resources.Load<Shader>("WarriorGuard");
                if (!shader || !shader.isSupported) return;
                steel = new Material(shader);
                steel.SetTexture("_Field", Turbulence);
            }
            var effect = new GameObject(id).AddComponent<WarriorGuardVfx>();
            effect.Begin(id,caster,target,endpoint);
        }

        static float Height(Transform root)
        {
            if (!root) return 2;
            if (root.TryGetComponent(out CharacterController body)) return Clamp(body.height*Abs(root.lossyScale.y),.65f,4);
            if (root.TryGetComponent(out CapsuleCollider shape)) return Clamp(shape.bounds.size.y,.65f,4);
            if (root.TryGetComponent(out UnityEngine.AI.NavMeshAgent agent)) return Clamp(agent.height,.65f,4);
            return 2;
        }

        void Begin(string id, Transform caster, Transform target, Vector3 endpoint)
        {
            skill = id;
            start = Time.time;
            actor = caster;
            victim = target;
            height = Height(actor);
            otherHeight = Height(victim);
            origin = caster.position;
            hit = (victim ? victim.position : endpoint) + up*(.54f*otherHeight);
            facing = ProjectOnPlane(hit-origin,up);
            facing = facing.sqrMagnitude < .01f ? actor.forward : facing.normalized;
            fx = Acquire();
            if (id == MMOAbilityDefinition.ChallengeId)
            {
                casterHead = HeadBone(actor);
                if (victim) head = HeadBone(victim);
                props = new MaterialPropertyBlock();
                return;
            }
            bool bash = id == MMOAbilityDefinition.ReprisalId;
            props = new MaterialPropertyBlock();
            coating = new ArmorSurface(transform,actor,steel);
            plate = coating.SurfaceCopy(GuardShieldMesh.Get(bash),null);
            plate.enabled = false;
            if (!bash) coating.Fit();
        }

        void LateUpdate()
        {
            float t = Time.time-start;
            float life = skill == MMOAbilityDefinition.ChallengeId ? 3 : skill == MMOAbilityDefinition.BraceId ? 1.85f : 1.4f;
            if (!actor || !actor.gameObject.activeInHierarchy || t >= life)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Draw(t,Camera.main);
        }

        void OnDisable()
        {
            if (fx) fx.Recycle();
            fx = null;
        }

        void Draw(float t, Camera cameraView)
        {
            float range = cameraView ? Distance(origin,cameraView.transform.position) : 0;
            fx.Begin(range>22);
            if (range<70)
            {
                switch(skill)
                {
                    case MMOAbilityDefinition.ChallengeId: Challenge(t,range,cameraView); break;
                    case MMOAbilityDefinition.BraceId: Brace(t,range); break;
                    case MMOAbilityDefinition.ReprisalId: Reprisal(t); break;
                }
            }
            else
            {
                if (plate) plate.enabled = false;
                HideMarks();
                casterCoating?.Draw(range,props);
                coating?.Draw(range,props);
            }
            fx.Finish();
        }

        static float Seed(int i) => Repeat(Sin(i*74.291f+3.87f)*17312.32f,1);
        static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
        static float Fade(float t) => 1-SmoothStep(0,1,t);

        void Shield(Vector3 p, Quaternion rotation, float scale, Vector4 phase)
        {
            plate.enabled = phase.z>0;
            if (!plate.enabled) return;
            plate.transform.SetPositionAndRotation(p,rotation);
            plate.transform.localScale = one*scale;
            props.SetVector(Feet,new Vector4(origin.x,origin.y,origin.z,1/height));
            props.SetVector(Phase,phase);
            plate.SetPropertyBlock(props);
        }
    }
}
