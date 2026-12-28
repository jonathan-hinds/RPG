using System;
using RPGClone.Characters;
using RPGClone.CharacterSelection;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEngine;
using UnityEngine.UI;
using Shape = RPGClone.UI.MMOHudGraphic.Shape;

namespace RPGClone.UI
{
    internal sealed class MMOStatisticsPage
    {
        private readonly RectTransform root;
        private readonly Text heading, played, quests, experience, accumulated, balance;
        private readonly Text kills, blows, damage, highest, deaths, duels, wins;
        private double receivedAt, nextRefresh;
        private MMOCharacterStatistics? totals;
        internal bool Visible => root.gameObject.activeSelf;

        internal MMOStatisticsPage(Transform window)
        {
            root = MMOUiFactory.CreateRect("Statistics", window);
            root.gameObject.SetActive(false);
            MMOWindowStyle.Insets(root, 28, 68, 28, 20);
            heading = MMOUiFactory.CreateText("Character", root, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            MMOHudStyle.Place(heading.transform, new(.5f, 1), 0, 0, 390, 30);
            MMOHudStyle.Lettering(heading, 18, MMOHudStyle.Gold);
            MMOWindowStyle.Fit(heading, 12, 18);

            float top = 40;
            var adventure = Section("ADVENTURE", Shape.Scroll, 3);
            played = Row(adventure, 0, "Time played");
            quests = Row(adventure, 1, "Quests completed");
            experience = Row(adventure, 2, "Experience earned");

            var wealth = Section("WEALTH", Shape.Coins, 2);
            accumulated = Row(wealth, 0, "Money accumulated", "All money received, including trades and mail.");
            balance = Row(wealth, 1, "Current money");
            accumulated.color = balance.color = MMOHudStyle.Gold;

            var combat = Section("COMBAT", Shape.Blade, 5);
            kills = Row(combat, 0, "Total kills", "Includes nearby party kills credited to you.");
            blows = Row(combat, 1, "Killing blows", "Enemies you struck down yourself.");
            damage = Row(combat, 2, "Total damage dealt");
            highest = Row(combat, 3, "Highest single hit", "Most damage dealt in one hit after mitigation.");
            deaths = Row(combat, 4, "Deaths");

            var pvp = Section("DUELS", Shape.Shield, 2);
            duels = Row(pvp, 0, "Duels fought", "Counts duels that reached the end of the countdown.");
            wins = Row(pvp, 1, "Duels won");

            RectTransform Section(string title, Shape icon, int rows)
            {
                var panel = MMOUiFactory.CreateRect(title, root);
                float height = 40 + 26 * rows;
                MMOHudStyle.Place(panel, Vector2.up, 0, -top, 406, height);
                MMOWindowStyle.Panel(panel, Shape.Card, false);
                var badge = MMOHudStyle.Draw(panel, icon);
                MMOHudStyle.Place(badge.transform, Vector2.up, 14, -8, 18, 18);
                badge.color = MMOHudStyle.Gold;
                MMOWindowStyle.Caption(panel, title, 40, 6, 250);
                top += height + 10;
                return panel;
            }
        }

        private static Text Row(Transform section, int index, string label, string hint = null)
        {
            var line = MMOUiFactory.CreateImage(label, section,
                index % 2 == 0 ? new Color(0, 0, 0, .14f) : Color.clear, hint != null);
            MMOHudStyle.Place(line.transform, Vector2.up, 6, -32 - 26 * index, 394, 26);
            if (hint != null) line.gameObject.AddComponent<MMOHudHint>().Title = hint;
            var name = MMOUiFactory.CreateText("Label", line.transform, 15, FontStyle.Normal, TextAnchor.MiddleLeft);
            name.text = label;
            name.color = MMOWindowStyle.Muted;
            MMOHudStyle.Place(name.transform, Vector2.up, 10, 0, 178, 26);
            var value = MMOUiFactory.CreateText("Value", line.transform, 15, FontStyle.Bold, TextAnchor.MiddleRight);
            value.color = MMOWindowStyle.Body;
            MMOHudStyle.Place(value.transform, Vector2.one, -10, 0, 194, 26);
            MMOWindowStyle.Fit(value, 11, 15);
            return value;
        }

        internal void SetVisible(bool open, MMOCharacterIdentity character)
        {
            root.gameObject.SetActive(open);
            totals = null;
            MMORealmMessages.StatisticsReceived -= Receive;
            if (open)
            {
                MMORealmMessages.StatisticsReceived += Receive;
                receivedAt = Time.unscaledTimeAsDouble;
                nextRefresh = 0;
                Tick(character);
            }
            MMORealmMessages.WatchStatistics(open);
        }

        private void Receive(MMOCharacterStatistics snapshot)
        {
            totals = snapshot;
            receivedAt = Time.unscaledTimeAsDouble;
            nextRefresh = 0;
        }

        internal void Tick(MMOCharacterIdentity character)
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < nextRefresh) return;
            nextRefresh = now + 1;
            heading.text = character ? $"{character.DisplayName}   •   Level {character.Level}" : "Character";
            quests.text = character && character.TryGetComponent(out MMOQuestLog log)
                ? log.CompletedQuests.Count.ToString("N0") : "—";
            experience.text = character && character.TryGetComponent(out MMOExperienceComponent xp)
                ? xp.TotalExperienceEarned.ToString("N0") : "—";
            balance.text = character && character.TryGetComponent(out MMOCurrencyWallet wallet)
                ? MMOCurrencyWallet.FormatCopper(wallet.Copper) : "—";
            if (totals is not MMOCharacterStatistics stats)
            {
                played.text = now - receivedAt < 5 ? "Loading…" : "Unavailable";
                accumulated.text = kills.text = blows.text = damage.text = highest.text =
                    deaths.text = duels.text = wins.text = "—";
                return;
            }

            var time = TimeSpan.FromSeconds(stats.playedSeconds + (now - receivedAt));
            played.text = (time.Days > 0 ? $"{time.Days}d " : "") + $"{time.Hours}h {time.Minutes}m {time.Seconds}s";
            accumulated.text = MMOCurrencyWallet.FormatCopper(stats.accumulatedCopper);
            kills.text = stats.kills.ToString("N0");
            blows.text = stats.killingBlows.ToString("N0");
            damage.text = stats.damageDealt.ToString("N0");
            highest.text = stats.highestHit.ToString("N0");
            deaths.text = stats.deaths.ToString("N0");
            duels.text = stats.duels.ToString("N0");
            wins.text = stats.duelsWon.ToString("N0");
        }
    }
}
