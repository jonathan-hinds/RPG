using System;
using UnityEngine;

namespace RPGClone.Quests
{
    public sealed class MMOCurrencyWallet : MonoBehaviour
    {
        [SerializeField, Min(0)] private int copper;

        public event Action<MMOCurrencyWallet> Changed;
        public event Action<int> CopperReceived;
        public int Copper => Mathf.Max(0, copper);

        public void AddCopper(int amount)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this)) return;
            if (amount <= 0)
            {
                return;
            }

            copper += amount;
            CopperReceived?.Invoke(amount);
            Changed?.Invoke(this);
        }

        public void SetCopper(int amount)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this)) return;
            int clampedAmount = Mathf.Max(0, amount);
            if (copper == clampedAmount)
            {
                return;
            }

            copper = clampedAmount;
            Changed?.Invoke(this);
        }

        public bool TrySpendCopper(int amount)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this)) return false;
            if (amount <= 0)
            {
                return true;
            }

            if (copper < amount)
            {
                return false;
            }

            copper -= amount;
            Changed?.Invoke(this);
            return true;
        }

        public static string FormatCopper(long copperAmount)
        {
            long safeCopper = Math.Max(0, copperAmount);
            long gold = safeCopper / 10000;
            long silver = safeCopper % 10000 / 100;
            long copperOnly = safeCopper % 100;
            if (gold > 0)
            {
                return $"{gold}g {silver}s {copperOnly}c";
            }

            return silver > 0 ? $"{silver}s {copperOnly}c" : $"{copperOnly}c";
        }
    }
}
