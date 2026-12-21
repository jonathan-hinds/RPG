using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Quests;
using RPGClone.Trainers;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOClassTrainerPresenter : MonoBehaviour
    {
        private const float RowHeight = 46f;
        private const float RowSpacing = 6f;
        private const float IconSize = 38f;

        private MMOClassTrainerNpc trainer;
        private GameObject player;
        private MMOTrainerOfferEntry selectedOffer;
        private RectTransform root;
        private RectTransform listRoot;
        private Text titleText;
        private Text moneyText;
        private Text statusText;
        private Button trainButton;

        public static MMOClassTrainerPresenter Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            BuildIfNeeded();
            if (!trainer) gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void Open(MMOClassTrainerNpc trainer, GameObject player, Vector2 screenPosition)
        {
            ResolvePresenter()?.Show(trainer, player, screenPosition);
        }

        public void Show(MMOClassTrainerNpc newTrainer, GameObject newPlayer, Vector2 screenPosition)
        {
            trainer = newTrainer;
            player = newPlayer;
            selectedOffer = trainer != null && trainer.Offers.Count > 0 ? trainer.Offers[0] : null;
            BuildIfNeeded();
            gameObject.SetActive(true);
            Position();
            TrackNpcDistance();
            Refresh();
            transform.SetAsLastSibling();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void TrackNpcDistance()
        {
            if (trainer == null || player == null)
            {
                return;
            }

            MMONpcPanelDistanceCloser closer = gameObject.GetComponent<MMONpcPanelDistanceCloser>();
            if (closer == null)
            {
                closer = gameObject.AddComponent<MMONpcPanelDistanceCloser>();
            }

            closer.Track(trainer.transform, player.transform, trainer.InteractionDistance + 0.75f, Close);
        }

        private static MMOClassTrainerPresenter ResolvePresenter()
        {
            if (Instance != null)
            {
                return Instance;
            }

            MMOClassTrainerPresenter presenter = FindAnyObjectByType<MMOClassTrainerPresenter>(FindObjectsInactive.Include);
            if (presenter != null && MMOStandardWindow.HasAuthoredWindowLayout(presenter.gameObject))
            {
                return presenter;
            }

            Canvas canvas = presenter != null ? presenter.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
            if (presenter != null)
            {
                Destroy(presenter.gameObject);
            }

            if (canvas == null)
            {
                return null;
            }

            GameObject trainerObject = MMOWindowPrefabResolver.Instantiate(MMOWindowPrefabId.Training, canvas.transform, "Class Trainer Window");
            MMOClassTrainerPresenter createdPresenter = trainerObject.GetComponent<MMOClassTrainerPresenter>();
            return createdPresenter != null ? createdPresenter : trainerObject.AddComponent<MMOClassTrainerPresenter>();
        }

        private void BuildIfNeeded()
        {
            if (root != null)
            {
                return;
            }

            bool hasStandardWindow = TryGetComponent(out MMOStandardWindow _);
            if (!hasStandardWindow && transform.childCount > 0)
            {
                MMOUiFactory.DestroyChildren(transform);
            }

            root = (RectTransform)transform;
            MMOStandardWindow.ApplyDefaultPlacementIfGenerated(root);

            MMOStandardWindow window = MMOStandardWindow.Ensure(gameObject, "Class Trainer", Close);
            RectTransform content = window.ContentRoot;
            titleText = window.TitleText;

            moneyText = window.FindText("Money");
            bool createdMoneyText = moneyText == null;
            if (createdMoneyText)
            {
                moneyText = MMOUiFactory.CreateText("Money", content, 11, FontStyle.Bold, TextAnchor.MiddleRight);
            }

            moneyText.color = new Color(0.95f, 0.82f, 0.48f, 1f);
            if (createdMoneyText)
            {
                moneyText.rectTransform.anchorMin = new Vector2(0f, 1f);
                moneyText.rectTransform.anchorMax = new Vector2(1f, 1f);
                moneyText.rectTransform.pivot = new Vector2(1f, 1f);
                moneyText.rectTransform.anchoredPosition = new Vector2(0f, -4f);
                moneyText.rectTransform.sizeDelta = new Vector2(-28f, 22f);
            }

            listRoot = window.FindRect("Lessons");
            bool createdListRoot = listRoot == null;
            if (createdListRoot)
            {
                listRoot = MMOUiFactory.CreateRect("Lessons", content);
                listRoot.anchorMin = new Vector2(0f, 0f);
                listRoot.anchorMax = new Vector2(1f, 1f);
                listRoot.offsetMin = new Vector2(0f, 52f);
                listRoot.offsetMax = new Vector2(0f, -34f);
            }

            statusText = window.FindText("Status");
            bool createdStatusText = statusText == null;
            if (createdStatusText)
            {
                statusText = MMOUiFactory.CreateText("Status", content, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
            }

            statusText.color = MMONpcWindowFrame.BodyColor;
            if (createdStatusText)
            {
                statusText.rectTransform.anchorMin = new Vector2(0f, 0f);
                statusText.rectTransform.anchorMax = new Vector2(1f, 0f);
                statusText.rectTransform.pivot = new Vector2(0f, 0f);
                statusText.rectTransform.anchoredPosition = Vector2.zero;
                statusText.rectTransform.sizeDelta = new Vector2(-180f, 34f);
            }

            trainButton = window.FindButton("Train Button");
            bool createdTrainButton = trainButton == null;
            if (createdTrainButton)
            {
                trainButton = MMOUiFactory.CreateTextButton("Train Button", content, "Train", MMOStandardWindow.QuestButtonSize, MMONpcWindowFrame.AccentButtonColor);
                RectTransform trainRect = trainButton.GetComponent<RectTransform>();
                trainRect.anchorMin = new Vector2(1f, 0f);
                trainRect.anchorMax = new Vector2(1f, 0f);
                trainRect.pivot = new Vector2(1f, 0f);
                trainRect.anchoredPosition = MMOStandardWindow.DefaultActionButtonPosition;
                trainRect.sizeDelta = MMOStandardWindow.QuestButtonSize;
            }

            trainButton.onClick.RemoveAllListeners();
            trainButton.onClick.AddListener(TrainSelectedOffer);
            if (MMOWindowStyle.Active)
            {
                MMOWindowStyle.MoneyLine(content, moneyText, "TRAINING");
                listRoot = MMOWindowStyle.List(listRoot, 34, 56);
                MMOHudStyle.Place(trainButton.transform, Vector2.right, 0, 0, 136, 36);
                MMOHudStyle.Place(statusText.transform, Vector2.zero, 0, 0, 258, 44);
                MMOWindowStyle.ActionButton(trainButton, true);
                statusText.color = MMOWindowStyle.Body;
                MMOWindowStyle.Fit(statusText, 11, 14);
            }
        }

        private int lastSkill, lastRecipes, lastCopper, lastPrimary;
        private void Update()
        {
            if (!trainer || !trainer.Profession || !player) return;
            var crafting = player.GetComponent<Crafting.MMOCrafting>();
            var progress = crafting?.Get(trainer.Profession);
            int primary = crafting?.PrimaryCount ?? 0;
            int skill = progress?.skill ?? 0;
            int recipes = progress?.recipes.Count ?? 0;
            int copper = player.GetComponent<MMOCurrencyWallet>().Copper;
            if (skill == lastSkill && recipes == lastRecipes && copper == lastCopper && primary == lastPrimary) return;
            lastPrimary = primary;
            lastSkill = skill;
            lastRecipes = recipes;
            lastCopper = copper;
            Refresh();
        }

        private void Refresh()
        {
            titleText.text = trainer != null ? $"{trainer.DisplayName} - {trainer.Title}" : "Class Trainer";
            MMOCurrencyWallet wallet = player != null ? player.GetComponent<MMOCurrencyWallet>() : null;
            moneyText.text = wallet != null ? $"Money: {MMOCurrencyWallet.FormatCopper(wallet.Copper)}" : "Money: 0c";
            if (trainer && trainer.Profession)
                moneyText.text = $"{trainer.Profession.displayName} {player.GetComponent<Crafting.MMOCrafting>()?.Get(trainer.Profession)?.skill ?? 0}/{trainer.Profession.cap}      " + moneyText.text;
            RefreshList();
            RefreshTrainState();
        }

        private void RefreshList()
        {
            MMOUiFactory.DestroyChildren(listRoot);
            int count = trainer != null ? trainer.Offers.Count : 0;
            if (MMOWindowStyle.Active) MMOWindowStyle.Height(listRoot, count * 64);
            for (int i = 0; i < count; i++)
            {
                CreateOfferRow(trainer.Offers[i], i);
            }
        }

        private void CreateOfferRow(MMOTrainerOfferEntry offer, int index)
        {
            Button row = MMOUiFactory.CreateTextButton($"Lesson {index + 1}", listRoot, string.Empty, new Vector2(0f, RowHeight), GetRowColor(offer));
            row.onClick.AddListener(() =>
            {
                selectedOffer = offer;
                RefreshTrainState();
                RefreshList();
            });

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0f, 1f);
            float height = offer.Profession ? 44 : RowHeight;
            rowRect.anchoredPosition = new Vector2(0f, -index * (height + (offer.Profession ? 3 : RowSpacing)));
            rowRect.sizeDelta = new Vector2(0f, height);
            if (MMOWindowStyle.Active)
            {
                rowRect.anchoredPosition = new(0, -index * 64);
                rowRect.sizeDelta = new(0, 58);
                MMOWindowStyle.Row(row, offer == selectedOffer);
            }

            MMOAbilityDefinition ability = offer.Ability;
            CreateAbilityIcon(rowRect, offer);

            Text name = MMOUiFactory.CreateText("Name", rowRect, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
            name.text = ability ? ability.DisplayName : offer.Recipe?.output.DisplayName ?? $"Apprentice {offer.Profession.displayName}";
            bool known = IsKnown(offer);
            if (offer.Profession && known) name.text += "  (Learned)";
            name.color = GetRowTextColor(offer);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.anchoredPosition = new Vector2(54f, offer.Profession ? -3f : -6f);
            name.rectTransform.sizeDelta = new Vector2(-66f, 20f);

            Text requirement = MMOUiFactory.CreateText("Requirement", rowRect, 11, FontStyle.Bold, TextAnchor.MiddleLeft);
            string gate = !offer.Profession ? $"Requires Level {offer.RequiredLevel}" :
                offer.Recipe != null ? $"Requires {offer.Profession.displayName} {offer.Recipe.required}" :
                offer.Profession.secondary ? "Secondary • No slot required" :
                $"Primary • {player.GetComponent<Crafting.MMOCrafting>()?.PrimaryCount ?? 0}/{Crafting.MMOCrafting.PrimaryLimit} slots used";
            requirement.text = gate + (known ? "" : $"    Cost: {MMOCurrencyWallet.FormatCopper(offer.PriceCopper)}");
            requirement.color = new Color(0.95f, 0.82f, 0.48f, 1f);
            requirement.rectTransform.anchorMin = new Vector2(0f, 0f);
            requirement.rectTransform.anchorMax = new Vector2(1f, 0f);
            requirement.rectTransform.pivot = new Vector2(0f, 0f);
            requirement.rectTransform.anchoredPosition = new Vector2(54f, offer.Profession ? 3f : 6f);
            requirement.rectTransform.sizeDelta = new Vector2(-66f, 18f);
            if (MMOWindowStyle.Active)
            {
                MMOHudStyle.Place(name.transform, Vector2.up, 59, -6, 326, 22);
                MMOWindowStyle.Fit(name, 11, 15);
                MMOHudStyle.Place(requirement.transform, Vector2.zero, 59, 7, 326, 19);
                MMOWindowStyle.Fit(requirement, 10, 13);
                requirement.color = MMOHudStyle.Gold;
                if (known && !offer.Profession) name.text += "  (Learned)";
            }

            if (offer.Recipe != null) MMOItemTooltipTrigger.Bind(row.gameObject, offer.Recipe.output);
            else if (offer.Profession) row.gameObject.AddComponent<MMOProfessionTooltipTrigger>()
                .Configure(offer.Profession, player.GetComponent<Crafting.MMOCrafting>());
            if (ability != null)
            {
                MMOAbilityTooltipTrigger tooltip = row.gameObject.AddComponent<MMOAbilityTooltipTrigger>();
                tooltip.Configure(ability);
            }
        }

        private void RefreshTrainState()
        {
            if (trainButton == null)
            {
                return;
            }

            string trainState = string.Empty;
            bool canTrain = selectedOffer != null && trainer != null && trainer.CanTrain(selectedOffer, player, out trainState);
            trainButton.interactable = canTrain;
            statusText.text = canTrain ? string.Empty : trainState;
        }

        private void TrainSelectedOffer()
        {
            string result;
            if (trainer != null && selectedOffer != null)
            {
                trainer.TryTrain(selectedOffer, player, out result);
            }
            else
            {
                result = "Trainer unavailable.";
            }

            statusText.text = result;
            Refresh();
        }

        private void CreateAbilityIcon(RectTransform rowRect, MMOTrainerOfferEntry offer)
        {
            RectTransform icon = MMOUiFactory.CreateRect("Icon", rowRect);
            icon.anchorMin = new Vector2(0f, 0.5f);
            icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(5f, 0f);
            icon.sizeDelta = new Vector2(IconSize, IconSize);
            if (MMOWindowStyle.Active) MMOHudStyle.Place(icon, new(0, .5f), 8, 0, 42, 42);

            if (offer.Profession)
            {
                MMOSlotView.Attach(icon.gameObject).Present(new MMOSlotPresentation(
                    icon: offer.Recipe?.output.Icon ?? offer.Profession.icon, selected: offer == selectedOffer, usable: CanTrain(offer)));
                return;
            }
            MMOAbilityDefinition ability = offer != null ? offer.Ability : null;
            MMOSlotView.Attach(icon.gameObject).Present(
                MMOAbilitySlotAdapter.Present(
                    ability,
                    usable: offer != null && CanTrain(offer),
                    selected: offer == selectedOffer));
        }

        private bool CanTrain(MMOTrainerOfferEntry offer)
        {
            return trainer != null && trainer.CanTrain(offer, player, out _);
        }

        private Color GetRowColor(MMOTrainerOfferEntry offer)
        {
            if (offer == selectedOffer)
            {
                return new Color(0.16f, 0.11f, 0.055f, 1f);
            }

            return MMONpcWindowFrame.PanelColor;
        }

        private bool IsKnown(MMOTrainerOfferEntry offer)
        {
            if (!player) return false;
            if (!offer.Profession) return player.GetComponent<MMOAbilitySystem>()?.KnowsAbility(offer.Ability) == true;
            var progress = player.GetComponent<Crafting.MMOCrafting>()?.Get(offer.Profession);
            return progress != null && (offer.Recipe == null || progress.recipes.Contains(offer.Id));
        }

        private Color GetRowTextColor(MMOTrainerOfferEntry offer)
        {
            if (CanTrain(offer))
            {
                if (MMOWindowStyle.Active) return MMOWindowStyle.Accent;
                return new Color(0.18f, 1f, 0.18f, 1f);
            }

            if (IsKnown(offer))
            {
                if (MMOWindowStyle.Active) return MMOWindowStyle.Muted;
                return new Color(0.62f, 0.62f, 0.62f, 1f);
            }

            return new Color(1f, 0.35f, 0.24f, 1f);
        }

        private void Position()
        {
            MMOStandardWindow.ApplyDefaultPlacementIfGenerated(root);
        }
    }
}
