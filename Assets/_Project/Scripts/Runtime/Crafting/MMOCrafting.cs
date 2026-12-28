using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Loot;
using RPGClone.Player;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.Crafting
{
    // The realm actor advances crafting and gathering. The client receives a read-only timer.
    public sealed class MMOCrafting : MonoBehaviour
    {
        public List<MMOProfessionProgress> Progress { get; private set; } = new();
        public MMOProfessionProgress Get(MMOProfession profession) => Progress.Find(p => p.id == profession.id);
        public void Restore(List<MMOProfessionProgress> state)
        {
            Progress = MMOProfessionProgress.Copy(state);
            if (Tracked && Get(Tracked) == null) Tracked = null;
            // Preserve the two purchased cooking slots in existing characters.
            // Already crafted food keeps its original item ID and effects.
            var cooking = Progress.Find(p => p.id == "cooking");
            if (cooking == null) return;
            void ReplaceLearned(string previous, string replacement)
            {
                if (cooking.recipes.RemoveAll(id => id == previous) > 0 && !cooking.recipes.Contains(replacement))
                    cooking.recipes.Add(replacement);
            }
            ReplaceLearned("salt_cured_wolf", "spiralhorn_jerky");
            ReplaceLearned("razorcrag_roast", "sage_roasted_spiralhorn");
        }

        public const int PrimaryLimit = 2;
        public int PrimaryCount
        {
            get
            {
                int used = 0;
                foreach (var entry in Progress)
                    if (entry.skill > 0 && MMOProfession.FindProfession(entry.id)?.secondary != true) used++;
                return used;
            }
        }

        private MMOProfession profession;
        private MMORecipe current;
        private int targetIndex;
        private string targetId;
        private bool confirmed;
        private Vector3 origin;
        private float finish;
        // Gathering grants directly to bags. Only a committed yield plays the short kneel.
        private const float GatherLootDuration = .68f;
        private float gatherLootUntil;
        internal bool ShowGatherLoot => Time.time < gatherLootUntil;
        private int remaining;
        private MMOLootableCorpse skinTarget;
        private string skinKillId;
        private MMOResourceNode resource;
        private int resourceVersion;
        public MMOProfession Tracked { get; private set; }

        public bool ToggleTracking(MMOProfession job, out string failure)
        {
            failure = "Learn this profession first.";
            if (!job || !job.trackingAbility || (Get(job)?.skill ?? 0) < 1) return false;
            Tracked = Tracked == job ? null : job;
            failure = null;
            return true;
        }
        public bool Busy => remaining > 0;
        public static event System.Action<string> GatheringNotice;
        public string Status { get; private set; }

        public bool CanLearn(MMOProfession job, MMORecipe recipe, out string result)
        {
            var progress = Get(job);
            int skill = progress?.skill ?? 0;
            if (recipe == null ? skill > 0 : progress != null && progress.recipes.Contains(recipe.Id))
                result = "Already learned.";
            else if (recipe == null && !job.secondary && PrimaryCount >= PrimaryLimit)
                result = "Both primary profession slots are full.";
            else if (recipe != null && (skill == 0 || skill < recipe.required))
                result = $"Requires {job.displayName} {recipe.required}.";
            else if (GetComponent<MMOCurrencyWallet>().Copper < (recipe?.trainingCopper ?? job.trainingCopper))
                result = "You do not have enough money.";
            else
            {
                result = "Available.";
                return true;
            }
            return false;
        }

        public bool Learn(MMOProfession job, MMORecipe recipe, out string result)
        {
            if (!CanLearn(job, recipe, out result)) return false;
            if (!GetComponent<MMOCurrencyWallet>().TrySpendCopper(recipe?.trainingCopper ?? job.trainingCopper)) return false;
            if (recipe == null)
            {
                var progress = new MMOProfessionProgress { id = job.id, skill = 1 };
                foreach (var starter in job.recipes)
                    if (starter.required == 1 && starter.trainingCopper == 0) progress.recipes.Add(starter.Id);
                Progress.Add(progress);
                if (job.trackingAbility) GetComponent<MMOAbilitySystem>()?.LearnAbility(job.trackingAbility);
            }
            else Get(job).recipes.Add(recipe.Id);
            result = null;
            return true;
        }

        public bool StartBatch(MMOProfession job, string id, int count, out string failure,
            int index = 0, string expected = null, bool confirm = false)
        {
            failure = "That recipe is unavailable.";
            var recipe = job.Find(id);
            var progress = Get(job);
            if (Busy || recipe == null || progress == null || progress.skill < recipe.required ||
                !progress.recipes.Contains(id) || count < 1) return false;
            var bags = GetComponent<MMOInventoryContainer>();
            if (!Ready(out failure)) return false;
            if (recipe.Targeted)
            {
                if (job != MMOProfession.Enchanting || count != 1 ||
                    !MMOEnchanting.Check(bags, recipe, index, expected, confirm, out failure)) return false;
                targetIndex = index;
                targetId = expected;
                confirmed = confirm;
            }
            else if (!recipe.TryMake(bags, false, out failure)) return false;
            profession = job;
            current = recipe;
            GetComponent<MMOAutoAttackController>()?.StopAutoAttack();
            origin = transform.position;
            remaining = Mathf.Min(count, recipe.Available(bags));
            finish = Time.time + recipe.seconds;
            Status = null;
            return true;
        }

        public bool StartSkinning(MMOLootableCorpse corpse, string killId, out string failure)
        {
            failure = "You are busy.";
            var actor = GetComponent<MMORealmActor>();
            if (Busy || !actor || !corpse || actor.IsInteracting || !Ready(out failure) ||
                !corpse.TrySkin(actor, killId, false, out _, out failure)) return false;
            profession = MMOProfession.Skinning;
            skinTarget = corpse;
            skinKillId = killId;
            GetComponent<MMOAutoAttackController>()?.StopAutoAttack();
            origin = transform.position;
            finish = Time.time + MMOSkinningTable.Seconds;
            remaining = 1;
            Status = null;
            return true;
        }

        public bool StartGathering(MMOResourceNode node, int revision, out string failure)
        {
            failure = "You are busy.";
            var actor = GetComponent<MMORealmActor>();
            if (!actor || Busy || actor.IsInteracting || node == null || !Ready(out failure) ||
                !node.Check(this, revision, out failure)) return false;
            resource = node;
            resourceVersion = revision;
            profession = node.Type.profession;
            GetComponent<MMOAutoAttackController>()?.StopAutoAttack();
            origin = transform.position;
            finish = Time.time + node.Type.seconds;
            remaining = 1;
            Status = null;
            return true;
        }

        private void AwardSkill(float chance)
        {
            if (chance >= 1 || Random.value < chance)
            {
                var progress = Get(profession);
                progress.skill++;
                Status += $"  {profession.displayName} increased to {progress.skill}.";
            }
        }

        private bool Ready(out string failure)
        {
            var motor = GetComponent<MMOPlayerMotor>();
            var combat = GetComponent<MMOCombatant>();
            if (!combat.IsAlive || combat.IsInCombat)
                failure = "You cannot work in combat.";
            else if (!motor.IsGrounded || motor.CurrentPlanarSpeed > .05f || Busy && (transform.position - origin).sqrMagnitude > .04f)
                failure = "Stand still on land.";
            else if (GetComponent<MMOAbilitySystem>().IsCasting || GetComponent<MMOCharacterBuffController>().IsEatingOrDrinking)
                failure = "You are busy.";
            else
            {
                failure = null;
                return true;
            }
            return false;
        }

        public void StopBatch(string reason)
        {
            current = null;
            targetId = null;
            confirmed = false;
            resource = null;
            skinTarget = null;
            skinKillId = null;
            remaining = 0;
            Status = reason;
        }

        public void Tick(MMORealmActor actor)
        {
            if (!Busy) return;
            if (!Ready(out string reason)) StopBatch(reason);
            else if (resource != null && resource.Version != resourceVersion)
                StopBatch("Someone has already gathered that resource.");
            else if (Time.time < finish) return;
            else if (resource != null)
            {
                if (!resource.Finish(this, resourceVersion, out reason)) StopBatch(reason);
                else
                {
                    Status = reason;
                    AwardSkill(resource.Type.Chance(Get(profession).skill));
                    gatherLootUntil = Time.time + GatherLootDuration;
                    StopBatch(Status);
                    MMORealmServer.RequestCheckpoint();
                    MMORealmMessages.BroadcastResources();
                }
            }
            else if (current?.Targeted == true)
            {
                if (PlayerInteraction.MMOPlayerInteractionState.FindCurrentTrade(actor.CharacterId) != null)
                    StopBatch("Finish trading first.");
                else if (!MMOEnchanting.Finish(GetComponent<MMOInventoryContainer>(), current, targetIndex, targetId,
                    confirmed, out reason, out bool skillRoll)) StopBatch(reason);
                else
                {
                    Status = reason;
                    if (skillRoll) AwardSkill(current.Chance(Get(profession).skill, profession.cap));
                    StopBatch(Status);
                    MMORealmServer.RequestCheckpoint();
                }
            }
            else if (skinKillId != null)
            {
                if (!skinTarget) StopBatch("The corpse is gone.");
                else if (!skinTarget.TrySkin(actor, skinKillId, true, out var item, out reason)) StopBatch(reason);
                else
                {
                    Status = $"Received {item.DisplayName}.";
                    AwardSkill(MMOSkinningTable.Chance(skinTarget.SkinningLevel, Get(profession).skill, profession.cap));
                    gatherLootUntil = Time.time + GatherLootDuration;
                    StopBatch(Status);
                    MMORealmServer.RequestCheckpoint();
                }
            }
            else
            {
                var bags = GetComponent<MMOInventoryContainer>();
                if (!current.TryMake(bags, true, out reason)) StopBatch(reason);
                else
                {
                    var progress = Get(profession);
                    float chance = current.Chance(progress.skill, profession.cap);
                    Status = $"Created {current.output.DisplayName}.";
                    if (!MMOEnchanting.IsImprint(current.output)) AwardSkill(chance);
                    if (--remaining == 0) StopBatch(Status);
                    else if (!current.TryMake(bags, false, out reason)) StopBatch(reason);
                    else finish = Time.time + current.seconds;
                    MMORealmServer.RequestCheckpoint();
                }
            }
            actor.PublishCharacter();
        }

        public void Capture(MMOActivitySnapshot state)
        {
            state.profession = profession ? profession.id : null;
            state.recipe = current?.Id;
            state.tracking = Tracked ? Tracked.id : null;
            state.gathering = resource?.Type.item.DisplayName;
            state.duration = resource?.Type.seconds ?? current?.seconds ?? MMOSkinningTable.Seconds;
            state.serverTime = Unity.Netcode.NetworkManager.Singleton.ServerTime.Time;
            state.crafts = remaining;
            state.craftSeconds = Busy ? Mathf.Max(0, finish - Time.time) : 0;
            state.gatherLootSeconds = Mathf.Max(0, gatherLootUntil - Time.time);
            state.status = Status;
        }

        public MMOActivitySnapshot Activity { get; private set; }
        public float SecondsLeft => Activity == null ? 0 : Mathf.Max(0, Activity.craftSeconds - (Time.time - received));
        private float received;
        public void Project(MMOActivitySnapshot state)
        {
            if (state == null || Activity != null && state.sequence <= Activity.sequence) return;
            float age = (float)System.Math.Max(0, Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - state.serverTime);
            received = Time.time - age;
            gatherLootUntil = received + state.gatherLootSeconds;
            bool finishedGathering = Activity?.crafts > 0 && state.crafts == 0 &&
                state.profession == Activity.profession && MMOProfession.FindProfession(state.profession)?.gathering == true;
            Activity = state;
            Tracked = string.IsNullOrEmpty(state.tracking) ? null : MMOProfession.FindProfession(state.tracking);
            if (finishedGathering && !string.IsNullOrEmpty(state.status)) GatheringNotice?.Invoke(state.status);
            if (!TryGetComponent(out MMOCharacterBuffController buffs) && !string.IsNullOrEmpty(state.stance))
                buffs = gameObject.AddComponent<MMOCharacterBuffController>();
            if (buffs)
            {
                buffs.ProjectStance(state);
                buffs.ProjectMeals(state);
                buffs.ProjectBrews(state, age);
            }
        }
    }

    [System.Serializable]
    public sealed class MMOActivitySnapshot
    {
        public long sequence;
        public double serverTime;
        public string profession, recipe, status, food, wellFed, tracking, gathering;
        public string stance;
        public double stanceStarted, stanceReady, reprisalUntil;
        public float duration;
        public int crafts;
        public float craftSeconds, eatingSeconds, wellFedSeconds, gatherLootSeconds;
        public MMOBrewTimers brews;
    }
}
