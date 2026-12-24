using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using RPGClone.Player;
using RPGClone.Water;
using UnityEngine;

namespace RPGClone.Enemies
{
    // The prefab carries the loadout. Only appearance and swing timing vary at runtime.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MMONpcVisualAuthoring), typeof(MMOPlayerCombatAnimator))]
    [RequireComponent(typeof(MMOEnemyController))]
    [DefaultExecutionOrder(100)]
    public sealed class MMOHumanBandit : MonoBehaviour
    {
        public int AppearanceSeed { get; private set; }
        public int SwingSequence { get; private set; }
        public float SwingDuration => Time.time < swingExpires ? swingDuration : 0f;
        internal readonly MMOShorePursuit Pursuit = new();

        private float swingDuration;
        private float swingExpires;
        private MMOAutoAttackController attack;
        private MMOEnemyController enemy;
        private MMOCombatant combatant;
        private MMOPlayerCombatAnimator presentation;
        private Animator rig;
        private Vector3 restPosition;
        private MMOEnemyGrounding grounding;
        private float groundOffset;
        private static readonly int Death = Animator.StringToHash("Base Layer.CinderhookDeath");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private MMOPlayerLocomotionAnimator movement;
        private AnimatorCullingMode liveCulling;
        private bool dead;
        internal bool DeathSettled => dead && rig && rig.isInitialized && !rig.IsInTransition(0)
            && rig.GetCurrentAnimatorStateInfo(0).fullPathHash == Death
            && rig.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f;
        private WaterTrail trail;

        private void OnEnable()
        {
            enemy = GetComponent<MMOEnemyController>();
            combatant = GetComponent<MMOCombatant>();
            presentation = GetComponent<MMOPlayerCombatAnimator>();
            movement = GetComponent<MMOPlayerLocomotionAnimator>();
            attack = GetComponent<MMOAutoAttackController>();
            attack.AutoAttackWindupStarted += OnWindup;
            rig = transform.Find("Character Visual").GetComponent<Animator>();
            restPosition = rig.transform.localPosition;
        }

        private void OnDisable()
        {
            attack.AutoAttackWindupStarted -= OnWindup;
        }

        private void OnWindup(MMOAutoAttackController source, MMOAbilityDefinition ability,
            MMOCharacterIdentity target, float duration, float impactTime)
        {
            // Weapon users begin their animation before release. Briefly plant the
            // windup, but still let the server reject an out-of-range impact.
            enemy.PlantForSwing(Mathf.Clamp(impactTime - Time.time, 0f, .3f));
            SwingSequence++;
            swingDuration = duration;
            swingExpires = Mathf.Max(impactTime, Time.time) + .25f;
        }

        internal void RollSpawn()
        {
            // Player weapons normally start at skill one. A guard spawns trained.
            if (!TryGetComponent(out MMOWeaponSkillController skills))
                skills = gameObject.AddComponent<MMOWeaponSkillController>();
            skills.SetSkillToCap(MMOCombatResolver.GetWeaponSnapshot(skills.Identity).WeaponType);
            Pursuit.Reset();
            swingExpires = 0f;
            ApplyAppearance(Random.Range(1, int.MaxValue));
        }

        public static (string hair, string color, string face) ResolveAppearance(
            MMOCharacterAppearanceCatalog catalog, int seed)
        {
            var random = new System.Random(seed);
            return (catalog.Hairstyles[random.Next(catalog.Hairstyles.Count)].HairstyleId,
                catalog.HairColors[random.Next(catalog.HairColors.Count)].HairColorId,
                catalog.Faces[random.Next(catalog.Faces.Count)].FaceId);
        }

        private void ApplyAppearance(int seed)
        {
            if (seed == 0 || AppearanceSeed == seed) return;
            AppearanceSeed = seed;
            if (MMORealmConfiguration.IsServerProcess) return;

            var npc = GetComponent<MMONpcVisualAuthoring>();
            var catalog = npc.AppearanceCatalog;
            var look = ResolveAppearance(catalog, seed);
            npc.Configure(catalog, look.hair, look.color, look.face,
                npc.ChestArmor, npc.Gloves, npc.Pants, npc.Boots);
        }

        internal void ApplyRemote(EnemySnapshot state, MMOCharacterIdentity target, bool firstSnapshot)
        {
            bool alive = state.runtimeState == EnemyRuntimeState.Alive;
            combatant.ApplyEnemyPresentationState(alive && state.inCombat);
            if (state.runtimeState == EnemyRuntimeState.Respawning) return;
            ApplyAppearance(state.appearanceSeed);
            SetDead(!alive, firstSnapshot);
            if (SwingSequence == state.swingSequence) return;
            SwingSequence = state.swingSequence;
            if (alive && state.inCombat && state.swingDuration > 0f)
            {
                presentation.NotifyAutoAttackWindup(attack, enemy.Definition.AutoAttackAbility,
                    target, state.swingDuration, Time.time + state.swingDuration);
            }
        }

        internal void SetVisible(bool visible)
        {
            // Equipment is rebuilt when a weapon is drawn. Never re-enable hidden body meshes.
            if (!rig || rig.gameObject.activeSelf == visible) return;
            foreach (Transform child in transform)
            {
                // Loot availability alone controls the glints, including on respawn.
                if (!child.TryGetComponent<Vfx.MMOWorldSparkleEffect>(out _)) child.gameObject.SetActive(visible);
            }
        }

        internal void SetDead(bool value, bool alreadyFallen = false)
        {
            if (dead == value || MMORealmConfiguration.IsServerProcess) return;
            dead = value;
            // Stop pending swing returns, masked attacks and swim pitch before the
            // full-body fall. Keep evaluating out of view so picking can settle.
            if (dead) liveCulling = rig.cullingMode;
            presentation.enabled = !dead;
            movement.enabled = !dead;
            rig.speed = 1f;
            rig.cullingMode = dead ? AnimatorCullingMode.AlwaysAnimate : liveCulling;
            rig.transform.localRotation = Quaternion.identity;
            if (dead)
            {
                rig.transform.localPosition = restPosition + Vector3.up * groundOffset;
                if (alreadyFallen) rig.Play(Death, 0, 1f);
                else rig.CrossFadeInFixedTime(Death, .085f, 0, 0f);
            }
            else
            {
                groundOffset = 0;
                rig.transform.localPosition = restPosition;
                if (rig.isActiveAndEnabled) rig.Play(Locomotion, 0, 0f);
            }
        }

        internal float GroundCorpse(Bounds body)
        {
            if (!dead || !rig) return 0;
            Vector3 probe = body.center;
            probe.y = transform.position.y;
            if (!MMOEnemyGrounding.TryGround(probe, out var hit)) return 0;
            float previous = rig.transform.position.y;
            float baseline = transform.TransformPoint(restPosition + Vector3.up * groundOffset).y;
            float desired = Mathf.Clamp(previous + hit.point.y - body.min.y, baseline, baseline + .55f);
            rig.transform.position += Vector3.up * (desired - previous);
            return desired - previous;
        }

        private void LateUpdate()
        {
            if (dead || MMORealmConfiguration.IsServerProcess || !rig.gameObject.activeSelf) return;
            // Preserve the swim animation's own pitch and pivot offset.
            float offset = grounding.Sample(transform, MMOWaterBody.At(transform.position, MMOWaterBody.FloatDepth - .035f));
            if (offset != groundOffset)
            {
                rig.transform.localPosition += Vector3.up * (offset - groundOffset);
                groundOffset = offset;
            }
            trail.Update(transform.position, enemy.CurrentWorldSpeed);
        }
    }
}
