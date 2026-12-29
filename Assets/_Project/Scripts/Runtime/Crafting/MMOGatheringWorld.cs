using System;
using System.Collections.Generic;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.World;
using UnityEngine;

namespace RPGClone.Crafting
{
    // Even versions are available. Both depletion and respawn invalidate outstanding casts.
    [Serializable]
    public sealed class MMOGatheringSnapshot
    {
        public int[] versions;
    }

    public sealed class MMOResourceNode
    {
        public readonly MMOResourceSite Site;
        public readonly MMOResourceType Type;
        public readonly int Index;
        public int Version { get; private set; }
        public bool Available => (Version & 1) == 0;
        private float returnAt = float.PositiveInfinity;
        private int amount;
        internal readonly MMOGatherReservation Reservation = new();
        internal MMOGatheringView View;

        public MMOResourceNode(int index, MMOResourceSite site, MMOResourceType type)
        {
            Index = index;
            Site = site;
            Type = type;
        }

        internal void ClearProjection()
        {
            Version = 0;
            if (View) View.gameObject.SetActive(false);
        }

        public bool Apply(int revision)
        {
            if (revision <= Version) return false;
            Version = revision;
            return true;
        }

        internal bool Respawn(float now)
        {
            if (Available || now < returnAt) return false;
            ++Version;
            amount = 0;
            return true;
        }

        public bool Check(MMOCrafting owner, int revision, out string failure)
        {
            if (!Available || Version != revision) failure = "That resource is no longer available.";
            else if (Reservation.HeldByOther(owner)) failure = "That resource is in use.";
            else if ((owner.transform.position - Site.position).sqrMagnitude > 25f) failure = "Move closer to gather.";
            else if (Physics.Linecast(owner.transform.position + Vector3.up * 1.3f,
                Site.position + Vector3.up * .55f, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(owner.transform)) failure = "You cannot reach that resource.";
            else
            {
                if (amount == 0) amount = UnityEngine.Random.Range(Type.minYield, Type.maxYield + 1);
                return Type.CanGather(owner.Get(Type.profession)?.WorkingRank ?? 0, owner.GetComponent<MMOInventoryContainer>(),
                    amount, out failure, checkSpace: false);
            }
            return false;
        }

        public bool TryMarker(MMOProfession tracker, Vector3 viewer, float range, out MMOMapMarkerData marker)
        {
            marker = default;
            if (!Available || !tracker || Type.profession != tracker ||
                (viewer - Site.position).sqrMagnitude > range * range) return false;
            marker = new MMOMapMarkerData("resource_" + Index, Type.item.DisplayName,
                $"{tracker.displayName} {Type.required}", Site.position, 0, MMOMapMarkerType.Resource,
                new Color(1f, .84f, .13f), false);
            return true;
        }

        internal bool Prepare(MMOCrafting owner, int revision, out int quantity, out string message)
        {
            quantity = 0;
            message = "Gathering interrupted.";
            if (!MMOGameplaySessionService.IsHostAuthority || !Check(owner, revision, out message)) return false;
            if (UnityEngine.Random.value < Type.FailureChance(owner.Get(Type.profession).WorkingRank))
            {
                message = "Gathering failed. Try again.";
                return false;
            }
            quantity = amount;
            return true;
        }

        internal bool Claim(MMOCrafting owner, int revision, out string message)
        {
            message = "That resource is no longer available.";
            if (!MMOGameplaySessionService.IsHostAuthority || !Reservation.HeldBy(owner) || !Check(owner, revision, out message)) return false;
            var bags = owner.GetComponent<MMOInventoryContainer>();
            using (bags.BeginUpdate())
            {
                if (!bags.CanAddItem(Type.item, amount) || !bags.TryAddItem(Type.item, amount, out _)) { message = "Your bags are full."; return false; }
                ++Version;
                // Roll once on the realm, only after a successful harvest.
                returnAt = Time.time + (Type.profession == MMOProfession.Herbalism
                    ? UnityEngine.Random.Range(600f, 900f) : Type.respawnSeconds);
            }
            message = null;
            return true;
        }
    }

    public sealed class MMOGatheringWorld : MonoBehaviour
    {
        public static MMOGatheringWorld Instance { get; private set; }
        private readonly List<MMOResourceNode> nodes = new();
        private bool synced;
        private float nextRefresh, nextRequest;

        private void Awake()
        {
            Instance = this;
            var data = Resources.Load<MMOGatheringCatalog>("RPGClone/HighlandResources");
            foreach (var site in data.sites)
                nodes.Add(new MMOResourceNode(nodes.Count, site, data.types[site.type]));
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public MMOResourceNode At(int index) => index >= 0 && index < nodes.Count ? nodes[index] : null;

        internal MMOGatheringSnapshot Capture()
        {
            int[] revisions = new int[nodes.Count];
            foreach (var node in nodes) revisions[node.Index] = node.Version;
            return new MMOGatheringSnapshot { versions = revisions };
        }

        internal void Apply(MMOGatheringSnapshot state)
        {
            if (state?.versions?.Length != nodes.Count) return;
            foreach (var node in nodes)
                if (node.Apply(state.versions[node.Index]) && node.View && !node.Available)
                    node.View.gameObject.SetActive(false);
            synced = true;
            nextRefresh = 0;
        }

        private void Update()
        {
            if (!MMONetcodeSessionService.IsConnected)
            {
                if (synced)
                {
                    foreach (var node in nodes) node.ClearProjection();
                    synced = false;
                }
                return;
            }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .35f;
            if (MMOGameplaySessionService.IsHostAuthority)
            {
                bool changed = false;
                foreach (var node in nodes) changed |= node.Respawn(Time.time);
                if (changed) MMORealmMessages.BroadcastResources();
                return;
            }
            if (!synced)
            {
                if (Time.unscaledTime >= nextRequest)
                {
                    nextRequest = Time.unscaledTime + 3;
                    MMORealmCommands.Send("resources.sync");
                }
                return;
            }
            var player = MMOGameplaySessionService.LocalPlayer.PlayerTransform;
            if (!player) return;
            foreach (var node in nodes)
            {
                bool visible = node.Available && (player.position - node.Site.position).sqrMagnitude < 145 * 145;
                if (visible && !node.View) node.View = MMOGatheringView.Create(node, transform);
                if (node.View && node.View.gameObject.activeSelf != visible) node.View.gameObject.SetActive(visible);
            }
        }

        public void AddMarkers(List<MMOMapMarkerData> markers, Transform player, float radius)
        {
            if (!synced || !player || !player.TryGetComponent(out MMOCrafting owner)) return;
            var job = owner.Tracked;
            if (!job || owner.Get(job) == null) return;
            float range = Mathf.Min(85, radius);
            Vector3 viewer = player.position;
            foreach (var node in nodes)
                if (node.TryMarker(job, viewer, range, out var marker)) markers.Add(marker);
        }
    }
}
