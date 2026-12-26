using RPGClone.Player;
using UnityEngine;

namespace RPGClone.Characters
{
    // Only the ready prefab needs this. Locomotion and stowed models have their own mounts.
    [DisallowMultipleComponent]
    public sealed class MMODirectionalWeaponGrip : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Quaternion restingSocketRotation;
        [SerializeField] private float fullSwingAngle;
        [SerializeField] private float gripHeight;
        [SerializeField] private Vector3 readyPosition;
        [SerializeField] private Quaternion readyRotation;
        [SerializeField] private Vector3 swingPosition;
        [SerializeField] private Quaternion swingRotation;
        private static readonly int Slash = Animator.StringToHash(MMOPlayerCombatAnimationSet.UpperBodyOneHandAttackStatePath);
        private static readonly int Chop = Animator.StringToHash(MMOPlayerCombatAnimationSet.UpperBodyTwoHandAttackStatePath);
        private Animator animator;
        private int upperBody = -1;

        private void LateUpdate() => ApplySocketPose();

        public void ApplySocketPose()
        {
            Transform socket = transform.parent;
            if (!socket || !model) return;

            // The idle clips hold cc_weapon.r fixed under hand.r. MMOWeaponSwingBaker
            // turns that socket during the cut. Read the evaluated pose so both animator
            // layers, crossfades and remote actors use the same orientation.
            float angle = Quaternion.Angle(restingSocketRotation, socket.localRotation);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, fullSwingAngle, angle));
            Quaternion rotation = Quaternion.Slerp(readyRotation, swingRotation, weight);
            if (weight > 0f)
                rotation *= Quaternion.AngleAxis(UpperBodyRoll() * weight, Vector3.up);
            Vector3 grip = Vector3.up * gripHeight;
            Vector3 center = Vector3.Lerp(readyPosition + readyRotation * grip,
                swingPosition + swingRotation * grip, weight);
            model.SetLocalPositionAndRotation(center - rotation * grip, rotation);
        }

        // The running attack omits the hip turn. Roll around the handle to follow
        // the narrower arc, then unwind as the strike passes into recovery.
        private float UpperBodyRoll()
        {
            if (!animator || upperBody < 0)
            {
                animator = GetComponentInParent<Animator>();
                if (!animator || !animator.runtimeAnimatorController) return 0f;
                upperBody = animator.GetLayerIndex(MMOPlayerCombatAnimationSet.UpperBodyLayerName);
            }
            if (upperBody < 0 || !animator.isInitialized) return 0f;
            float layerWeight = animator.GetLayerWeight(upperBody);
            if (layerWeight <= 0f) return 0f;
            var state = animator.GetCurrentAnimatorStateInfo(upperBody);
            bool chop = state.fullPathHash == Chop;
            if (!chop && state.fullPathHash != Slash) return 0f;
            float phase = state.normalizedTime;
            float enter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.43f, phase));
            float exit = chop
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.57f, 0.42f, phase))
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.46f, phase));
            return layerWeight * enter * exit * (chop ? -56f : 27f);
        }
    }
}
