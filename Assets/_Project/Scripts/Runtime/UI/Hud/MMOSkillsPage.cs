using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.UI;
using static RPGClone.UI.MMOHudStyle;
using Shape = RPGClone.UI.MMOHudGraphic.Shape;

namespace RPGClone.UI
{
    internal sealed class MMOSkillsPage
    {
        private readonly RectTransform root, list;
        private readonly Text heading;
        private readonly HashSet<string> collapsed = new();
        private readonly List<(MMOWeaponType weapon, MMOProfession job, int rank, int cap)> rows = new();
        private RectTransform confirmation;
        private MMOProfession pending;
        private int primaryCount;
        private float nextCheck;

        internal MMOSkillsPage(Transform window)
        {
            root = MMOUiFactory.CreateRect("Skills", window);
            MMOWindowStyle.Insets(root, 28, 68, 28, 20);
            heading = Label(root, "", 0, 0, 406, 30, 18, Gold, TextAnchor.MiddleCenter);
            list = MMOWindowStyle.List(MMOUiFactory.CreateRect("Skill list", root), 40, 0);
        }

        internal void SetVisible(bool open, MMOCharacterIdentity character)
        {
            root.gameObject.SetActive(open);
            Dismiss();
            if (!open) return;
            nextCheck = 0;
            Tick(character, true);
        }

        // Read the owner's replicated skills without creating weapon entries or resetting
        // scroll and confirmation state every time a new character snapshot arrives.
        internal void Tick(MMOCharacterIdentity character, bool reset = false)
        {
            if (!reset && Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .2f;
            var weapons = character ? character.GetComponent<MMOWeaponSkillController>() : null;
            var craft = character ? character.GetComponent<MMOCrafting>() : null;
            bool changed = reset;
            int count = 0;
            void Record(MMOWeaponType weapon, MMOProfession job, int rank, int cap)
            {
                var row = (weapon, job, rank, cap);
                if (count == rows.Count) { rows.Add(row); changed = true; }
                else if (rows[count] != row) { rows[count] = row; changed = true; }
                count++;
            }
            if (weapons)
                foreach (var entry in weapons.WeaponSkills)
                    if (entry != null && entry.WeaponType != MMOWeaponType.None)
                        Record(entry.WeaponType, null, entry.SkillValue, weapons.SkillCap);
            if (craft)
                foreach (var progress in craft.Progress)
                {
                    var job = MMOProfession.FindProfession(progress.id);
                    if (job) Record(MMOWeaponType.None, job, progress.skill, job.cap);
                }
            if (pending && (!craft || craft.Get(pending) == null)) Dismiss();
            string title = character ? $"{character.DisplayName}   \u2022   Level {character.Level}" : "Character";
            heading.text = title;
            primaryCount = craft ? craft.PrimaryCount : 0;
            if (!changed && count == rows.Count) return;
            rows.RemoveRange(count, rows.Count - count);
            DrawRows(reset);
        }

        private void DrawRows(bool reset)
        {
            MMOUiFactory.DestroyChildren(list);
            float y = 0;
            Section("Weapons", Shape.Blade, null);
            Section("Professions", Shape.Hammer, false);
            Section("Secondary Skills", Shape.Book, true);
            MMOWindowStyle.Height(list, y, reset);

            void Section(string name, Shape shape, bool? secondary)
            {
                bool folded = collapsed.Contains(name);
                var header = MMOUiFactory.CreateTextButton(name, list, "", new(396, 34), Color.clear);
                Place(header.transform, Vector2.up, 0, -y, 396, 34);
                MMOWindowStyle.Row(header);
                var icon = Draw(header.transform, shape);
                icon.color = Gold;
                Place(icon.transform, Vector2.up, 12, -7, 20, 20);
                Label(header.transform, name.ToUpperInvariant(), 42, 0, 222, 34, 13, MMOWindowStyle.Accent);
                if (secondary == false)
                    Label(header.transform, $"{primaryCount} / {MMOCrafting.PrimaryLimit}", 268, 0, 84, 34, 13,
                        MMOWindowStyle.Muted, TextAnchor.MiddleRight);
                var fold = Draw(header.transform, folded ? Shape.Plus : Shape.Minus);
                fold.color = Gold;
                Place(fold.transform, Vector2.one, -12, -9, 16, 16);
                header.onClick.AddListener(() =>
                {
                    if (!collapsed.Add(name)) collapsed.Remove(name);
                    DrawRows(false);
                });
                y += 40;
                if (folded) return;
                int visible = 0;
                foreach (var row in rows)
                {
                    if (row.job?.secondary != secondary) continue;
                    string label = row.job ? row.job.displayName : WeaponName(row.weapon);
                    Skill(label, row.rank, row.cap, row.job, y);
                    visible++;
                    y += 33;
                }
                if (visible == 0)
                {
                    Label(list, "None learned", 16, y, 364, 26, 14, MMOWindowStyle.Muted);
                    y += 33;
                }
                y += 9;
            }
        }

        private static string WeaponName(MMOWeaponType type) =>
            MMOUiFactory.FormatEnumLabel(type)
                .Replace("One Hand ", "One-Handed ").Replace("Two Hand ", "Two-Handed ");

        private void Skill(string name, int rank, int cap, MMOProfession job, float y)
        {
            float width = job ? 347 : 381;
            var track = MMOUiFactory.CreateImage(name, list, MMOWindowStyle.Field, false);
            Place(track.transform, Vector2.up, 7, -y, width, 27);
            var fill = MMOUiFactory.CreateImage("Progress", track.transform, new Color32(37, 81, 137, 255), false);
            Place(fill.transform, Vector2.up, 1, -1, (width - 2) * Mathf.Clamp01((float)rank / Mathf.Max(1, cap)), 25);
            var shine = MMOUiFactory.CreateImage("Highlight", fill.transform, new Color(1, 1, 1, .08f), false);
            MMOWindowStyle.Insets(shine.rectTransform, 0, 0, 0, 14);
            Draw(track.transform, Shape.Outline).color = new Color32(101, 125, 147, 255);
            if (job && job.icon)
            {
                var badge = MMOUiFactory.CreateImage("Icon", track.transform, Color.white, false);
                badge.sprite = job.icon;
                Place(badge.transform, Vector2.up, 3, -3, 21, 21);
            }
            Label(track.transform, name, job ? 32 : 11, 0, width - 129, 27, 15, Gold);
            Label(track.transform, $"{rank} / {cap}", width - 104, 0, 93, 27, 15, Color.white, TextAnchor.MiddleRight);
            if (!job) return;
            var forget = MMOUiFactory.CreateTextButton("Unlearn " + name, list, "", new(28, 28), Color.clear);
            Place(forget.transform, Vector2.up, 361, -y, 28, 28);
            ButtonIcon(forget, Shape.Unlearn, "Unlearn " + name, 18);
            var colors = forget.colors;
            colors.normalColor = colors.selectedColor = new Color32(255, 112, 90, 255);
            colors.highlightedColor = new Color32(255, 190, 142, 255);
            forget.colors = colors;
            forget.onClick.AddListener(() => Confirm(job));
        }

        private void Confirm(MMOProfession job)
        {
            Dismiss();
            pending = job;
            var shade = MMOUiFactory.CreateImage("Confirm unlearn", root, new Color(0, 0, 0, .68f), true);
            confirmation = shade.rectTransform;
            MMOUiFactory.Stretch(confirmation);
            var card = MMOUiFactory.CreateRect("Warning", confirmation);
            Place(card, new(.5f, .5f), 0, 0, 374, 186);
            MMOWindowStyle.Panel(card, Shape.Card);
            Label(card, $"Unlearn {job.displayName}?", 16, 16, 342, 28, 18, Gold, TextAnchor.MiddleCenter);
            var warning = Label(card, "All progress and learned recipes will be lost. Relearning starts at 0.",
                24, 49, 326, 64, 15, MMOWindowStyle.Body, TextAnchor.MiddleCenter);
            warning.horizontalOverflow = HorizontalWrapMode.Wrap;
            var cancel = Action("Cancel", 35);
            cancel.onClick.AddListener(Dismiss);
            var accept = Action("Unlearn", 195);
            MMOUiFactory.FindButtonLabel(accept).color = new Color32(255, 140, 112, 255);
            accept.onClick.AddListener(() =>
            {
                if (pending == job) MMORealmCommands.Send("profession.unlearn", job.id);
                Dismiss();
            });

            Button Action(string title, float x)
            {
                var button = MMOUiFactory.CreateTextButton(title, card, title, new(144, 36), Color.clear);
                Place(button.transform, Vector2.up, x, -126, 144, 36);
                MMOWindowStyle.ButtonSkin(button);
                return button;
            }
        }

        private void Dismiss()
        {
            pending = null;
            if (!confirmation) return;
            confirmation.gameObject.SetActive(false);
            Object.Destroy(confirmation.gameObject);
            confirmation = null;
        }

        private static Text Label(Transform parent, string value, float x, float y, float width, float height,
            int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = MMOUiFactory.CreateText("Label", parent, size, FontStyle.Bold, alignment);
            label.text = value;
            label.color = color;
            Place(label.transform, Vector2.up, x, -y, width, height);
            MMOWindowStyle.Fit(label, 11, size);
            label.raycastTarget = false;
            return label;
        }
    }
}
