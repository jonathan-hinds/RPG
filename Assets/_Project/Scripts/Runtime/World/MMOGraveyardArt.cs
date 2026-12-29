using UnityEngine;

namespace RPGClone.World
{
    public sealed class MMOGraveyardArt : ScriptableObject
    {
        public Mesh arch, spire, tablet, rail, pillar;
        public Material stone, veil;
        public Shader spirit;
        public AnimationClip death;
        public static MMOGraveyardArt Load() => Resources.Load<MMOGraveyardArt>("RPGClone/Graveyards");
    }
}
