using RPGClone.Multiplayer;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Crafting
{
    // Shared point-and-click presentation for plants, ore and other gathering sites.
    public sealed class MMOGatheringView : MonoBehaviour
    {
        private MMOResourceNode node;
        private MeshRenderer model;
        private MaterialPropertyBlock hover;
        public MMOResourceType Resource => node.Type;

        public static MMOGatheringView Create(MMOResourceNode node, Transform parent)
        {
            var go = new GameObject(node.Type.item.DisplayName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(node.Site.position, Quaternion.Euler(0, node.Site.heading, 0));
            go.transform.localScale = Vector3.one * node.Site.scale;
            var view = go.AddComponent<MMOGatheringView>();
            view.node = node;
            go.AddComponent<MeshFilter>().sharedMesh = node.Type.mesh;
            view.model = go.AddComponent<MeshRenderer>();
            view.model.sharedMaterial = node.Type.material;
            var bounds = node.Type.mesh.bounds;
            var collider = go.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.center = bounds.center;
            collider.height = bounds.size.y;
            collider.radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * .84f;
            return view;
        }

        public void Highlight(bool on)
        {
            if (on && hover == null)
            {
                hover = new MaterialPropertyBlock();
                hover.SetVector("_BaseColor", new Vector4(1.25f, 1.21f, 1.11f, 1));
                hover.SetVector("_EmissionColor", new Vector4(.32f, .28f, .17f, 1));
            }
            model.SetPropertyBlock(on ? hover : null);
        }

        public string Requirement()
        {
            int skill = MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOCrafting owner)
                ? owner.Get(Resource.profession)?.WorkingRank ?? 0 : 0;
            string verb = skill < Resource.required ? "Requires" : "Right-click to gather •";
            return $"<color=#{Resource.ColorHex(skill)}>{verb} {Resource.profession.displayName} {Resource.required}</color>";
        }

        public void Gather() => MMORealmCommands.Send("resource.gather", index: node.Index, otherIndex: node.Version);
        private void OnDisable() { if (model) Highlight(false); }
    }
}
