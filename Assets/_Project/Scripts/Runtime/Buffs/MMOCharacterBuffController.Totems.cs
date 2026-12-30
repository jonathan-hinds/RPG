using RPGClone.Abilities;
using RPGClone.Multiplayer;
using UnityEngine;

namespace RPGClone.Buffs
{
    public sealed partial class MMOCharacterBuffController
    {
        private long lastTotemSequence;
        internal int TotemEffects { get; private set; }

        // Low nibble holds personal spirits, high nibble holds planted blessings.
        // Two providers never double a blessing. A planted copy takes precedence.
        public static int CombineTotems(int personal, int planted) => (personal & ~planted) | (planted << 4);

        internal void SetTotems(int effects)
        {
            if (TotemEffects == effects) return;
            EnsureReferences();
            int changed = TotemEffects ^ effects;
            TotemEffects = effects;
            for (int i = 0; i < Totem.All.Length; i++)
            {
                int bit = 1 << i;
                if ((changed & (bit * 17)) == 0) continue;
                Totem animal = Totem.All[i];
                RemoveBuff(animal.Id, false);
                if ((effects & (bit * 17)) == 0) continue;
                bool planted = (effects & (bit << 4)) != 0;
                string form = planted ? "Planted" : "Spirit";
                activeBuffs.Add(new MMOActiveBuff(new MMOBuffApplication
                {
                    BuffId = animal.Id,
                    IsTotem = true,
                    DisplayName = animal.Title + " (" + form + ")",
                    Description = planted ? animal.Planted : animal.Spirit,
                    Icon = MMORealmConfiguration.IsServerProcess ? null :
                        Resources.Load<Sprite>("Totems/" + animal.Beast + form)
                }));
            }
            RecalculateRuntimeModifiers();
            BuffsChanged?.Invoke(this);
        }

        internal void ProjectTotems(Crafting.MMOActivitySnapshot state)
        {
            if (!MMONetcodeSessionService.IsClientOnly || state.sequence <= lastTotemSequence) return;
            lastTotemSequence = state.sequence;
            SetTotems(state.totemEffects);
            Vfx.AncestralPoleView.Project(transform, state.pole);
        }

        private bool HasSpirit(int bit) => (TotemEffects & bit) != 0;
        private bool HasPlanted(int bit) => (TotemEffects & (bit << 4)) != 0;
        private int TotemThorns => HasPlanted(4) ? 3 : HasSpirit(4) ? 5 : 0;
        private void ApplyTotemStats(ref int armor, ref float haste, ref float speed)
        {
            armor += HasPlanted(1) ? 80 : HasSpirit(1) ? 40 : 0;
            if (HasSpirit(8)) speed += .05f;
            if (HasPlanted(8)) haste += .05f;
            identity.SetTotemStats(HasPlanted(2) ? 5 : 0, HasPlanted(4) ? 5 : 0,
                HasPlanted(1) ? 5 : 0, HasPlanted(2) || HasSpirit(2) ? 5 : 0);
        }
    }
}
