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
        private float fall;
        private bool dead;
        private WaterTrail trail;

        private void OnEnable()
        {
            enemy = GetComponent<MMOEnemyController>();
            combatant = GetComponent<MMOCombatant>();
            presentation = GetComponent<MMOPlayerCombatAnimator>();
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

        internal void ApplyRemote(EnemySnapshot state, MMOCharacterIdentity target)
        {
            bool alive = state.runtimeState == EnemyRuntimeState.Alive;
            combatant.ApplyEnemyPresentationState(alive && state.inCombat);
            if (state.runtimeState == EnemyRuntimeState.Respawning) return;
            ApplyAppearance(state.appearanceSeed);
            SetDead(!alive);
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
            foreach (Transform child in transform) child.gameObject.SetActive(visible);
        }

        internal void SetDead(bool value)
        {
            if (dead == value || MMORealmConfiguration.IsServerProcess) return;
            dead = value;
            rig.speed = dead ? 0 : 1;
            if (!dead)
            {
                fall = 0;
                groundOffset = 0;
                rig.transform.localPosition = restPosition;
                rig.transform.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (MMORealmConfiguration.IsServerProcess || !rig.gameObject.activeSelf) return;
            if (!dead)
            {
                // Preserve the swim animation's own pitch and pivot offset.
                float offset = grounding.Sample(transform, MMOWaterBody.At(transform.position, MMOWaterBody.FloatDepth - .035f));
                if (offset != groundOffset)
                {
                    rig.transform.localPosition += Vector3.up * (offset - groundOffset);
                    groundOffset = offset;
                }
                trail.Update(transform.position, enemy.CurrentWorldSpeed);
                return;
            }
            fall = Mathf.Min(1, fall + Time.deltaTime * 2.3f);
            float t = Mathf.SmoothStep(0, 1, fall);
            rig.transform.localRotation = Quaternion.Euler(-90 * t, 0, 0);
            rig.transform.localPosition = restPosition + Vector3.up * (groundOffset + .21f * t);
        }
    }
}
