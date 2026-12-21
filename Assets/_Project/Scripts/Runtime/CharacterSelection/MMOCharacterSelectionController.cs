using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.Social;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RPGClone.CharacterSelection
{
    public sealed class MMOCharacterSelectionController : MonoBehaviour
    {
        [SerializeField] private MMOCharacterArchetypeCatalog archetypeCatalog;
        [SerializeField] private MMOItemCatalog itemCatalog;
        [SerializeField] private MMOCharacterAppearanceCatalog appearanceCatalog;
        [SerializeField] private GameObject playerVisualPrefab;
        [SerializeField] private Transform previewRoot;
        [SerializeField] private Camera previewCamera;
        [SerializeField, Min(0.01f)] private float previewScaleMultiplier = MMOCharacterPreviewActor.DefaultScaleMultiplier;

        private readonly List<Button> characterButtons = new();
        private MMOCharacterRosterRepository repository;
        private MMOCharacterRosterSaveData roster = new();
        private MMOCharacterSaveData selectedCharacter;
        private MMOPlayableRace selectedRace = MMOPlayableRace.Orc;
        private MMOPlayableClass selectedClass = MMOPlayableClass.Warrior;
        private string selectedHeadStyleId = "head_1";
        private string selectedFaceId = "face_1";
        private string selectedHairstyleId = "hair_1";
        private string selectedHairColorId = "hair_black";
        private GameObject previewModel;
        private RectTransform root;
        private RectTransform characterListPanel;
        private RectTransform createPanel;
        private RectTransform infoPanel;
        private Text titleText;
        private Text statusText;
        private Text infoText;
        private Button enterWorldButton;
        private Button createOrBackButton;
        private Button deleteButton;
        private RectTransform accountPanel;
        private Text createOrBackButtonLabel;
        private Text accountStatusText;
        private InputField accountNameInput;
        private InputField accountPasswordInput;
        private string pendingCharacterName = string.Empty;
        private float nextAccountHeartbeatTime;
        private bool creatingCharacter;

        private async void Start()
        {
            BuildSceneIfNeeded();
            if (MMOSocialIdentityService.IsAuthenticated)
            {
                repository = CreateRepository();
                await LoadRosterAsync();
            }
            else
            {
                roster = new MMOCharacterRosterSaveData();
                selectedCharacter = null;
                MMOCharacterSession.Clear();
                Refresh();
                SetStatus("Log in or register an account.");
            }
        }

        private void Update()
        {
            if (MMOSocialIdentityService.IsAuthenticated && Time.unscaledTime >= nextAccountHeartbeatTime)
            {
                nextAccountHeartbeatTime = Time.unscaledTime + 5f;
                MMOServiceResult heartbeat = MMOSocialIdentityService.Heartbeat();
                if (!heartbeat.Succeeded)
                {
                    HandleAccountSessionLost(heartbeat.Message);
                }
            }
        }

        private void OnApplicationQuit()
        {
            MMOSocialIdentityService.Logout();
        }

        public void Configure(
            MMOCharacterArchetypeCatalog catalog,
            MMOItemCatalog items,
            MMOCharacterAppearanceCatalog appearances,
            GameObject previewPrefab)
        {
            archetypeCatalog = catalog;
            itemCatalog = items;
            appearanceCatalog = appearances;
            playerVisualPrefab = previewPrefab;
            selectedHeadStyleId = appearanceCatalog != null
                ? appearanceCatalog.DefaultHeadStyleId
                : selectedHeadStyleId;
            selectedFaceId = appearanceCatalog != null
                ? appearanceCatalog.DefaultFaceId
                : selectedFaceId;
            selectedHairstyleId = appearanceCatalog != null
                ? appearanceCatalog.DefaultHairstyleId
                : selectedHairstyleId;
            selectedHairColorId = appearanceCatalog != null
                ? appearanceCatalog.DefaultHairColorId
                : selectedHairColorId;
        }

        private MMOCharacterRosterRepository CreateRepository()
        {
            return new MMOCloudCharacterRosterRepository();
        }

        private async Task LoadRosterAsync()
        {
            SetStatus("Loading characters...");
            try
            {
                roster = await repository.LoadAsync();
            }
            catch (Exception exception)
            {
                roster = new MMOCharacterRosterSaveData();
                selectedCharacter = null;
                MMOCharacterSession.Clear();
                Refresh();
                SetStatus($"Unable to load characters from Unity Cloud Save. {exception.Message}");
                return;
            }

            roster.characters ??= new List<MMOCharacterSaveData>();
            bool migrated = NormalizeRosterCharacters();
            if (roster.characters.Count == 0)
            {
                roster.characters.Add(CreateDefaultCharacter());
                migrated = true;
                NormalizeRosterCharacters();
            }

            foreach (MMOCharacterSaveData character in roster.characters)
            {
                string previousAccountId = character.accountId;
                string previousName = character.characterName;
                string previousNormalizedName = character.normalizedCharacterName;
                MMOCharacterNameUtility.EnsureCharacterData(character);
                migrated |= previousAccountId != character.accountId
                    || previousName != character.characterName
                    || previousNormalizedName != character.normalizedCharacterName;
            }

            if (migrated)
            {
                try
                {
                    await repository.SaveAsync(roster);
                }
                catch (Exception exception)
                {
                    selectedCharacter = null;
                    MMOCharacterSession.Clear();
                    Refresh();
                    SetStatus($"Unable to initialize the cloud character roster. {exception.Message}");
                    return;
                }
            }

            selectedCharacter = roster.characters[0];
            MMOCharacterSession.Select(selectedCharacter);
            creatingCharacter = false;
            Refresh();
            SetStatus(string.Empty);
        }

        private void BuildSceneIfNeeded()
        {
            if (previewCamera == null)
            {
                previewCamera = Camera.main;
            }

            if (previewRoot == null)
            {
                previewRoot = new GameObject("Character Preview Root").transform;
                previewRoot.position = Vector3.zero;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new("Character Select Canvas");
                canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            root = canvas.GetComponent<RectTransform>();
            BuildTitle();
            BuildCharacterList();
            BuildCreatePanel();
            BuildInfoPanel();
            BuildBottomButtons();
            BuildAccountPanel();
        }

        private void BuildTitle()
        {
            titleText = MMOUiFactory.CreateText("Title", root, 28, FontStyle.Bold, TextAnchor.UpperCenter);
            titleText.text = "Character Selection";
            titleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            titleText.rectTransform.sizeDelta = new Vector2(520f, 48f);

            statusText = MMOUiFactory.CreateText("Status", root, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            statusText.color = new Color(1f, 0.84f, 0.38f);
            statusText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            statusText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            statusText.rectTransform.pivot = new Vector2(0.5f, 0f);
            statusText.rectTransform.anchoredPosition = new Vector2(0f, 104f);
            statusText.rectTransform.sizeDelta = new Vector2(720f, 34f);
        }

        private void BuildCharacterList()
        {
            Image panel = MMOUiFactory.CreateImage("Character List", root, new Color(0.035f, 0.03f, 0.026f, 0.86f));
            characterListPanel = panel.rectTransform;
            characterListPanel.anchorMin = new Vector2(1f, 0.5f);
            characterListPanel.anchorMax = new Vector2(1f, 0.5f);
            characterListPanel.pivot = new Vector2(1f, 0.5f);
            characterListPanel.anchoredPosition = new Vector2(-46f, 20f);
            characterListPanel.sizeDelta = new Vector2(380f, 660f);
        }

        private void BuildCreatePanel()
        {
            Image panel = MMOUiFactory.CreateImage("Create Character Panel", root, new Color(0.035f, 0.03f, 0.026f, 0.86f));
            createPanel = panel.rectTransform;
            createPanel.anchorMin = new Vector2(0f, 0.5f);
            createPanel.anchorMax = new Vector2(0f, 0.5f);
            createPanel.pivot = new Vector2(0f, 0.5f);
            createPanel.anchoredPosition = new Vector2(46f, 20f);
            createPanel.sizeDelta = new Vector2(420f, 660f);
        }

        private void BuildInfoPanel()
        {
            Image panel = MMOUiFactory.CreateImage("Creation Info", root, new Color(0.035f, 0.03f, 0.026f, 0.86f));
            infoPanel = panel.rectTransform;
            infoPanel.anchorMin = new Vector2(1f, 0.5f);
            infoPanel.anchorMax = new Vector2(1f, 0.5f);
            infoPanel.pivot = new Vector2(1f, 0.5f);
            infoPanel.anchoredPosition = new Vector2(-46f, 20f);
            infoPanel.sizeDelta = new Vector2(380f, 660f);

        }

        private void BuildBottomButtons()
        {
            RectTransform bottom = MMOUiFactory.CreateRect("Bottom Buttons", root);
            bottom.anchorMin = new Vector2(0.5f, 0f);
            bottom.anchorMax = new Vector2(0.5f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = new Vector2(0f, 34f);
            bottom.sizeDelta = new Vector2(620f, 62f);

            enterWorldButton = CreateBottomButton(bottom, "Enter World", -184f, EnterWorld);
            createOrBackButton = CreateBottomButton(bottom, "Create", 0f, ToggleCreateCharacter);
            deleteButton = CreateBottomButton(bottom, "Delete", 184f, DeleteSelectedCharacter);
            createOrBackButtonLabel = createOrBackButton.GetComponentInChildren<Text>();
        }

        private void BuildAccountPanel()
        {
            Image panel = MMOUiFactory.CreateImage("Account Panel", root, new Color(0.035f, 0.03f, 0.026f, 0.88f));
            accountPanel = panel.rectTransform;
            RefreshAccountPanel();
        }

        private Button CreateBottomButton(Transform parent, string label, float x, UnityEngine.Events.UnityAction action)
        {
            Button button = MMOUiFactory.CreateTextButton(label, parent, label, new Vector2(172f, 48f), new Color(0.18f, 0.12f, 0.06f, 0.96f));
            MMOWindowStyle.ActionButton(button, label == "Enter World");
            button.onClick.AddListener(action);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            return button;
        }

        private void Refresh()
        {
            titleText.text = !MMOSocialIdentityService.IsAuthenticated
                ? "Account Login"
                : creatingCharacter ? "Create Character" : "Character Selection";
            RefreshBottomButtons();
            RefreshCharacterList();
            RefreshCreatePanel();
            RefreshInfo();
            RefreshPreview();
            RefreshAccountPanel();
        }

        private void RefreshAccountPanel()
        {
            if (accountPanel == null)
            {
                return;
            }

            MMOWindowStyle.ResetPanel(accountPanel);
            if (MMOSocialIdentityService.IsAuthenticated)
            {
                SetAccountPanelLayout(false);
                accountPanel.sizeDelta = new Vector2(420f, 104f);
                Text label = MMOUiFactory.CreateText("Account", accountPanel, 16, FontStyle.Bold, TextAnchor.UpperLeft);
                label.text = $"Account: {MMOSocialIdentityService.AccountName}";
                label.rectTransform.anchorMin = new Vector2(0f, 1f);
                label.rectTransform.anchorMax = new Vector2(1f, 1f);
                label.rectTransform.pivot = new Vector2(0f, 1f);
                label.rectTransform.anchoredPosition = new Vector2(18f, -14f);
                label.rectTransform.sizeDelta = new Vector2(-128f, 30f);

                Button logout = MMOUiFactory.CreateTextButton("Logout", accountPanel, "Logout", new Vector2(96f, 34f), new Color(0.12f, 0.08f, 0.055f, 0.96f));
                MMOWindowStyle.ButtonSkin(logout);
                logout.onClick.AddListener(LogoutAccount);
                RectTransform logoutRect = logout.GetComponent<RectTransform>();
                logoutRect.anchorMin = new Vector2(1f, 1f);
                logoutRect.anchorMax = new Vector2(1f, 1f);
                logoutRect.pivot = new Vector2(1f, 1f);
                logoutRect.anchoredPosition = new Vector2(-16f, -14f);

                accountStatusText = MMOUiFactory.CreateText("Account Status", accountPanel, 12, FontStyle.Normal, TextAnchor.UpperLeft);
                accountStatusText.text = "Characters on this account are available below.";
                accountStatusText.color = new Color(0.82f, 0.76f, 0.66f, 1f);
                accountStatusText.rectTransform.anchorMin = new Vector2(0f, 1f);
                accountStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
                accountStatusText.rectTransform.pivot = new Vector2(0f, 1f);
                accountStatusText.rectTransform.anchoredPosition = new Vector2(18f, -52f);
                accountStatusText.rectTransform.sizeDelta = new Vector2(-36f, 36f);
                return;
            }

            SetAccountPanelLayout(true);
            accountPanel.sizeDelta = new Vector2(460f, 238f);
            Text header = MMOUiFactory.CreateText("Header", accountPanel, 24, FontStyle.Bold, TextAnchor.UpperCenter);
            header.text = "Account Login";
            header.color = new Color(1f, 0.86f, 0.45f);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            header.rectTransform.sizeDelta = new Vector2(0f, 34f);

            accountNameInput = CreateAccountInput(accountPanel, "Account Name", new Vector2(38f, -66f), "Account name", false);
            accountNameInput.SetTextWithoutNotify(MMOSocialIdentityService.LastAccountName);
            accountPasswordInput = CreateAccountInput(accountPanel, "Password", new Vector2(38f, -110f), "Password", true);

            Button login = MMOUiFactory.CreateTextButton("Login", accountPanel, "Login", new Vector2(118f, 34f), new Color(0.18f, 0.12f, 0.06f, 0.96f));
            MMOWindowStyle.ActionButton(login, true);
            login.onClick.AddListener(LoginAccount);
            RectTransform loginRect = login.GetComponent<RectTransform>();
            loginRect.anchorMin = new Vector2(0f, 1f);
            loginRect.anchorMax = new Vector2(0f, 1f);
            loginRect.pivot = new Vector2(0f, 1f);
            loginRect.anchoredPosition = new Vector2(98f, -158f);

            Button register = MMOUiFactory.CreateTextButton("Register", accountPanel, "Register", new Vector2(118f, 34f), new Color(0.18f, 0.12f, 0.06f, 0.96f));
            MMOWindowStyle.ButtonSkin(register);
            register.onClick.AddListener(RegisterAccount);
            RectTransform registerRect = register.GetComponent<RectTransform>();
            registerRect.anchorMin = new Vector2(0f, 1f);
            registerRect.anchorMax = new Vector2(0f, 1f);
            registerRect.pivot = new Vector2(0f, 1f);
            registerRect.anchoredPosition = new Vector2(228f, -158f);

            accountStatusText = MMOUiFactory.CreateText("Account Status", accountPanel, 12, FontStyle.Bold, TextAnchor.UpperLeft);
            accountStatusText.color = new Color(1f, 0.84f, 0.38f, 1f);
            accountStatusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            accountStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            accountStatusText.rectTransform.pivot = new Vector2(0f, 1f);
            accountStatusText.alignment = TextAnchor.MiddleCenter;
            accountStatusText.rectTransform.anchoredPosition = new Vector2(18f, -200f);
            accountStatusText.rectTransform.sizeDelta = new Vector2(-36f, 24f);
            accountStatusText.text = "Use separate accounts in each editor instance.";
        }

        private void SetAccountPanelLayout(bool centered)
        {
            accountPanel.anchorMin = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
            accountPanel.anchorMax = accountPanel.anchorMin;
            accountPanel.pivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
            accountPanel.anchoredPosition = centered ? new Vector2(0f, -12f) : new Vector2(46f, -34f);
        }

        private InputField CreateAccountInput(Transform parent, string objectName, Vector2 position, string placeholderText, bool password)
        {
            Image image = MMOUiFactory.CreateImage(objectName, parent, new Color(0.018f, 0.016f, 0.014f, 0.98f));
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(384f, 36f);

            MMOWindowStyle.Input(image);
            InputField input = image.gameObject.AddComponent<InputField>();
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            Text text = MMOUiFactory.CreateText("Text", rect, 13, FontStyle.Normal, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(10f, 3f);
            text.rectTransform.offsetMax = new Vector2(-10f, -3f);

            Text placeholder = MMOUiFactory.CreateText("Placeholder", rect, 13, FontStyle.Italic, TextAnchor.MiddleLeft);
            placeholder.text = placeholderText;
            placeholder.color = new Color(0.55f, 0.49f, 0.41f, 1f);
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(10f, 3f);
            placeholder.rectTransform.offsetMax = new Vector2(-10f, -3f);

            input.textComponent = text;
            input.placeholder = placeholder;
            return input;
        }

        private void RefreshBottomButtons()
        {
            bool canUseCharacters = MMOSocialIdentityService.IsAuthenticated;
            if (enterWorldButton != null)
            {
                enterWorldButton.gameObject.SetActive(canUseCharacters && !creatingCharacter);
            }

            if (deleteButton != null)
            {
                deleteButton.gameObject.SetActive(canUseCharacters && !creatingCharacter);
            }

            if (createOrBackButton != null)
            {
                createOrBackButton.gameObject.SetActive(canUseCharacters);
            }

            if (createOrBackButtonLabel != null)
            {
                createOrBackButtonLabel.text = creatingCharacter ? "Back" : "Create";
            }
        }

        private void RefreshCharacterList()
        {
            bool canUseCharacters = MMOSocialIdentityService.IsAuthenticated;
            var oldList = characterListPanel.GetComponentInChildren<ScrollRect>(true);
            float offset = oldList && oldList.content ? oldList.content.anchoredPosition.y : 0;
            characterListPanel.gameObject.SetActive(canUseCharacters && !creatingCharacter);
            MMOWindowStyle.ResetPanel(characterListPanel);
            characterButtons.Clear();
            if (creatingCharacter || !canUseCharacters)
            {
                return;
            }

            Text header = MMOUiFactory.CreateText("Header", characterListPanel, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            header.text = "Characters";
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            header.rectTransform.sizeDelta = new Vector2(0f, 34f);

            RectTransform rows = characterListPanel;
            if (MMOWindowStyle.Active)
            {
                MMOHudStyle.Lettering(header, 20, MMOHudStyle.Gold);
                var viewport = MMOUiFactory.CreateRect("Roster", characterListPanel);
                rows = MMOWindowStyle.List(viewport, 70, 14);
                MMOWindowStyle.Insets(viewport, 19, 70, 9, 14);
                MMOWindowStyle.Height(rows, roster.characters.Count * 72);
                rows.anchoredPosition = new(0, offset);
            }
            for (int i = 0; i < roster.characters.Count; i++)
            {
                MMOCharacterSaveData character = roster.characters[i];
                Button button = MMOUiFactory.CreateTextButton(
                    $"Character {i + 1}",
                    rows,
                    $"{character.DisplayName}\nLevel {character.level} {character.race} {character.characterClass}",
                    new Vector2(330f, 64f),
                    character == selectedCharacter ? new Color(0.28f, 0.18f, 0.08f, 0.96f) : new Color(0.09f, 0.07f, 0.052f, 0.95f));
                MMOWindowStyle.Row(button, character == selectedCharacter);
                if (MMOWindowStyle.Active) MMOWindowStyle.Fit(MMOUiFactory.FindButtonLabel(button), 12, 16);
                int captured = i;
                button.onClick.AddListener(() =>
                {
                    creatingCharacter = false;
                    selectedCharacter = roster.characters[captured];
                    Refresh();
                });

                RectTransform rect = button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, (MMOWindowStyle.Active ? 0 : -70f) - i * 72f);
                characterButtons.Add(button);
            }
        }

        private void RefreshCreatePanel()
        {
            MMOWindowStyle.ResetPanel(createPanel);
            createPanel.gameObject.SetActive(MMOSocialIdentityService.IsAuthenticated && creatingCharacter);
            if (!creatingCharacter || !MMOSocialIdentityService.IsAuthenticated)
            {
                return;
            }

            Text nameHeader = CreatePanelHeader(createPanel, "Name", -24f);
            nameHeader.color = new Color(1f, 0.86f, 0.45f);
            CreateNameInput(createPanel, -72f);

            Text raceHeader = CreatePanelHeader(createPanel, "Race", -136f);
            raceHeader.color = new Color(1f, 0.86f, 0.45f);
            CreateChoiceButton(createPanel, "Orc", selectedRace == MMOPlayableRace.Orc, -190f, () => SelectRace(MMOPlayableRace.Orc));
            CreateChoiceButton(createPanel, "Troll", selectedRace == MMOPlayableRace.Troll, -250f, () => SelectRace(MMOPlayableRace.Troll));

            Text classHeader = CreatePanelHeader(createPanel, "Class", -338f);
            classHeader.color = new Color(1f, 0.86f, 0.45f);
            CreateChoiceButton(createPanel, "Warrior", selectedClass == MMOPlayableClass.Warrior, -392f, () => SelectClass(MMOPlayableClass.Warrior));
            CreateChoiceButton(createPanel, "Mage", selectedClass == MMOPlayableClass.Mage, -452f, () => SelectClass(MMOPlayableClass.Mage));
            CreateChoiceButton(createPanel, "Shaman", selectedClass == MMOPlayableClass.Shaman, -512f, () => SelectClass(MMOPlayableClass.Shaman));

            Button finish = MMOUiFactory.CreateTextButton("Finish", createPanel, "Create Character", new Vector2(330f, 48f), new Color(0.2f, 0.13f, 0.06f, 0.96f));
            MMOWindowStyle.ActionButton(finish, true);
            finish.onClick.AddListener(CreateCharacter);
            RectTransform rect = finish.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 28f);
        }

        private void CreateNameInput(Transform parent, float y)
        {
            Image image = MMOUiFactory.CreateImage("Character Name Input", parent, new Color(0.018f, 0.016f, 0.014f, 0.98f));
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(330f, 46f);

            MMOWindowStyle.Input(image);
            InputField input = image.gameObject.AddComponent<InputField>();
            Text text = MMOUiFactory.CreateText("Text", rect, 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(12f, 4f);
            text.rectTransform.offsetMax = new Vector2(-12f, -4f);

            Text placeholder = MMOUiFactory.CreateText("Placeholder", rect, 16, FontStyle.Italic, TextAnchor.MiddleLeft);
            placeholder.text = "Character name";
            placeholder.color = new Color(0.55f, 0.49f, 0.41f, 1f);
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(12f, 4f);
            placeholder.rectTransform.offsetMax = new Vector2(-12f, -4f);

            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = MMOCharacterNameUtility.MaximumLength;
            input.SetTextWithoutNotify(pendingCharacterName);
            input.onValueChanged.AddListener(value => pendingCharacterName = value);
        }

        private Text CreatePanelHeader(Transform parent, string text, float y)
        {
            Text header = MMOUiFactory.CreateText(text, parent, 20, FontStyle.Bold, TextAnchor.MiddleLeft);
            header.text = text;
            RectTransform rect = header.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(330f, 34f);
            return header;
        }

        private void CreateChoiceButton(Transform parent, string label, bool selected, float y, UnityEngine.Events.UnityAction action)
        {
            Button button = MMOUiFactory.CreateTextButton(label, parent, label, new Vector2(330f, 46f), selected ? new Color(0.28f, 0.18f, 0.08f, 0.96f) : new Color(0.08f, 0.065f, 0.05f, 0.94f));
            MMOWindowStyle.Row(button, selected);
            if (MMOWindowStyle.Active) MMOWindowStyle.Fit(MMOUiFactory.FindButtonLabel(button), 12, 16);
            button.onClick.AddListener(action);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
        }

        private void RefreshInfo()
        {
            infoPanel.gameObject.SetActive(MMOSocialIdentityService.IsAuthenticated && creatingCharacter);
            MMOWindowStyle.ResetPanel(infoPanel);
            if (!creatingCharacter || !MMOSocialIdentityService.IsAuthenticated)
            {
                return;
            }

            MMOPlayableRace race = selectedRace;
            MMOPlayableClass characterClass = selectedClass;
            MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null ? archetypeCatalog.Find(race, characterClass) : null;
            string header = $"{race} {characterClass}";
            infoText = MMOUiFactory.CreateText("Info", infoPanel, 17, FontStyle.Normal, TextAnchor.UpperLeft);
            infoText.rectTransform.anchorMin = new Vector2(0f, 1f);
            infoText.rectTransform.anchorMax = new Vector2(1f, 1f);
            infoText.rectTransform.pivot = new Vector2(0.5f, 1f);
            infoText.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            infoText.rectTransform.sizeDelta = new Vector2(-48f, 310f);
            infoText.text = archetype != null
                ? $"{header}\n\n{archetype.RaceDescription}\n\n{archetype.ClassDescription}"
                : $"{header}\n\nSelect a race and class.";

            Text appearanceHeader = MMOUiFactory.CreateText("Appearance Header", infoPanel, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            appearanceHeader.text = "Appearance";
            appearanceHeader.color = new Color(1f, 0.86f, 0.45f);
            appearanceHeader.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            appearanceHeader.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            appearanceHeader.rectTransform.pivot = new Vector2(0.5f, 0f);
            appearanceHeader.rectTransform.anchoredPosition = new Vector2(0f, 220f);
            appearanceHeader.rectTransform.sizeDelta = new Vector2(330f, 34f);

            MMOFaceDefinition face = appearanceCatalog != null
                ? appearanceCatalog.FindFace(selectedFaceId)
                : null;
            MMOHairstyleDefinition hairstyle = appearanceCatalog != null
                ? appearanceCatalog.FindHairstyle(selectedHairstyleId)
                : null;
            MMOHairColorDefinition hairColor = appearanceCatalog != null
                ? appearanceCatalog.FindHairColor(selectedHairColorId)
                : null;
            CreateAppearanceSelector(
                "Face",
                face != null ? face.DisplayName : "Face",
                158f,
                CyclePreviousFace,
                CycleNextFace);
            CreateAppearanceSelector(
                "Hairstyle",
                hairstyle != null ? hairstyle.DisplayName : "Hairstyle",
                104f,
                CyclePreviousHairstyle,
                CycleNextHairstyle);
            CreateAppearanceSelector(
                "Hair Color",
                hairColor != null ? hairColor.DisplayName : "Hair Color",
                50f,
                CyclePreviousHairColor,
                CycleNextHairColor);

            Text appearanceHint = MMOUiFactory.CreateText("Appearance Hint", infoPanel, 13, FontStyle.Italic, TextAnchor.MiddleCenter);
            appearanceHint.text = "This choice is permanent after creation.";
            appearanceHint.color = new Color(0.82f, 0.76f, 0.66f, 1f);
            appearanceHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            appearanceHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            appearanceHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            appearanceHint.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            appearanceHint.rectTransform.sizeDelta = new Vector2(330f, 34f);
        }

        private void CreateAppearanceSelector(
            string objectName,
            string displayName,
            float y,
            UnityEngine.Events.UnityAction previousAction,
            UnityEngine.Events.UnityAction nextAction)
        {
            Text label = MMOUiFactory.CreateText($"{objectName} Label", infoPanel, 17, FontStyle.Bold, TextAnchor.MiddleCenter);
            label.text = displayName;
            label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            label.rectTransform.sizeDelta = new Vector2(210f, 46f);

            CreateAppearanceArrow($"Previous {objectName}", "<", -132f, y, previousAction);
            CreateAppearanceArrow($"Next {objectName}", ">", 132f, y, nextAction);
        }

        private void CreateAppearanceArrow(string objectName, string label, float x, float y, UnityEngine.Events.UnityAction action)
        {
            Button button = MMOUiFactory.CreateTextButton(objectName, infoPanel, label, new Vector2(58f, 46f), new Color(0.18f, 0.12f, 0.06f, 0.96f));
            MMOWindowStyle.ButtonSkin(button);
            button.onClick.AddListener(action);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(x, y);
        }

        private void RefreshPreview()
        {
            if (previewModel != null)
            {
                Destroy(previewModel);
                previewModel = null;
            }

            if (!MMOSocialIdentityService.IsAuthenticated || playerVisualPrefab == null)
            {
                return;
            }

            MMOPlayableRace race = creatingCharacter ? selectedRace : selectedCharacter?.race ?? MMOPlayableRace.Orc;
            MMOPlayableClass characterClass = creatingCharacter ? selectedClass : selectedCharacter?.characterClass ?? MMOPlayableClass.Warrior;
            MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null ? archetypeCatalog.Find(race, characterClass) : null;
            IEnumerable<MMOItemDefinition> equipmentItems = creatingCharacter
                ? archetype?.CreationPreviewEquipment
                : ResolveSavedEquipment(selectedCharacter);
            string hairstyleId = creatingCharacter
                ? selectedHairstyleId
                : selectedCharacter?.hairstyleId;
            string hairColorId = creatingCharacter
                ? selectedHairColorId
                : selectedCharacter?.hairColorId;
            string headStyleId = creatingCharacter
                ? selectedHeadStyleId
                : selectedCharacter?.headStyleId;
            string faceId = creatingCharacter
                ? selectedFaceId
                : selectedCharacter?.faceId;
            previewModel = MMOCharacterPreviewActor.Create(
                playerVisualPrefab,
                previewRoot,
                race,
                characterClass,
                equipmentItems,
                appearanceCatalog,
                hairstyleId,
                headStyleId,
                faceId,
                previewCamera,
                previewScaleMultiplier,
                hairColorId);
        }

        private IEnumerable<MMOItemDefinition> ResolveSavedEquipment(MMOCharacterSaveData character)
        {
            List<MMOItemDefinition> items = new();
            if (character?.equipment == null || itemCatalog == null)
            {
                return items;
            }

            foreach (MMOEquipmentSlotSaveData slot in character.equipment)
            {
                MMOItemDefinition item = slot != null ? itemCatalog.FindById(slot.itemId) : null;
                if (item != null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

        private MMOCharacterSaveData CreateDefaultCharacter()
        {
            selectedRace = MMOPlayableRace.Orc;
            selectedClass = MMOPlayableClass.Warrior;
            string characterId = Guid.NewGuid().ToString("N");
            return CreateCharacterData(MMOCharacterNameUtility.CreateFallbackName($"{selectedRace}{selectedClass}", characterId), characterId);
        }

        private MMOCharacterSaveData CreateCharacterData(string characterName, string characterId = null)
        {
            characterId = string.IsNullOrWhiteSpace(characterId) ? Guid.NewGuid().ToString("N") : characterId;
            if (!MMOCharacterNameUtility.TryValidate(characterName, out string displayName, out string normalizedName, out _))
            {
                displayName = MMOCharacterNameUtility.CreateFallbackName($"{selectedRace}{selectedClass}", characterId);
                normalizedName = MMOCharacterNameUtility.NormalizeLookupName(displayName);
            }

            MMOCharacterSaveData saveData = new()
            {
                characterId = characterId,
                accountId = MMOSocialIdentityService.AccountId,
                characterName = displayName,
                normalizedCharacterName = normalizedName,
                race = selectedRace,
                characterClass = selectedClass,
                headStyleId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHeadStyleId(selectedHeadStyleId)
                    : selectedHeadStyleId,
                faceId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeFaceId(selectedFaceId)
                    : selectedFaceId,
                hairstyleId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHairstyleId(selectedHairstyleId)
                    : selectedHairstyleId,
                hairColorId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHairColorId(selectedHairColorId)
                    : selectedHairColorId,
                level = 1,
                sceneName = MMORealmConfiguration.WorldScene,
                position = new Vector3SaveData(Vector3.zero),
                rotationEuler = new Vector3SaveData(Vector3.zero)
            };

            ApplyArchetypeStartingContent(saveData);
            return saveData;
        }

        private void ApplyArchetypeStartingContent(MMOCharacterSaveData saveData)
        {
            MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null ? archetypeCatalog.Find(saveData.race, saveData.characterClass) : null;
            if (archetype == null)
            {
                return;
            }

            int slotIndex = 0;
            foreach (MMOItemStack stack in archetype.StartingInventoryItems)
            {
                if (stack == null || stack.IsEmpty)
                {
                    continue;
                }

                saveData.inventory.Add(new MMOInventorySlotSaveData
                {
                    slotIndex = slotIndex++,
                    itemId = stack.Item.ItemId,
                    quantity = stack.Quantity
                });
            }

            foreach (MMOItemDefinition item in archetype.StartingEquipment)
            {
                if (item == null || !item.IsEquipment)
                {
                    continue;
                }

                saveData.equipment.Add(new MMOEquipmentSlotSaveData
                {
                    slotType = item.EquipmentSlot,
                    itemId = item.ItemId
                });
            }

            AddStartingWeaponSkill(saveData, MMOWeaponType.Unarmed);
            foreach (MMOWeaponType weaponType in archetype.StartingWeaponSkills)
            {
                AddStartingWeaponSkill(saveData, weaponType);
            }

            foreach (MMOItemDefinition item in archetype.StartingEquipment)
            {
                if (item != null && item.WeaponType != MMOWeaponType.None)
                {
                    AddStartingWeaponSkill(saveData, item.WeaponType);
                }
            }
        }

        private static void AddStartingWeaponSkill(MMOCharacterSaveData saveData, MMOWeaponType weaponType)
        {
            if (weaponType == MMOWeaponType.None)
            {
                return;
            }

            foreach (MMOWeaponSkillSaveEntry existing in saveData.weaponSkills)
            {
                if (existing.weaponType == weaponType)
                {
                    return;
                }
            }

            saveData.weaponSkills.Add(new MMOWeaponSkillSaveEntry
            {
                weaponType = weaponType,
                skillValue = Mathf.Max(5, saveData.level * 5)
            });
        }

        private void SelectRace(MMOPlayableRace race)
        {
            selectedRace = race;
            Refresh();
        }

        private void SelectClass(MMOPlayableClass characterClass)
        {
            selectedClass = characterClass;
            Refresh();
        }

        private void CyclePreviousHairstyle()
        {
            CycleHairstyle(-1);
        }

        private void CyclePreviousHairColor()
        {
            CycleHairColor(-1);
        }

        private void CyclePreviousFace()
        {
            CycleFace(-1);
        }

        private void CycleNextFace()
        {
            CycleFace(1);
        }

        private void CycleFace(int direction)
        {
            if (appearanceCatalog == null || appearanceCatalog.Faces.Count == 0)
            {
                return;
            }

            int currentIndex = appearanceCatalog.IndexOfFace(selectedFaceId);
            int nextIndex = (currentIndex + direction + appearanceCatalog.Faces.Count) % appearanceCatalog.Faces.Count;
            MMOFaceDefinition face = appearanceCatalog.Faces[nextIndex];
            if (face != null)
            {
                selectedFaceId = face.FaceId;
                Refresh();
            }
        }

        private void CycleNextHairstyle()
        {
            CycleHairstyle(1);
        }

        private void CycleNextHairColor()
        {
            CycleHairColor(1);
        }

        private void CycleHairstyle(int direction)
        {
            if (appearanceCatalog == null || appearanceCatalog.Hairstyles.Count == 0)
            {
                return;
            }

            int currentIndex = appearanceCatalog.IndexOfHairstyle(selectedHairstyleId);
            int nextIndex = (currentIndex + direction + appearanceCatalog.Hairstyles.Count) % appearanceCatalog.Hairstyles.Count;
            MMOHairstyleDefinition hairstyle = appearanceCatalog.Hairstyles[nextIndex];
            if (hairstyle != null)
            {
                selectedHairstyleId = hairstyle.HairstyleId;
                Refresh();
            }
        }

        private void CycleHairColor(int direction)
        {
            if (appearanceCatalog == null || appearanceCatalog.HairColors.Count == 0)
            {
                return;
            }

            int currentIndex = appearanceCatalog.IndexOfHairColor(selectedHairColorId);
            int nextIndex = (currentIndex + direction + appearanceCatalog.HairColors.Count)
                % appearanceCatalog.HairColors.Count;
            MMOHairColorDefinition hairColor = appearanceCatalog.HairColors[nextIndex];
            if (hairColor != null)
            {
                selectedHairColorId = hairColor.HairColorId;
                Refresh();
            }
        }

        private void ToggleCreateCharacter()
        {
            creatingCharacter = !creatingCharacter;
            if (creatingCharacter)
            {
                pendingCharacterName = string.Empty;
                selectedHeadStyleId = appearanceCatalog != null
                    ? appearanceCatalog.DefaultHeadStyleId
                    : "head_1";
                selectedFaceId = appearanceCatalog != null
                    ? appearanceCatalog.DefaultFaceId
                    : "face_1";
                selectedHairstyleId = appearanceCatalog != null
                    ? appearanceCatalog.DefaultHairstyleId
                    : "hair_1";
                selectedHairColorId = appearanceCatalog != null
                    ? appearanceCatalog.DefaultHairColorId
                    : "hair_black";
            }

            Refresh();
        }

        private async void CreateCharacter()
        {
            if (!MMOCharacterNameUtility.TryValidate(pendingCharacterName, out string displayName, out string normalizedName, out string error))
            {
                SetStatus(error);
                return;
            }

            if (roster.characters.Exists(character => character.normalizedCharacterName == normalizedName))
            {
                SetStatus($"{displayName} is already in your roster.");
                return;
            }

            selectedCharacter = CreateCharacterData(displayName);
            roster.characters.Add(selectedCharacter);
            if (!await SaveRosterAsync())
            {
                roster.characters.Remove(selectedCharacter);
                selectedCharacter = roster.characters.Count > 0 ? roster.characters[0] : null;
                return;
            }
            creatingCharacter = false;
            Refresh();
        }

        private async void DeleteSelectedCharacter()
        {
            if (selectedCharacter == null || roster.characters.Count <= 1)
            {
                SetStatus("At least one character is required.");
                return;
            }

            MMOCharacterSaveData characterToDelete = selectedCharacter;
            int deletedIndex = roster.characters.IndexOf(characterToDelete);
            roster.characters.Remove(characterToDelete);
            selectedCharacter = roster.characters.Count > 0 ? roster.characters[0] : null;
            if (!await SaveRosterAsync())
            {
                roster.characters.Insert(Mathf.Clamp(deletedIndex, 0, roster.characters.Count), characterToDelete);
                selectedCharacter = characterToDelete;
                Refresh();
                return;
            }

            Refresh();
        }

        private async void EnterWorld()
        {
            if (!MMOSocialIdentityService.IsAuthenticated)
            {
                SetStatus("Log in before entering the world.");
                return;
            }

            if (selectedCharacter == null)
            {
                SetStatus("Select a character first.");
                return;
            }

            if (!await SaveRosterAsync())
            {
                return;
            }

            MMOCharacterSession.Select(selectedCharacter);
            SetStatus("Starting online session...");
            if (!await MMOGameplaySessionService.StartHostedSessionAsync(selectedCharacter.characterName))
            {
                SetStatus($"Unable to enter the world: {MMOGameplaySessionService.LastError}");
                return;
            }

            SceneManager.LoadScene(MMORealmConfiguration.WorldScene);
        }

        private async Task<bool> SaveRosterAsync()
        {
            SetStatus("Saving...");
            NormalizeRosterCharacters();
            try
            {
                await repository.SaveAsync(roster);
                SetStatus(string.Empty);
                return true;
            }
            catch (Exception exception)
            {
                SetStatus($"Unable to save characters to Unity Cloud Save. {exception.Message}");
                return false;
            }
        }

        private bool NormalizeRosterCharacters()
        {
            bool changed = false;
            changed |= roster.characters.RemoveAll(character => character == null || IsForeignAccountCharacter(character)) > 0;
            HashSet<string> usedNames = new();
            foreach (MMOCharacterSaveData character in roster.characters)
            {
                string previousId = character.characterId;
                string previousAccountId = character.accountId;
                string previousName = character.characterName;
                string previousNormalized = character.normalizedCharacterName;
                string previousHeadStyleId = character.headStyleId;
                string previousFaceId = character.faceId;
                string previousHairstyleId = character.hairstyleId;
                string previousHairColorId = character.hairColorId;
                MMOCharacterNameUtility.EnsureCharacterData(character);
                character.headStyleId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHeadStyleId(character.headStyleId)
                    : string.IsNullOrWhiteSpace(character.headStyleId) ? "head_1" : character.headStyleId;
                character.faceId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeFaceId(character.faceId)
                    : string.IsNullOrWhiteSpace(character.faceId) ? "face_1" : character.faceId;
                character.hairstyleId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHairstyleId(character.hairstyleId)
                    : string.IsNullOrWhiteSpace(character.hairstyleId) ? "hair_1" : character.hairstyleId;
                character.hairColorId = appearanceCatalog != null
                    ? appearanceCatalog.NormalizeHairColorId(character.hairColorId)
                    : string.IsNullOrWhiteSpace(character.hairColorId) ? "hair_black" : character.hairColorId;
                while (!usedNames.Add(character.normalizedCharacterName))
                {
                    character.characterName = MMOCharacterNameUtility.CreateFallbackName($"{character.race}{character.characterClass}", character.characterId + usedNames.Count);
                    character.normalizedCharacterName = MMOCharacterNameUtility.NormalizeLookupName(character.characterName);
                }

                changed |= previousId != character.characterId
                    || previousAccountId != character.accountId
                    || previousName != character.characterName
                    || previousNormalized != character.normalizedCharacterName
                    || previousHeadStyleId != character.headStyleId
                    || previousFaceId != character.faceId
                    || previousHairstyleId != character.hairstyleId
                    || previousHairColorId != character.hairColorId;
            }

            return changed;
        }

        private static bool IsForeignAccountCharacter(MMOCharacterSaveData character)
        {
            string accountId = MMOSocialIdentityService.AccountId;
            return character != null
                && !string.IsNullOrWhiteSpace(accountId)
                && !string.IsNullOrWhiteSpace(character.accountId)
                && !string.Equals(character.accountId, accountId, StringComparison.Ordinal);
        }

        private async void LoginAccount()
        {
            MMOAccountServiceResult result = await MMOSocialIdentityService.LoginAsync(accountNameInput != null ? accountNameInput.text : string.Empty, accountPasswordInput != null ? accountPasswordInput.text : string.Empty);
            if (!result.Succeeded)
            {
                SetAccountStatus(result.Message);
                SetStatus(result.Message);
                return;
            }

            await LoadAuthenticatedRosterAsync(result.Message);
        }

        private async void RegisterAccount()
        {
            MMOAccountServiceResult result = await MMOSocialIdentityService.RegisterAsync(accountNameInput != null ? accountNameInput.text : string.Empty, accountPasswordInput != null ? accountPasswordInput.text : string.Empty);
            if (!result.Succeeded)
            {
                SetAccountStatus(result.Message);
                SetStatus(result.Message);
                return;
            }

            await LoadAuthenticatedRosterAsync(result.Message);
        }

        private async Task LoadAuthenticatedRosterAsync(string message)
        {
            repository = CreateRepository();
            selectedCharacter = null;
            roster = new MMOCharacterRosterSaveData();
            creatingCharacter = false;
            Refresh();
            await LoadRosterAsync();
            if (selectedCharacter != null)
            {
                SetStatus(message);
            }
        }

        private void LogoutAccount()
        {
            MMOCharacterSession.Clear();
            MMOSocialIdentityService.Logout();
            repository = null;
            selectedCharacter = null;
            roster = new MMOCharacterRosterSaveData();
            creatingCharacter = false;
            Refresh();
            SetStatus("Logged out.");
        }

        private void HandleAccountSessionLost(string message)
        {
            MMOCharacterSession.Clear();
            MMOSocialIdentityService.Logout();
            repository = null;
            selectedCharacter = null;
            roster = new MMOCharacterRosterSaveData();
            creatingCharacter = false;
            Refresh();
            SetStatus(string.IsNullOrWhiteSpace(message) ? "Account session ended." : message);
        }

        private void SetAccountStatus(string message)
        {
            if (accountStatusText != null)
            {
                accountStatusText.text = message ?? string.Empty;
            }
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }
    }
}
