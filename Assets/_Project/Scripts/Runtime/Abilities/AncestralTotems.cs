using System;
using UnityEngine;

namespace RPGClone.Abilities
{
    public sealed class Totem
    {
        public static readonly Totem[] All =
        {
            new("Wolf", "Earth", "wilds_skin", "Wilds Skin", 5, 16,
                "+40 armor.", "+80 armor and +5 shield block value."),
            new("Snapper", "Water", "oceans_current", "Oceans Current", 6, 20,
                "Restores 5 mana every 5 seconds.", "+5 Intellect. Restores 5 mana every 5 seconds."),
            new("Lion", "Fire", "volcanic_roar", "Volcanic Roar", 8, 25,
                "Melee attackers take 5 Nature damage.", "+5 Strength. Melee attackers take 3 Nature damage."),
            new("Falcon", "Wind", "winged_grace", "Winged Grace", 10, 30,
                "+5% movement speed.", "+5% attack and casting speed.")
        };

        public readonly string Beast, Element, Id, Title, Spirit, Planted;
        public readonly int Level, Mana;
        public string AssetName => "Shaman_" + Beast + "_Totem";
        public string Description => $"Summon the {Beast} of {Element}. Recasting moves it to the top. " +
            $"After 3 sec moving, only you gain the spirit blessing. {Spirit} " +
            $"After 3 sec still, you and your party gain the planted blessing. {Planted}";

        Totem(string beast, string element, string id, string title, int level, int mana, string spirit, string planted)
        {
            Beast = beast;
            Element = element;
            Id = "shaman_" + id + "_totem";
            Title = title + " Totem";
            Level = level;
            Mana = mana;
            Spirit = spirit;
            Planted = planted;
        }

        public static int Index(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (id == All[i].Id) return i;
            return -1;
        }
    }

    // Each decimal digit is a beast (1..4), bottom to top. The revision also
    // distinguishes a second cast of the current top from an unchanged snapshot.
    [Serializable]
    public struct TotemPole
    {
        public int order, revision, previous;
        public bool planted;
        public double castAt, changedAt;
        public Vector3 anchor;
        public float yaw;

        public int Mask
        {
            get
            {
                int mask = 0;
                for (int n = order; n > 0; n /= 10) mask |= 1 << (n % 10 - 1);
                return mask;
            }
        }

        public void Summon(int index, double now)
        {
            if ((uint)index >= 4) throw new ArgumentOutOfRangeException(nameof(index));
            previous = order;
            int result = index + 1, place = 10;
            for (int n = order; n > 0; n /= 10)
            {
                if (n % 10 == index + 1) continue;
                result += n % 10 * place;
                place *= 10;
            }
            order = result;
            revision++;
            castAt = now;
        }

        public static Vector3 Offset(float yaw) => Quaternion.Euler(0, yaw, 0) * new Vector3(1.18f, 0, -.94f);
    }

    public sealed class TotemMotion
    {
        const float StillRadius = .48f, TravelRadius = 1.35f;
        Vector3 origin, last;
        double started, sampled;
        bool tracking, travelling;

        public void Reset(Vector3 position, double now)
        {
            last = origin = position;
            started = sampled = now;
            tracking = travelling = false;
        }

        public bool Step(ref TotemPole pole, Vector3 position, float yaw, double now)
        {
            Vector3 delta = position - origin;
            delta.y = 0;
            if (!pole.planted)
            {
                // Once travelling, count from the last real step, not from the
                // last crossing of the dead zone. Small idle adjustments are harmless.
                if (delta.sqrMagnitude > StillRadius * StillRadius) travelling = true;
                if (travelling)
                {
                    var movement = position - last;
                    movement.y = 0;
                    if (movement.sqrMagnitude > .000001f) started = now;
                    last = position;
                    if (now - started >= .15) { travelling = false; origin = position; }
                }
                if (now - started < 3) return false;
                pole.anchor = position + TotemPole.Offset(yaw);
                pole.yaw = yaw;
            }
            else
            {
                // Sample actual displacement so turning or running into a wall cannot lift the pole.
                double elapsed = now - sampled;
                if (elapsed < .10) return false;
                Vector3 step = position - last;
                step.y = 0;
                if (step.magnitude < .35f * elapsed)
                {
                    Reset(position, now);
                    return false;
                }
                // Ignore small initial steps, including a shuffle immediately before a run.
                if (!tracking && delta.sqrMagnitude >= StillRadius * StillRadius)
                {
                    tracking = true;
                    started = now;
                }
                last = position;
                sampled = now;
                if (!tracking || now - started < 3 || delta.sqrMagnitude < TravelRadius * TravelRadius) return false;
            }
            pole.planted = !pole.planted;
            pole.changedAt = now;
            Reset(position, now);
            return true;
        }
    }
}
