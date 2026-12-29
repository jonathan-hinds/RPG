using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    public sealed class MMOCraftingPresenter : MonoBehaviour
    {
        private static MMOCraftingPresenter window;
        private MMOProfession job;
        private MMOCrafting owner;
        private MMOInventoryContainer bags;
        private MMORecipe selection;
        private RectTransform content;
        private RectTransform recipeList;
        private int quantity = 1;
        private bool dirty;
        private int skill, known, queued;
        private string error;

        public static void Open(Transform parent, MMOCrafting player, MMOProfession profession, bool disenchant = false)
        {
            if (!player || !profession || player.Get(profession) == null) return;
            MMOEnchantTarget.Cancel();
            if (disenchant)
            {
                if (window) window.Close();
                if (player.Get(profession).recipes.Contains("disenchant"))
                    MMOEnchantTarget.Begin(parent, player, profession.Find("disenchant"));
                return;
            }
            if (profession.gathering && profession.trackingAbility)
            {
                player.GetComponent<Abilities.MMOAbilitySystem>()?.TryUseAbility(profession.trackingAbility, null, out _);
                return;
            }
            if (!window)
            {
                var panel = MMOWindowPrefabResolver.Instantiate(MMOWindowPrefabId.Generic, parent, "Crafting Window");
                window = panel.AddComponent<MMOCraftingPresenter>();
                MMOStandardWindow.ApplyDefaultPlacement((RectTransform)panel.transform);
                window.content = MMOStandardWindow.Ensure(panel, profession.displayName, window.Close).ContentRoot;
            }
            window.Close();
            window.owner = player;
            window.job = profession;
            window.recipeList = null;
            window.bags = player.GetComponent<MMOInventoryContainer>();
            window.selection =
                profession.recipes.Find(r => r.Targeted && !r.Disenchant && player.Get(profession).recipes.Contains(r.Id))
                ?? profession.recipes.Find(r => !r.Disenchant && player.Get(profession).recipes.Contains(r.Id));
            window.quantity = 1;
            window.error = null;
            window.GetComponent<MMOStandardWindow>().SetTitle(profession.displayName);
            window.gameObject.SetActive(true);
            window.transform.SetAsLastSibling();
            window.bags.Changed += window.MarkDirty;
            MMORealmMessages.CommandFailed += window.OnError;
            window.dirty = true;
        }

        private void MarkDirty() => dirty = true;
        private void OnError(string message) { error = message; dirty = true; }
        private void Close() => gameObject.SetActive(false);
        private void OnDisable()
        {
            if (bags) bags.Changed -= MarkDirty;
            MMORealmMessages.CommandFailed -= OnError;
        }

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            var progress = owner ? owner.Get(job) : null;
            if (progress == null || (!job.gathering && selection == null)) { Close(); return; }
            int left = owner.Activity?.crafts ?? 0;
            if (!dirty && skill == progress.skill && known == progress.recipes.Count && queued == left) return;
            skill = progress.skill;
            known = progress.recipes.Count;
            queued = left;
            dirty = false;
            Draw(progress);
        }

        private void Draw(MMOProfessionProgress progress)
        {
            float offset = recipeList ? recipeList.anchoredPosition.y : 0;
            MMOUiFactory.DestroyChildren(content);
            var track = MMOUiFactory.CreateImage("Skill", content, MMONpcWindowFrame.PanelColor);
            Place(track.rectTransform, 4, 1, 398, 23);
            var fill = MMOUiFactory.CreateImage("Progress", track.transform, new Color(.18f, .35f, .55f), false);
            Place(fill.rectTransform, 1, 1, 396 * Mathf.Clamp01((float)skill / job.cap), 21);
            if (MMOWindowStyle.Active)
            {
                track.color = MMOWindowStyle.Field;
                fill.color = new Color32(27, 109, 108, 255);
            }
            Label(track.transform, $"Apprentice {job.displayName}     {skill} / {job.cap}", 0, 0, 398, 23,
                Color.white, TextAnchor.MiddleCenter);

            if (job.gathering)
            {
                Label(content, job.instructions, 5, 45, 390, 160, MMOWindowStyle.Body);
                return;
            }
            int row = 0;
            RectTransform recipes = content;
            if (MMOWindowStyle.Active)
                recipes = MMOWindowStyle.List(MMOUiFactory.CreateRect("Recipes", content), 34, 288);
            else if (known > 10 || job == MMOProfession.Tailoring || job == MMOProfession.Leatherworking)
            {
                var viewport = MMOUiFactory.CreateRect("Recipes", content);
                recipes = MMOWindowStyle.List(viewport, 0, 0);
                Place(viewport, 0, 30, Mathf.Min(405, content.rect.width), 230);
            }
            string group = null;
            foreach (var recipe in job.recipes)
            {
                if (recipe.Disenchant || !progress.recipes.Contains(recipe.Id)) continue;
                if (recipes != content && !string.IsNullOrEmpty(recipe.category) && group != recipe.category)
                {
                    group = recipe.category;
                    int height = MMOWindowStyle.Active ? 30 : 23;
                    Label(recipes, group, 6, height * row++, 385, height - 2, MMOWindowStyle.Accent);
                }
                int count = recipe.Available(bags);
                float chance = recipe.Chance(Mathf.Max(1, skill), job.cap);
                Color color = chance == 1 ? new Color(1, .53f, .12f) : chance > .5f ? Color.yellow :
                    chance > 0 ? new Color(.26f, .94f, .32f) : Color.gray;
                var button = MMOUiFactory.CreateTextButton(recipe.Id, recipes, "", Vector2.zero,
                    selection == recipe ? new Color(.31f,.2f,.085f) : MMONpcWindowFrame.PanelColor);
                if (MMOWindowStyle.Active)
                {
                    MMOWindowStyle.Row(button, selection == recipe);
                    Place((RectTransform)button.transform, 0, 30 * row++, 395, 27);
                }
                else Place((RectTransform)button.transform, 4, (recipes == content ? 30 : 0) + 23 * row++, recipes == content ? 398 : 390, 22);
                button.onClick.AddListener(() => { MMOEnchantTarget.Cancel(); selection = recipe; quantity = 1; error = null; dirty = true; });
                var icon = MMOUiFactory.CreateImage("Icon", button.transform, Color.white, false);
                icon.sprite = recipe.Icon;
                Place(icon.rectTransform, 2, 1, 20, 20);
                if (MMOWindowStyle.Active) Place(icon.rectTransform, 5, 3, 21, 21);
                bool gear = recipe.output && recipe.output.IsEquipment;
                Color titleColor = gear ? MMOItemIconView.GetItemColor(recipe.output) : color;
                if (gear) MMOHudStyle.Draw(icon.transform, MMOHudGraphic.Shape.Outline).color = titleColor;
                Label(button.transform, recipe.Targeted && !recipe.Disenchant ? recipe.effectText : recipe.Title, 30, 0, 278, 22, titleColor);
                if (!recipe.Disenchant) Label(button.transform, $"[{count}]", 308, 0, 80, 22,
                    count == 0 ? Color.gray : gear ? color : Color.white, TextAnchor.MiddleRight);
                if (recipe.output) MMOItemTooltipTrigger.Bind(button.gameObject, recipe.output);
            }

            if (recipes != content)
            {
                recipeList = recipes;
                MMOWindowStyle.Height(recipes, row * (MMOWindowStyle.Active ? 30 : 23));
                recipes.anchoredPosition = new(0, offset);
            }
            if (selection.Targeted)
            {
                DrawEnchanting();
                return;
            }
            var item = selection.output;
            Icon(item, 6, 268, 42);
            Label(content, $"{item.DisplayName}   •   {selection.seconds:0.#} sec", 56, 266, 344, 22,
                item.IsEquipment ? MMOItemIconView.GetItemColor(item) : MMONpcWindowFrame.TitleColor);
            string summary = MMOEnchanting.IsImprint(item) ? "Rebuild an imprint from residue. No skill gain." :
                item.IsEquipment ? $"Level {item.RequiredLevel}   •   {item.ArmorWeight}   •   {selection.category}" :
                item.ItemType == MMOItemType.Material ? item.Description :
                !item.IsBrew ? $"{item.RestoreHealthAmount} health   •   Well Fed   {item.MealBonusText}" :
                item.BrewEffect == MMOBrewEffect.None ? item.BrewDescription : $"{item.BrewSummary} ({item.BrewDuration})";
            Label(content, summary, 56, 288, 348, 21, MMONpcWindowFrame.BodyColor);
            Label(content, "Reagents", 5, 315, 130, 18, MMONpcWindowFrame.TitleColor);
            Label(content, $"Skill gain  {selection.Chance(Mathf.Max(1, skill), job.cap) * 100:0}%", 140, 315, 258, 18,
                MMONpcWindowFrame.BodyColor, TextAnchor.MiddleRight);
            DrawIngredients();
            DrawBatch();
        }

        private void DrawIngredients()
        {
            int i = 0;
            foreach (var part in selection.ingredients)
            {
                int x = 6 + 201 * (i % 2), y = 338 + 32 * (i / 2);
                int have = bags.CountItem(part.item);
                Icon(part.item, x, y, 29);
                Label(content, $"{part.item.DisplayName}  {have}/{part.quantity}", x+35, y, 163, 29,
                    have >= part.quantity ? Color.white : new Color(1, .38f, .28f));
                i++;
            }

        }

        private void DrawBatch()
        {
            int available = selection.Available(bags);
            quantity = Mathf.Clamp(quantity, 1, Mathf.Max(1, available));
            bool canMake = selection.TryMake(bags, false, out string reason);
            string status = error ?? (owner.Activity?.profession == job.id ? owner.Activity.status : null);
            if (queued > 0) status = owner.Activity?.profession == job.id ? $"{queued} remaining.  " + status :
                $"{MMOProfession.FindProfession(owner.Activity?.profession)?.displayName} in progress.";
            else if (string.IsNullOrEmpty(status)) status = reason ?? "Stand still while crafting.";
            Label(content, status, 5, 436, 396, 38, MMONpcWindowFrame.BodyColor);
            if (queued > 0)
            {
                Action("Cancel", 250, 149, true, () => MMORealmCommands.Send("craft.cancel"));
                return;
            }
            Action("-", 4, 34, quantity > 1, () => { quantity--; dirty = true; });
            Label(content, quantity.ToString(), 38, 479, 49, 29, Color.white, TextAnchor.MiddleCenter);
            Action("+", 87, 34, quantity < available, () => { quantity++; dirty = true; });
            Action("Create All", 135, 126, canMake, () => StartBatch(available));
            Action("Create", 272, 127, canMake, () => StartBatch(quantity));
        }

        private void DrawEnchanting()
        {
            Label(content, selection.Title, 5, 266, 255, 25, MMONpcWindowFrame.TitleColor);
            Label(content, $"Skill gain  {selection.Chance(Mathf.Max(1, skill), job.cap) * 100:0}%", 263, 266, 135, 25,
                MMOWindowStyle.Body, TextAnchor.MiddleRight);
            Label(content, "Right-click matching gear in your bags or character window.", 5, 293, 395, 42, Color.white);
            DrawIngredients();
            bool ready = selection.Available(bags) > 0;
            Label(content, error ?? (queued > 0 ? "Working… Stand still and stay out of combat." :
                ready ? owner.Activity?.status : "Missing reagents."), 5, 405, 390, 66, MMOWindowStyle.Body);
            if (queued > 0) Action("Cancel", 250, 149, true, () => MMORealmCommands.Send("craft.cancel"));
            else Action("Apply enchant", 220, 179, ready, () =>
            {
                error = null;
                MMOEnchantTarget.Begin(transform.parent, owner, selection);
            });
        }

        private void StartBatch(int count)
        {
            error = null;
            if (!MMORealmCommands.Send("craft.start", job.id, count, choice: selection.Id))
                OnError("Waiting for the realm.");
        }

        private void Action(string caption, int x, int width, bool enabled, UnityEngine.Events.UnityAction click, int y = 479)
        {
            var button = MMOStandardWindow.CreateQuestActionButton(caption, content, caption);
            Place((RectTransform)button.transform, x, y, width, 29);
            button.interactable = enabled;
            button.onClick.AddListener(click);
        }

        private void Icon(MMOItemDefinition item, int x, int y, int size)
        {
            var rect = MMOUiFactory.CreateImage(item.DisplayName, content, Color.clear).rectTransform;
            Place(rect, x, y, size, size);
            MMOSlotView.Attach(rect.gameObject).Present(MMOItemSlotAdapter.Present(item));
            MMOItemTooltipTrigger.Bind(rect.gameObject, item);
        }

        private static void Label(Transform parent, string value, int x, int y, int width, int height,
            Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var label = MMOUiFactory.CreateText("Label", parent, 12, FontStyle.Bold, anchor);
            label.color = color;
            label.text = value;
            if (MMOWindowStyle.Active)
            {
                MMOWindowStyle.Fit(label, 10, 13);
                if (height == 22 && y == 0) height = 27;
            }
            Place(label.rectTransform, x, y, width, height);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
