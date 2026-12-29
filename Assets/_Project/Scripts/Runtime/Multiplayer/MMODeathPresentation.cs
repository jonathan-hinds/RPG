using System.Collections.Generic;
using RPGClone.Player;
using RPGClone.Services;
using RPGClone.UI;
using RPGClone.World;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    public sealed class MMODeathPresentation : MonoBehaviour
    {
        private int revision;
        private string characterId;
        private MMODeathWalk state;
        private bool owner;
        private MMOSpiritRender spirit;
        private MMODeathDialog dialog;
        private GameObject body;
        private Transform rig;
        private AnimationClip clip;
        private float elapsed;

        internal static void Project(GameObject actor, MMOSessionParticipantSnapshot snapshot, bool local)
        {
            if (snapshot.activity == null || snapshot.activity.death.revision == 0) return;
            if (!actor.TryGetComponent(out MMODeathPresentation view))
                view = actor.AddComponent<MMODeathPresentation>();
            var life = snapshot.activity.death;
            if (life.revision == view.revision)
            {
                if (local && life.phase != MMOLifePhase.Living && !view.dialog) view.dialog = MMODeathDialog.Create(actor.transform);
                if (view.dialog) view.dialog.Sync(life, snapshot.activity.sequence);
                return;
            }

            view.revision = life.revision;
            view.owner = local;
            view.characterId = snapshot.characterId;
            view.state = life;
            if (local)
                actor.GetComponent<MMOPlayerMotor>().SetLife(life, snapshot.characterData.position.ToVector3(),
                    Quaternion.Euler(snapshot.characterData.rotationEuler.ToVector3()));
            else actor.GetComponent<MMORemotePlayerLocomotionSource>().ResetInterpolation();

            if (!view.spirit) view.spirit = actor.GetComponent<MMOSpiritRender>();
            if (life.phase == MMOLifePhase.Living)
            {
                view.Clear();
                return;
            }

            if (!view.spirit) view.spirit = actor.AddComponent<MMOSpiritRender>();
            view.spirit.Configure(false, local && life.phase == MMOLifePhase.Spirit);
            view.spirit.enabled = true;
            if (local)
            {
                if (!view.dialog) view.dialog = MMODeathDialog.Create(actor.transform);
                if (view.dialog) view.dialog.Sync(life, snapshot.activity.sequence);
            }
            if (life.phase == MMOLifePhase.Fallen && view.body)
            {
                Destroy(view.body);
                view.body = null;
            }
            view.enabled = true;
        }

        private void LateUpdate()
        {
            if (state.phase == MMOLifePhase.Living) return;
            if (!body)
            {
                body = CreateBody(transform, state, out rig);
                if (!body) return;
                clip = MMOGraveyardArt.Load().death;
                elapsed = state.phase == MMOLifePhase.Spirit ? clip.length :
                    Mathf.Clamp(MMODeathWalk.ReleaseDelay - state.secondsLeft,0,clip.length);
                clip.SampleAnimation(rig.gameObject, elapsed);
            }
            if (elapsed < clip.length)
            {
                elapsed = Mathf.Min(clip.length, elapsed + Time.deltaTime);
                clip.SampleAnimation(rig.gameObject, elapsed);
            }
            spirit.Hidden = state.phase == MMOLifePhase.Fallen || !owner &&
                MMORealmGroups.Find(MMOGameplaySessionService.LocalPlayer.CharacterId)?.members.Contains(characterId) != true;
        }

        private void Clear()
        {
            if (body) Destroy(body);
            if (dialog) Destroy(dialog.gameObject);
            if (spirit) spirit.enabled = false;
            enabled = false;
        }

        private void OnDestroy() => Clear();

        // Copy only the visible rig and bound meshes. No player, collider, network or
        // animation controller is ever instantiated for a corpse.
        public static GameObject CreateBody(Transform actor, MMODeathWalk state, out Transform rig)
        {
            rig = null;
            var animator = actor.GetComponentInChildren<Animator>();
            if (!animator) return null;
            var root = new GameObject("Fallen " + actor.name);
            root.transform.SetPositionAndRotation(state.corpse,Quaternion.Euler(0,state.yaw,0));
            root.transform.localScale = actor.lossyScale;
            var wardrobe = root.AddComponent<MMOCorpseMaterials>();
            var bones = new Dictionary<Transform,Transform> { [actor] = root.transform };
            Transform Copy(Transform source)
            {
                if (!source) return null;
                if (bones.TryGetValue(source,out var bone)) return bone;
                bone = new GameObject(source.name).transform;
                bone.SetParent(Copy(source.parent),false);
                bone.SetLocalPositionAndRotation(source.localPosition,source.localRotation);
                bone.localScale = source.localScale;
                bones.Add(source,bone);
                return bone;
            }
            rig = Copy(animator.transform);
            foreach (var original in actor.GetComponentsInChildren<Renderer>())
            {
                if (!original.enabled || original.GetComponent<TextMesh>()) continue;
                Renderer display;
                if (original is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    var copy = Copy(skin.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                    copy.sharedMesh = skin.sharedMesh;
                    copy.rootBone = Copy(skin.rootBone);
                    copy.bones = System.Array.ConvertAll(skin.bones,Copy);
                    copy.updateWhenOffscreen = true;
                    display = copy;
                }
                else if (original is MeshRenderer && original.TryGetComponent(out MeshFilter filter))
                {
                    var holder = Copy(original.transform).gameObject;
                    holder.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    display = holder.AddComponent<MeshRenderer>();
                }
                else continue;
                display.sharedMaterials = wardrobe.Capture(original);
                if (original.HasPropertyBlock())
                {
                    var properties = new MaterialPropertyBlock();
                    original.GetPropertyBlock(properties);
                    display.SetPropertyBlock(properties);
                }
            }
            // Player builds require an Animator at the binding root to sample a
            // non-legacy clip. Leave it controllerless so locomotion cannot take
            // over the final pose, even after the spirit leaves the area.
            var corpseAnimator = rig.gameObject.AddComponent<Animator>();
            corpseAnimator.applyRootMotion = false;
            corpseAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return root;
        }
    }
}
