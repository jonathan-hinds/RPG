using System;
using System.Collections.Generic;
using RPGClone.Player;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOMapHudPresenter : MonoBehaviour
    {
        private const int MinimapTextureSize = 512;
        private const int LargeMapTextureSize = 1024;
        private const float MinimapDiameter = 190f;
        private const float MinimapMarkerInset = 10f;
        private const float MinimapCorpseSize = 25f;
        private const float MinimapDefaultZoom = 72f;
        private const float MinimapMinZoom = 36f;
        private const float MinimapMaxZoom = 180f;
        private const float MinimapZoomStep = 18f;
        private const float LargeMapSize = 720f;
        private const float MarkerRefreshSeconds = 0.35f;

        [SerializeField] private MMOZoneService zoneService;
        [SerializeField] private MMOQuestLog questLog;
        [SerializeField] private Transform player;
        [SerializeField] private MMOInputReader inputReader;
        [SerializeField] private MMOThirdPersonCamera gameplayCameraController;
        [SerializeField] private Key largeMapToggleKey = Key.M;
        [SerializeField, Min(24f)] private float minimapZoom = MinimapDefaultZoom;
        [SerializeField] private float playerArrowHeadingOffsetDegrees;

        private RectTransform root;
        private Transform unread;
        private RectTransform minimapRoot;
        private RectTransform minimapMask;
        private RectTransform[] minimapButtons;
        private RectTransform minimapMarkerLayer;
        private RectTransform minimapPlayerArrow;
        private Text minimapZoneText;
        private Text minimapAreaText;
        private RectTransform minimapPlaque;
        private RawImage minimapRawImage;
        private RectTransform largeMapRoot;
        private RectTransform largeMapImageRect;
        private RectTransform largeMapMarkerLayer;
        private RectTransform largeMapPlayerArrow;
        private Text largeMapZoneText;
        private RawImage largeMapRawImage;
        private Camera minimapCamera;
        private Camera largeMapCamera;
        private RenderTexture minimapTexture;
        private RenderTexture largeMapTexture;
        private Sprite circleSprite;
        private Sprite ringSprite;
        private Sprite triangleSprite;
        private Sprite diamondSprite;
        private bool built;
        private bool updatingLiveMapState;
        private int lastMapRenderFrame = -1;
        private float nextMarkerRefreshTime;
        private readonly List<MMOMapMarkerData> markers = new();
        private readonly List<MMOMapMarkerData> markerScratch = new();
        private readonly List<MapMarkerView> minimapMarkerViews = new();
        private readonly List<MapMarkerView> largeMapMarkerViews = new();
        private readonly HashSet<(Vector3 position, MMOMapMarkerType type)> minimapQuestActions = new();
        private readonly List<Vector2> questIndicatorPositions = new();
        private static readonly Vector2[] QuestIndicatorOffsets =
        {
            Vector2.zero, new(16, 0), new(-16, 0), new(0, 21), new(0, -21),
            new(16, 21), new(-16, 21), new(16, -21), new(-16, -21)
        };
        private readonly Dictionary<(string quest, string objective), (int index, float distance)> nearestCreature = new();

        private void Awake()
        {
            if (RPGClone.Multiplayer.MMORealmConfiguration.IsServerProcess) { enabled = false; return; }
            ResolveReferences();
            BuildIfNeeded();
            EnsureMapCameras();
            RefreshMarkers(true);
            UpdateLiveMapState(true);
        }

        private void OnEnable()
        {
            if (RPGClone.Multiplayer.MMORealmConfiguration.IsServerProcess) return;
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            Canvas.willRenderCanvases += OnWillRenderCanvases;
            ResolveReferences();
            if (questLog != null)
            {
                questLog.Changed -= OnQuestLogChanged;
                questLog.Changed += OnQuestLogChanged;
            }

            if (zoneService != null)
            {
                zoneService.ZoneChanged -= OnZoneChanged;
                zoneService.ZoneChanged += OnZoneChanged;
            }

            MMOGameplaySessionService.Players.Changed -= OnPlayersChanged;
            MMOGameplaySessionService.Players.Changed += OnPlayersChanged;
            MMOGameplaySessionService.Party.Changed -= OnPlayersChanged;
            MMOGameplaySessionService.Party.Changed += OnPlayersChanged;
            MMOGameplaySessionService.SessionChanged -= OnSessionChanged;
            MMOGameplaySessionService.SessionChanged += OnSessionChanged;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            if (questLog != null)
            {
                questLog.Changed -= OnQuestLogChanged;
            }

            if (zoneService != null)
            {
                zoneService.ZoneChanged -= OnZoneChanged;
            }

            MMOGameplaySessionService.Players.Changed -= OnPlayersChanged;
            MMOGameplaySessionService.Party.Changed -= OnPlayersChanged;
            MMOGameplaySessionService.SessionChanged -= OnSessionChanged;
        }

        private void OnDestroy()
        {
            ReleaseTextures();
        }

        private void Update()
        {
            ResolveReferences();
            BuildIfNeeded();
            BindExistingVisualsIfNeeded();
            EnsureMapCameras();
            if (!unread && minimapRoot) unread = minimapRoot.Find("Unread mail");
            if (unread && unread.gameObject.activeSelf != Multiplayer.MMORealmMessages.HasUnreadMail)
                unread.gameObject.SetActive(Multiplayer.MMORealmMessages.HasUnreadMail);
            HandleInput();
            RefreshMarkers(false);
            UpdateZoneLabels();
        }

        private void LateUpdate()
        {
            UpdateLiveMapState(true);
            if (MMOWindowStyle.Active && largeMapRoot && largeMapRoot.gameObject.activeSelf)
            {
                float scale = Mathf.Clamp01(Mathf.Min((root.rect.height - 32) / largeMapRoot.rect.height,
                    (root.rect.width - 32) / largeMapRoot.rect.width));
                largeMapRoot.localScale = Vector3.one * scale;
            }
        }

        private void OnWillRenderCanvases()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            UpdateLiveMapState(false);
        }

        public void Configure(MMOZoneService newZoneService, Transform newPlayer, MMOQuestLog newQuestLog)
        {
            zoneService = newZoneService;
            player = newPlayer;
            questLog = newQuestLog;
            if (Application.isPlaying)
            {
                RebuildVisuals();
            }
            else
            {
                built = false;
            }
        }

        public void RebuildVisuals()
        {
            built = false;
            root = (RectTransform)transform;
            ClearGeneratedVisuals();
            BuildIfNeeded();
            EnsureMapCameras();
            RefreshMarkers(true);
            UpdateLiveMapState(true);
        }

        private void ClearGeneratedVisuals()
        {
            minimapRoot = null;
            minimapMask = null;
            minimapMarkerLayer = null;
            minimapPlayerArrow = null;
            minimapZoneText = null;
            minimapAreaText = null;
            minimapPlaque = null;
            minimapRawImage = null;
            largeMapRoot = null;
            largeMapImageRect = null;
            largeMapMarkerLayer = null;
            largeMapPlayerArrow = null;
            largeMapZoneText = null;
            largeMapRawImage = null;
            minimapMarkerViews.Clear();
            largeMapMarkerViews.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void UpdateLiveMapState(bool renderSurface)
        {
            if (updatingLiveMapState)
            {
                return;
            }

            updatingLiveMapState = true;
            try
            {
                ResolveReferences();
                BuildIfNeeded();
                BindExistingVisualsIfNeeded();
                EnsureMapCameras();

                if (renderSurface)
                {
                    UpdateMapSurface();
                }
                else
                {
                    UpdateZoneLabels();
                }

                UpdateMarkerPositions();
                UpdatePlayerIndicators();
            }
            finally
            {
                updatingLiveMapState = false;
            }
        }

        private void ResolveReferences()
        {
            if (player == null)
            {
                player = MMOGameplaySessionService.LocalPlayer.PlayerTransform;
            }

            if (questLog == null && player != null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out questLog);
            }

            if (inputReader == null && player != null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out inputReader);
            }

            Camera mainCamera = MMOGameplaySessionService.LocalPlayer.MainCamera;
            if (gameplayCameraController == null && mainCamera != null)
            {
                gameplayCameraController = mainCamera.GetComponent<MMOThirdPersonCamera>();
            }

            if (zoneService == null)
            {
                zoneService = FindAnyObjectByType<MMOZoneService>();
            }
        }

        private void BuildIfNeeded()
        {
            if (built)
            {
                return;
            }

            root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0.5f);
            ClearGeneratedVisuals();

            circleSprite ??= CreateCircleSprite(128, false);
            ringSprite ??= CreateCircleSprite(128, true);
            triangleSprite ??= CreateTriangleSprite(64);
            diamondSprite ??= CreateDiamondSprite(48);

            BuildMinimap();
            BuildLargeMap();
            BindExistingVisualsIfNeeded();
            built = true;
        }

        private void BindExistingVisualsIfNeeded()
        {
            if (minimapRawImage == null)
            {
                Transform minimapImage = transform.Find("Minimap/Minimap Mask/Minimap Image");
                minimapRawImage = minimapImage != null ? minimapImage.GetComponent<RawImage>() : null;
            }

            if (largeMapRawImage == null)
            {
                Transform largeMapImage = transform.Find("Large Zone Map/Map Image");
                largeMapRawImage = largeMapImage != null ? largeMapImage.GetComponent<RawImage>() : null;
            }

            if (minimapMarkerLayer == null)
            {
                minimapMarkerLayer = transform.Find("Minimap/Minimap Markers") as RectTransform;
            }

            if (minimapPlayerArrow == null)
            {
                minimapPlayerArrow = transform.Find("Minimap/Minimap Markers/Player Arrow") as RectTransform;
            }

            if (largeMapMarkerLayer == null)
            {
                largeMapMarkerLayer = transform.Find("Large Zone Map/Large Map Markers") as RectTransform;
            }

            if (largeMapPlayerArrow == null)
            {
                largeMapPlayerArrow = transform.Find("Large Zone Map/Large Map Markers/Player Arrow") as RectTransform;
            }

            if (largeMapRoot == null)
            {
                largeMapRoot = transform.Find("Large Zone Map") as RectTransform;
            }
        }

        private void BuildMinimap()
        {
            minimapRoot = MMOUiFactory.CreateRect("Minimap", transform);
            minimapRoot.anchorMin = new Vector2(1f, 1f);
            minimapRoot.anchorMax = new Vector2(1f, 1f);
            minimapRoot.pivot = new Vector2(1f, 1f);
            minimapRoot.anchoredPosition = new Vector2(-30f, -28f);
            minimapRoot.sizeDelta = new Vector2(238f, 238f);

            Image maskImage = MMOUiFactory.CreateImage("Minimap Mask", minimapRoot, Color.white, false);
            maskImage.sprite = circleSprite;
            minimapMask = maskImage.rectTransform;
            minimapMask.anchorMin = new Vector2(0.5f, 1f);
            minimapMask.anchorMax = new Vector2(0.5f, 1f);
            minimapMask.pivot = new Vector2(0.5f, 1f);
            minimapMask.anchoredPosition = new Vector2(-20f, 0f);
            minimapMask.sizeDelta = new Vector2(MinimapDiameter, MinimapDiameter);
            Mask mask = maskImage.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            RectTransform minimapImageRect = MMOUiFactory.CreateRect("Minimap Image", minimapMask);
            MMOUiFactory.Stretch(minimapImageRect);
            minimapRawImage = minimapImageRect.gameObject.AddComponent<RawImage>();
            minimapRawImage.color = Color.white;
            minimapRawImage.raycastTarget = false;
            CreateMinimapRenderFeed();

            Image border = MMOUiFactory.CreateImage("Minimap Ring", minimapRoot, new Color(0.77f, 0.65f, 0.38f, 1f), false);
            border.sprite = ringSprite;
            border.rectTransform.anchorMin = minimapMask.anchorMin;
            border.rectTransform.anchorMax = minimapMask.anchorMax;
            border.rectTransform.pivot = minimapMask.pivot;
            border.rectTransform.anchoredPosition = minimapMask.anchoredPosition;
            border.rectTransform.sizeDelta = new Vector2(MinimapDiameter + 10f, MinimapDiameter + 10f);

            minimapMarkerLayer = MMOUiFactory.CreateRect("Minimap Markers", minimapRoot);
            minimapMarkerLayer.anchorMin = minimapMask.anchorMin;
            minimapMarkerLayer.anchorMax = minimapMask.anchorMax;
            minimapMarkerLayer.pivot = minimapMask.pivot;
            minimapMarkerLayer.anchoredPosition = minimapMask.anchoredPosition;
            minimapMarkerLayer.sizeDelta = minimapMask.sizeDelta;

            minimapPlayerArrow = CreateIcon("Player Arrow", minimapMarkerLayer, triangleSprite, new Color(1f, 0.95f, 0.72f, 1f), new Vector2(18f, 22f));
            minimapPlayerArrow.anchoredPosition = Vector2.zero;
            ConfigurePlayerIndicator(minimapPlayerArrow, false);

            Button zoomIn = MMOUiFactory.CreateTextButton("Zoom In", minimapRoot, "+", new Vector2(25f, 25f), new Color(0.06f, 0.052f, 0.04f, 0.94f));
            zoomIn.onClick.AddListener(ZoomIn);
            SetButtonTransform(zoomIn, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-2f, -18f));

            Button zoomOut = MMOUiFactory.CreateTextButton("Zoom Out", minimapRoot, "-", new Vector2(25f, 25f), new Color(0.06f, 0.052f, 0.04f, 0.94f));
            zoomOut.onClick.AddListener(ZoomOut);
            SetButtonTransform(zoomOut, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-2f, -47f));

            Button mapButton = MMOUiFactory.CreateTextButton("Open Map", minimapRoot, "M", new Vector2(25f, 25f), new Color(0.06f, 0.052f, 0.04f, 0.94f));
            mapButton.onClick.AddListener(ToggleLargeMap);
            SetButtonTransform(mapButton, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-2f, -76f));

            minimapButtons = new[] { (RectTransform)zoomIn.transform, (RectTransform)zoomOut.transform, (RectTransform)mapButton.transform };
            minimapZoneText = MMOUiFactory.CreateText("Zone Name", minimapRoot, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
            minimapAreaText = MMOUiFactory.CreateText("Area Name", minimapRoot, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
            minimapAreaText.resizeTextForBestFit = true;
            minimapAreaText.resizeTextMinSize = 10;
            minimapAreaText.resizeTextMaxSize = 12;
            Vector2 top = new(0.5f, 1f);
            MMOHudStyle.Place(minimapZoneText.transform, top, -20, -MinimapDiameter - 10, 190, 22);
            MMOHudStyle.Place(minimapAreaText.transform, top, -20, -MinimapDiameter - 30, 190, 18);
            minimapZoneText.color = new Color(1f, 0.86f, 0.42f, 1f);
            if (MMOHudStyle.Enabled)
                minimapPlaque = MMOHudStyle.Minimap(minimapRoot, minimapMask, minimapMarkerLayer, border,
                    minimapZoneText, minimapAreaText, zoomIn, zoomOut, mapButton);
        }

        private void BuildLargeMap()
        {
            largeMapRoot = MMOUiFactory.CreateRect("Large Zone Map", transform);
            largeMapRoot.anchorMin = new Vector2(0.5f, 0.5f);
            largeMapRoot.anchorMax = new Vector2(0.5f, 0.5f);
            largeMapRoot.pivot = new Vector2(0.5f, 0.5f);
            largeMapRoot.anchoredPosition = Vector2.zero;
            largeMapRoot.sizeDelta = new Vector2(860f, 820f);
            largeMapRoot.gameObject.SetActive(false);

            Image dim = MMOUiFactory.CreateImage("Backdrop", largeMapRoot, new Color(0.01f, 0.01f, 0.012f, 0.72f), false);
            dim.rectTransform.sizeDelta = new Vector2(2200f, 1400f);
            dim.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            dim.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dim.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dim.rectTransform.SetAsFirstSibling();

            Image frame = MMOUiFactory.CreateImage("Map Frame", largeMapRoot, new Color(0.045f, 0.036f, 0.027f, 0.97f), false);
            MMOUiFactory.Stretch(frame.rectTransform);

            largeMapImageRect = MMOUiFactory.CreateRect("Map Image", largeMapRoot);
            largeMapImageRect.anchorMin = new Vector2(0.5f, 0.5f);
            largeMapImageRect.anchorMax = new Vector2(0.5f, 0.5f);
            largeMapImageRect.pivot = new Vector2(0.5f, 0.5f);
            largeMapImageRect.anchoredPosition = new Vector2(0f, -18f);
            largeMapImageRect.sizeDelta = new Vector2(LargeMapSize, LargeMapSize);
            largeMapRawImage = largeMapImageRect.gameObject.AddComponent<RawImage>();
            largeMapRawImage.color = Color.white;
            largeMapRawImage.raycastTarget = false;
            CreateLargeMapRenderFeed();

            Image mapBorder = MMOUiFactory.CreateImage("Map Border", largeMapRoot, new Color(0.75f, 0.62f, 0.34f, 1f), false);
            mapBorder.rectTransform.anchorMin = largeMapImageRect.anchorMin;
            mapBorder.rectTransform.anchorMax = largeMapImageRect.anchorMax;
            mapBorder.rectTransform.pivot = largeMapImageRect.pivot;
            mapBorder.rectTransform.anchoredPosition = largeMapImageRect.anchoredPosition;
            mapBorder.rectTransform.sizeDelta = new Vector2(LargeMapSize + 8f, LargeMapSize + 8f);
            mapBorder.transform.SetAsFirstSibling();

            largeMapMarkerLayer = MMOUiFactory.CreateRect("Large Map Markers", largeMapRoot);
            largeMapMarkerLayer.anchorMin = largeMapImageRect.anchorMin;
            largeMapMarkerLayer.anchorMax = largeMapImageRect.anchorMax;
            largeMapMarkerLayer.pivot = largeMapImageRect.pivot;
            largeMapMarkerLayer.anchoredPosition = largeMapImageRect.anchoredPosition;
            largeMapMarkerLayer.sizeDelta = largeMapImageRect.sizeDelta;

            largeMapPlayerArrow = CreateIcon("Player Arrow", largeMapMarkerLayer, triangleSprite, new Color(1f, 0.96f, 0.72f, 1f), new Vector2(22f, 28f));
            ConfigurePlayerIndicator(largeMapPlayerArrow, true);

            largeMapZoneText = MMOUiFactory.CreateText("Zone Name", largeMapRoot, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
            largeMapZoneText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            largeMapZoneText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            largeMapZoneText.rectTransform.pivot = new Vector2(0.5f, 1f);
            largeMapZoneText.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            largeMapZoneText.rectTransform.sizeDelta = new Vector2(500f, 34f);
            largeMapZoneText.color = new Color(1f, 0.84f, 0.38f, 1f);

            Button close = MMOUiFactory.CreateTextButton("Close", largeMapRoot, "X", new Vector2(30f, 30f), new Color(0.08f, 0.055f, 0.04f, 0.96f));
            close.onClick.AddListener(CloseLargeMap);
            SetButtonTransform(close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f));
            close.transform.SetAsLastSibling();
            if (MMOWindowStyle.Active)
            {
                MMOHudStyle.ClearImage(frame.transform, true);
                MMOWindowStyle.Header(largeMapRoot, largeMapZoneText, close, MMOHudGraphic.Shape.Map);
                dim.transform.SetAsFirstSibling();
                mapBorder.transform.SetSiblingIndex(2);
                mapBorder.rectTransform.sizeDelta = new(LargeMapSize + 4, LargeMapSize + 4);
            }
        }

        private static void SetButtonTransform(Button button, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition)
        {
            if (button == null)
            {
                return;
            }

            if (button.targetGraphic == null && button.TryGetComponent(out Graphic graphic))
            {
                button.targetGraphic = graphic;
            }

            if (button.transform is not RectTransform rectTransform)
            {
                return;
            }

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
        }

        private void EnsureMapCameras()
        {
            BindExistingVisualsIfNeeded();
            bool minimapNeedsTexture = minimapTexture == null || !minimapTexture.IsCreated();
            bool largeMapNeedsTexture = largeMapTexture == null || !largeMapTexture.IsCreated();
            bool largeMapVisible = largeMapRoot != null && largeMapRoot.gameObject.activeInHierarchy;
            if (minimapNeedsTexture)
            {
                CreateMinimapRenderFeed();
            }

            if (largeMapNeedsTexture && largeMapVisible)
            {
                CreateLargeMapRenderFeed();
            }

            if (minimapRawImage != null)
            {
                minimapRawImage.texture = minimapTexture;
                minimapRawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }

            if (largeMapRawImage != null && largeMapTexture != null)
            {
                largeMapRawImage.texture = largeMapTexture;
                largeMapRawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }

            RemoveMapCameraFollower(minimapCamera);
            RemoveMapCameraFollower(largeMapCamera);

            if (minimapRawImage != null && minimapRawImage.texture == null)
            {
                Debug.LogError("Map HUD could not assign the minimap render texture.");
            }

            if (largeMapVisible && largeMapRawImage != null && largeMapRawImage.texture == null)
            {
                Debug.LogError("Map HUD could not assign the large map render texture.");
            }
        }

        private void CreateMinimapRenderFeed()
        {
            ReleaseRenderTexture(ref minimapTexture);
            minimapTexture = CreateRenderTexture("RPGClone_Minimap", MinimapTextureSize);
            minimapCamera = EnsureCamera("RPG Clone Minimap Camera", minimapTexture);
            RemoveMapCameraFollower(minimapCamera);
            if (minimapRawImage != null)
            {
                minimapRawImage.texture = minimapTexture;
                minimapRawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }

            PositionAndRenderMapCameras();
            lastMapRenderFrame = Time.frameCount;
        }

        private void CreateLargeMapRenderFeed()
        {
            ReleaseRenderTexture(ref largeMapTexture);
            largeMapTexture = CreateRenderTexture("RPGClone_LargeZoneMap", LargeMapTextureSize);
            largeMapCamera = EnsureCamera("RPG Clone Large Map Camera", largeMapTexture);
            RemoveMapCameraFollower(largeMapCamera);
            if (largeMapRawImage != null)
            {
                largeMapRawImage.texture = largeMapTexture;
                largeMapRawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            }

            PositionAndRenderMapCameras();
            lastMapRenderFrame = Time.frameCount;
        }

        private Camera EnsureCamera(string cameraName, RenderTexture targetTexture)
        {
            GameObject cameraObject = GameObject.Find(cameraName);
            if (cameraObject == null)
            {
                cameraObject = new GameObject(cameraName);
            }

            Camera camera = cameraObject.GetComponent<Camera>();
            if (camera == null)
            {
                camera = cameraObject.AddComponent<Camera>();
            }

            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.08f, 1f);
            camera.cullingMask = ~0;
            camera.depth = -100f;
            camera.targetTexture = targetTexture;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1600f;
            camera.useOcclusionCulling = false;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            AudioListener listener = cameraObject.GetComponent<AudioListener>();
            if (listener != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(listener);
                }
                else
                {
                    DestroyImmediate(listener);
                }
            }

            return camera;
        }

        private static void RemoveMapCameraFollower(Camera targetCamera)
        {
            if (targetCamera == null)
            {
                return;
            }

            MMOMapCameraFollower follower = targetCamera.GetComponent<MMOMapCameraFollower>();
            if (follower == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(follower);
            }
            else
            {
                DestroyImmediate(follower);
            }
        }

        private static RenderTexture CreateRenderTexture(string textureName, int size)
        {
            RenderTexture texture = new(size, size, 24, RenderTextureFormat.ARGB32)
            {
                name = textureName,
                useMipMap = false,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.Create();
            return texture;
        }

        private void UpdateMapSurface()
        {
            if (lastMapRenderFrame != Time.frameCount)
            {
                PositionAndRenderMapCameras();
                lastMapRenderFrame = Time.frameCount;
            }

            UpdateZoneLabels();
        }

        private void UpdateZoneLabels()
        {
            MMOZoneDefinition zone = zoneService != null ? zoneService.CurrentZone : null;
            string zoneName = zone != null ? zone.DisplayName : "Current Zone";
            if (minimapZoneText != null)
            {
                minimapZoneText.text = zoneName;
            }

            if (minimapAreaText != null)
            {
                string area = zone != null ? zoneService.CurrentAreaName : string.Empty;
                if (minimapAreaText.text != area)
                {
                    minimapAreaText.text = area;
                    if (minimapPlaque != null)
                        MMOHudStyle.LayoutMinimapPlaque(minimapPlaque, minimapZoneText, area.Length > 0);
                }
            }

            if (largeMapZoneText != null)
            {
                largeMapZoneText.text = zoneName;
            }
        }

        private void PositionAndRenderMapCameras()
        {
            ResolveReferences();
            if (player == null)
            {
                return;
            }

            Bounds mapBounds = ResolveMapBounds();
            float cameraHeight = Mathf.Max(mapBounds.max.y + 260f, player.position.y + 260f);

            if (minimapCamera != null)
            {
                minimapCamera.transform.SetPositionAndRotation(
                    new Vector3(player.position.x, cameraHeight, player.position.z),
                    Quaternion.Euler(90f, 0f, 0f));
                minimapCamera.orthographicSize = Mathf.Clamp(minimapZoom, MinimapMinZoom, MinimapMaxZoom);
                RenderMap(minimapCamera);
            }

            if (largeMapCamera != null)
            {
                largeMapCamera.transform.SetPositionAndRotation(
                    new Vector3(mapBounds.center.x, cameraHeight, mapBounds.center.z),
                    Quaternion.Euler(90f, 0f, 0f));
                largeMapCamera.orthographicSize = Mathf.Max(20f, Mathf.Max(mapBounds.size.x, mapBounds.size.z) * 0.5f);

                if (largeMapRoot == null || largeMapRoot.gameObject.activeInHierarchy)
                {
                    RenderMap(largeMapCamera);
                }
            }
        }

        // The overhead cameras sit above most of the zone's fog range.
        private static void RenderMap(Camera map)
        {
            bool fog = RenderSettings.fog;
            try
            {
                RenderSettings.fog = false;
                map.Render();
            }
            finally
            {
                RenderSettings.fog = fog;
            }
        }

        private Bounds ResolveMapBounds()
        {
            MMOZoneDefinition zone = zoneService != null ? zoneService.CurrentZone : null;
            if (zone != null)
            {
                return zone.WorldBounds;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null && terrain.terrainData != null)
            {
                Vector3 size = terrain.terrainData.size;
                return new Bounds(terrain.transform.position + size * 0.5f, new Vector3(size.x, Mathf.Max(size.y, 180f), size.z));
            }

            Vector3 center = player != null ? player.position : Vector3.zero;
            return new Bounds(center, new Vector3(520f, 180f, 520f));
        }

        private void HandleInput()
        {
            Keyboard keyboard = MMOMailPresenter.Typing ? null : Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            KeyControl key = keyboard[largeMapToggleKey];
            if (largeMapRoot != null && largeMapRoot.gameObject.activeSelf && keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseLargeMap();
                return;
            }

            if ((key != null && key.wasPressedThisFrame) || keyboard.mKey.wasPressedThisFrame)
            {
                ToggleLargeMap();
            }
        }

        private void RefreshMarkers(bool force)
        {
            if (!force && Time.unscaledTime < nextMarkerRefreshTime)
            {
                return;
            }

            nextMarkerRefreshTime = Time.unscaledTime + MarkerRefreshSeconds;
            markerScratch.Clear();
            markerScratch.AddRange(MMOQuestMapMarkerProvider.BuildQuestMarkers(questLog));
            MMOPlayerMapMarkerProvider.AddRemotePlayerMarkers(markerScratch);
            if (player && player.TryGetComponent(out RPGClone.Player.MMOPlayerMotor motor) &&
                motor.Life.phase == Multiplayer.MMOLifePhase.Spirit)
                markerScratch.Add(new MMOMapMarkerData("corpse", "Your body", "Return here to resurrect",
                    motor.Life.corpse, 0, MMOMapMarkerType.Corpse, new Color(.26f,.86f,1f), false));
            // Minimap-only entries stay at the end so large-map view indices still match.
            var resources = Crafting.MMOGatheringWorld.Instance;
            if (resources) resources.AddMarkers(markerScratch, player, minimapZoom);
            bool rebuildViews = force || HasMarkerLayoutChanged(markerScratch);
            markers.Clear();
            markers.AddRange(markerScratch);
            if (rebuildViews)
            {
                RebuildMarkerLayer(minimapMarkerLayer, true);
                RebuildMarkerLayer(largeMapMarkerLayer, false);
            }
            else
            {
                RefreshMarkerViewData(minimapMarkerViews);
                RefreshMarkerViewData(largeMapMarkerViews);
            }

            UpdateLiveMapState(false);
        }

        private bool HasMarkerLayoutChanged(IReadOnlyList<MMOMapMarkerData> newMarkers)
        {
            if (markers.Count != newMarkers.Count)
            {
                return true;
            }

            for (int i = 0; i < markers.Count; i++)
            {
                MMOMapMarkerData current = markers[i];
                MMOMapMarkerData next = newMarkers[i];
                if (current.MarkerId != next.MarkerId || current.MarkerType != next.MarkerType || current.IsArea != next.IsArea)
                {
                    return true;
                }
            }

            return false;
        }

        private void RefreshMarkerViewData(List<MapMarkerView> markerViews)
        {
            int count = Mathf.Min(markerViews.Count, markers.Count);
            for (int i = 0; i < count; i++)
            {
                MapMarkerView markerView = markerViews[i];
                markerView.Marker = markers[i];
                markerView.TooltipTrigger?.Configure(() => markerView.Marker);
            }
        }

        private void RebuildMarkerLayer(RectTransform layer, bool minimap)
        {
            if (layer == null)
            {
                return;
            }

            if (minimap)
            {
                minimapMarkerViews.Clear();
            }
            else
            {
                largeMapMarkerViews.Clear();
            }

            RectTransform playerArrow = minimap ? minimapPlayerArrow : largeMapPlayerArrow;
            for (int i = layer.childCount - 1; i >= 0; i--)
            {
                Transform child = layer.GetChild(i);
                if (child != playerArrow)
                {
                    Destroy(child.gameObject);
                }
            }

            RectTransform corpse = null;
            var views = minimap ? minimapMarkerViews : largeMapMarkerViews;
            foreach (MMOMapMarkerData marker in markers)
            {
                if (minimap)
                {
                    AddMinimapMarker(marker);
                }
                else if (marker.MarkerType != MMOMapMarkerType.Resource)
                {
                    AddLargeMapMarker(marker);
                }
                if (marker.MarkerType == MMOMapMarkerType.Corpse && views.Count > 0)
                    corpse = views[views.Count - 1].Icon;
            }

            playerArrow?.SetAsLastSibling();
            corpse?.SetAsLastSibling();
        }

        private void AddMinimapMarker(MMOMapMarkerData marker)
        {
            if (player == null || minimapMarkerLayer == null)
            {
                return;
            }

            float half = MinimapDiameter * 0.5f;
            Vector2 local = WorldToMinimapPosition(marker, half, out bool clamped);
            RectTransform area = null;
            if (marker.IsArea && !clamped)
            {
                float radiusPixels = Mathf.Clamp(marker.Radius / minimapZoom * half, 8f, MinimapDiameter);
                area = CreateIcon($"Area {marker.MarkerId}", minimapMarkerLayer, circleSprite, WithAlpha(marker.Color, 0.2f), new Vector2(radiusPixels * 2f, radiusPixels * 2f));
                area.anchoredPosition = local;
            }

            RectTransform icon = CreateMarkerIcon($"Marker {marker.MarkerId}", minimapMarkerLayer, marker, clamped ? WithAlpha(marker.Color, 0.72f) : marker.Color, true);
            if (marker.IsQuestIndicator && clamped) icon.gameObject.SetActive(false);
            icon.anchoredPosition = local;
            icon.localRotation = ResolveMarkerRotation(marker);
            MapMarkerView markerView = new(marker, icon, area);
            AttachMarkerTooltip(icon, markerView);
            minimapMarkerViews.Add(markerView);
            if (markerView.CorpseSymbol) markerView.PointToBody(local, clamped);
        }

        private void AddLargeMapMarker(MMOMapMarkerData marker)
        {
            if (largeMapMarkerLayer == null)
            {
                return;
            }

            Bounds mapBounds = ResolveMapBounds();
            Vector2 local = WorldToLargeMapPosition(mapBounds, marker.WorldPosition);
            RectTransform area = null;
            if (marker.IsArea)
            {
                float zoneScale = LargeMapSize / Mathf.Max(mapBounds.size.x, mapBounds.size.z, 1f);
                float radiusPixels = Mathf.Clamp(marker.Radius * zoneScale, 14f, LargeMapSize);
                area = CreateIcon($"Area {marker.MarkerId}", largeMapMarkerLayer, circleSprite, WithAlpha(marker.Color, 0.18f), new Vector2(radiusPixels * 2f, radiusPixels * 2f));
                area.anchoredPosition = local;
            }

            RectTransform icon = CreateMarkerIcon($"Marker {marker.MarkerId}", largeMapMarkerLayer, marker, marker.Color, false);
            icon.anchoredPosition = local;
            icon.localRotation = ResolveMarkerRotation(marker);
            MapMarkerView markerView = new(marker, icon, area);
            AttachMarkerTooltip(icon, markerView);
            largeMapMarkerViews.Add(markerView);
        }

        private static void AttachMarkerTooltip(RectTransform icon, MapMarkerView markerView)
        {
            if (icon == null)
            {
                return;
            }

            if (icon.TryGetComponent(out Image iconImage))
            {
                iconImage.raycastTarget = true;
            }

            MMOMapMarkerTooltipTrigger trigger = icon.GetComponent<MMOMapMarkerTooltipTrigger>();
            if (trigger == null)
            {
                trigger = icon.gameObject.AddComponent<MMOMapMarkerTooltipTrigger>();
            }

            trigger.Configure(() => markerView.Marker);
            markerView.TooltipTrigger = trigger;
        }

        private Vector2 WorldToMinimapPosition(in MMOMapMarkerData marker, float halfSize, out bool clamped)
        {
            Vector3 delta = marker.WorldPosition - player.position;
            Vector2 local = new Vector2(delta.x, delta.z) / Mathf.Clamp(minimapZoom, MinimapMinZoom, MinimapMaxZoom) * halfSize;
            float max = halfSize - MinimapMarkerInset;
            if (marker.MarkerType == MMOMapMarkerType.Corpse && minimapButtons != null)
            {
                // The zoom, map and mail buttons overlap the rim. Stop at the first
                // intersection with a button along the bearing to the body.
                Vector2 direction = local.normalized;
                foreach (var button in minimapButtons) max = ClearButton(button, direction, max);
                if (unread && unread.gameObject.activeSelf) max = ClearButton((RectTransform)unread, direction, max);
            }
            clamped = local.magnitude > max;
            return clamped && !marker.IsQuestIndicator ? local.normalized * max : local;
        }

        private float ClearButton(RectTransform button, Vector2 direction, float radius)
        {
            Vector2 center = minimapMarkerLayer.InverseTransformPoint(button.TransformPoint(button.rect.center));
            center -= minimapMarkerLayer.rect.center;
            float along = Vector2.Dot(direction, center);
            if (along <= 0) return radius;
            float clearance = (button.rect.size.magnitude + MinimapCorpseSize) * .5f;
            float chordSquared = clearance * clearance - (center - direction * along).sqrMagnitude;
            return chordSquared <= 0 ? radius : Mathf.Clamp(along - Mathf.Sqrt(chordSquared), 0, radius);
        }

        private static Vector2 WorldToLargeMapPosition(MMOZoneDefinition zone, Vector3 worldPosition)
        {
            Vector2 normalized = zone.WorldToNormalized(worldPosition);
            return new Vector2((normalized.x - 0.5f) * LargeMapSize, (normalized.y - 0.5f) * LargeMapSize);
        }

        private static Vector2 WorldToLargeMapPosition(Bounds bounds, Vector3 worldPosition)
        {
            Vector3 min = bounds.min;
            Vector3 size = bounds.size;
            float x = size.x > Mathf.Epsilon ? Mathf.Clamp01((worldPosition.x - min.x) / size.x) : 0.5f;
            float y = size.z > Mathf.Epsilon ? Mathf.Clamp01((worldPosition.z - min.z) / size.z) : 0.5f;
            return new Vector2((x - 0.5f) * LargeMapSize, (y - 0.5f) * LargeMapSize);
        }

        private void UpdateMarkerPositions()
        {
            if (player == null)
            {
                return;
            }

            float half = MinimapDiameter * 0.5f;
            // A shared loot table can produce hundreds of targets. Keep all local
            // targets, but only one direction per distant creature objective.
            nearestCreature.Clear();
            minimapQuestActions.Clear();
            Vector3 here = player.position;
            for (int i = 0; i < minimapMarkerViews.Count; i++)
            {
                var marker = minimapMarkerViews[i].Marker;
                if (marker.IsQuestIndicator) minimapQuestActions.Add((marker.WorldPosition, marker.MarkerType));
                if (marker.MarkerType != MMOMapMarkerType.QuestCreatureArea) continue;
                var key = (marker.Detail, marker.Label);
                var delta = marker.WorldPosition - here;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (!nearestCreature.TryGetValue(key, out var best) || distance < best.distance)
                    nearestCreature[key] = (i, distance);
            }
            for (int i = 0; i < minimapMarkerViews.Count; i++)
            {
                UpdateMinimapMarkerPosition(minimapMarkerViews[i], half, i);
            }

            Bounds mapBounds = ResolveMapBounds();
            questIndicatorPositions.Clear();
            for (int i = 0; i < largeMapMarkerViews.Count; i++)
            {
                UpdateLargeMapMarkerPosition(largeMapMarkerViews[i], mapBounds);
            }
        }

        // Separate crowded world map icons independently of the player's position.
        private Vector2 PlaceLargeMapQuestIndicator(Vector2 point)
        {
            Vector2 position = point;
            foreach (Vector2 offset in QuestIndicatorOffsets)
            {
                Vector2 candidate = point + offset;
                if (Mathf.Max(Mathf.Abs(candidate.x), Mathf.Abs(candidate.y)) > LargeMapSize * .5f - 10f) continue;
                bool occupied = false;
                foreach (Vector2 other in questIndicatorPositions)
                {
                    if (Mathf.Abs(candidate.x - other.x) >= 15f || Mathf.Abs(candidate.y - other.y) >= 20f) continue;
                    occupied = true;
                    break;
                }
                if (occupied) continue;
                position = candidate;
                break;
            }
            questIndicatorPositions.Add(position);
            return position;
        }

        private void UpdateMinimapMarkerPosition(MapMarkerView markerView, float halfSize, int index)
        {
            if (markerView.Icon == null)
            {
                return;
            }

            Vector2 local = WorldToMinimapPosition(markerView.Marker, halfSize, out bool clamped);
            var marker = markerView.Marker;
            // The arrow draws over the NPC. Only a co-located ! and ? split
            // their anchor, with fixed spacing even as the player walks past.
            if (marker.IsQuestIndicator && !clamped)
            {
                bool offer = marker.MarkerType == MMOMapMarkerType.QuestAvailable;
                var other = offer ? MMOMapMarkerType.QuestTurnIn : MMOMapMarkerType.QuestAvailable;
                if (minimapQuestActions.Contains((marker.WorldPosition, other)))
                {
                    local.x += offer ? -7f : 7f;
                    clamped = local.magnitude > halfSize - MinimapMarkerInset;
                }
            }
            bool visible = !clamped || marker.MarkerType switch
            {
                MMOMapMarkerType.Resource => false,
                MMOMapMarkerType.QuestCreatureArea => nearestCreature[(marker.Detail, marker.Label)].index == index,
                _ => !marker.IsQuestIndicator
            };
            if (markerView.Icon.gameObject.activeSelf != visible) markerView.Icon.gameObject.SetActive(visible);
            if (!visible)
            {
                if (markerView.Area != null) markerView.Area.gameObject.SetActive(false);
                return;
            }
            markerView.Icon.anchoredPosition = local;
            if (marker.IsQuestIndicator) return;
            if (markerView.CorpseSymbol)
            {
                markerView.PointToBody(local, clamped);
                return;
            }
            markerView.Icon.localRotation = ResolveMarkerRotation(markerView.Marker);
            Image iconImage = markerView.Icon.GetComponent<Image>();
            if (iconImage != null)
            {
                iconImage.color = clamped ? WithAlpha(markerView.Marker.Color, 0.72f) : markerView.Marker.Color;
            }

            if (markerView.Area == null)
            {
                return;
            }

            bool showArea = markerView.Marker.IsArea && !clamped;
            markerView.Area.gameObject.SetActive(showArea);
            if (!showArea)
            {
                return;
            }

            float radiusPixels = Mathf.Clamp(markerView.Marker.Radius / Mathf.Max(1f, minimapZoom) * halfSize, 8f, MinimapDiameter);
            markerView.Area.anchoredPosition = local;
            markerView.Area.sizeDelta = new Vector2(radiusPixels * 2f, radiusPixels * 2f);
        }

        private void UpdateLargeMapMarkerPosition(MapMarkerView markerView, Bounds mapBounds)
        {
            if (markerView.Icon == null)
            {
                return;
            }

            Vector2 local = WorldToLargeMapPosition(mapBounds, markerView.Marker.WorldPosition);
            if (markerView.Marker.IsQuestIndicator)
                local = PlaceLargeMapQuestIndicator(local);
            markerView.Icon.anchoredPosition = local;
            markerView.Icon.localRotation = ResolveMarkerRotation(markerView.Marker);

            if (markerView.Area != null)
            {
                float zoneScale = LargeMapSize / Mathf.Max(mapBounds.size.x, mapBounds.size.z, 1f);
                float radiusPixels = Mathf.Clamp(markerView.Marker.Radius * zoneScale, 14f, LargeMapSize);
                markerView.Area.anchoredPosition = local;
                markerView.Area.sizeDelta = new Vector2(radiusPixels * 2f, radiusPixels * 2f);
            }

        }

        private void UpdatePlayerIndicators()
        {
            if (player == null)
            {
                return;
            }

            Quaternion arrowRotation = Quaternion.Euler(0f, 0f, -ResolvePlayerHeadingDegrees());
            if (minimapPlayerArrow != null)
            {
                minimapPlayerArrow.anchoredPosition = Vector2.zero;
                minimapPlayerArrow.localRotation = arrowRotation;
            }

            if (largeMapPlayerArrow != null)
            {
                Vector2 largeMapPosition = WorldToLargeMapPosition(ResolveMapBounds(), player.position);
                largeMapPlayerArrow.anchoredPosition = largeMapPosition;
                largeMapPlayerArrow.localRotation = arrowRotation;
            }
        }

        private float ResolvePlayerHeadingDegrees()
        {
            float heading = player.eulerAngles.y;
            if (gameplayCameraController != null && inputReader != null && inputReader.Current.IsMouseLooking)
            {
                heading = gameplayCameraController.transform.eulerAngles.y;
            }

            return heading + playerArrowHeadingOffsetDegrees;
        }

        private RectTransform CreateIcon(string objectName, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            Image image = MMOUiFactory.CreateImage(objectName, parent, color, false);
            image.sprite = sprite;
            image.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.sizeDelta = size;
            return image.rectTransform;
        }

        private RectTransform CreateMarkerIcon(string objectName, Transform parent, MMOMapMarkerData marker, Color color, bool minimap)
        {
            if (marker.IsQuestIndicator)
            {
                var glyph = MMOUiFactory.CreateText(objectName, parent, minimap ? 21 : 23, FontStyle.Bold, TextAnchor.MiddleCenter);
                glyph.text = marker.MarkerType == MMOMapMarkerType.QuestTurnIn ? "?" : "!";
                glyph.color = marker.Color;
                glyph.rectTransform.sizeDelta = new Vector2(15f, 20f);
                glyph.horizontalOverflow = HorizontalWrapMode.Overflow;
                glyph.verticalOverflow = VerticalWrapMode.Overflow;
                glyph.raycastTarget = true;
                var outline = glyph.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.10f, .045f, .01f, 1f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                return glyph.rectTransform;
            }

            if (marker.MarkerType == MMOMapMarkerType.Corpse)
            {
                return CreateIcon(objectName, parent, null, Color.clear, Vector2.one * (minimap ? MinimapCorpseSize : 30f));
            }

            if (marker.MarkerType == MMOMapMarkerType.PlayerCharacter)
            {
                return CreateIcon(objectName, parent, triangleSprite, color, minimap ? new Vector2(16f, 20f) : new Vector2(20f, 25f));
            }

            if (marker.MarkerType == MMOMapMarkerType.Resource)
            {
                var dot = CreateIcon(objectName, parent, circleSprite, color, Vector2.one * 10f);
                var outline = dot.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1, -1);
                outline.effectColor = new Color(.17f, .07f, .01f, .96f);
                return dot;
            }

            if (marker.MarkerType == MMOMapMarkerType.QuestCreatureArea)
                return CreateIcon(objectName, parent, diamondSprite, color, Vector2.one * (minimap ? 12f : 8f));

            return CreateIcon(objectName, parent, diamondSprite, color, minimap ? new Vector2(15f, 15f) : new Vector2(18f, 18f));
        }

        private static Quaternion ResolveMarkerRotation(MMOMapMarkerData marker)
        {
            return marker.MarkerType == MMOMapMarkerType.PlayerCharacter
                ? Quaternion.Euler(0f, 0f, -marker.HeadingDegrees)
                : Quaternion.identity;
        }

        private void ConfigurePlayerIndicator(RectTransform indicator, bool useLargeMapPosition)
        {
            if (indicator == null)
            {
                return;
            }

            MMOMapPlayerIndicator playerIndicator = indicator.GetComponent<MMOMapPlayerIndicator>();
            if (playerIndicator == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(playerIndicator);
            }
            else
            {
                DestroyImmediate(playerIndicator);
            }
        }

        private void ToggleLargeMap()
        {
            if (largeMapRoot != null)
            {
                if (largeMapRoot.gameObject.activeSelf)
                {
                    CloseLargeMap();
                }
                else
                {
                    OpenLargeMap();
                }
            }
        }

        private void OpenLargeMap()
        {
            if (largeMapRoot == null)
            {
                return;
            }

            largeMapRoot.gameObject.SetActive(true);
            EnsureMapCameras();
            RefreshMarkers(true);
            UpdateLiveMapState(true);
        }

        private void CloseLargeMap()
        {
            if (largeMapRoot == null)
            {
                return;
            }

            largeMapRoot.gameObject.SetActive(false);
        }

        private void ZoomIn()
        {
            minimapZoom = Mathf.Clamp(minimapZoom - MinimapZoomStep, MinimapMinZoom, MinimapMaxZoom);
            RefreshMarkers(true);
        }

        private void ZoomOut()
        {
            minimapZoom = Mathf.Clamp(minimapZoom + MinimapZoomStep, MinimapMinZoom, MinimapMaxZoom);
            RefreshMarkers(true);
        }

        private void OnQuestLogChanged(MMOQuestLog changedQuestLog)
        {
            RefreshMarkers(true);
        }

        private void OnZoneChanged(MMOZoneDefinition zone)
        {
            RefreshMarkers(true);
        }

        private void OnPlayersChanged()
        {
            RefreshMarkers(true);
        }

        private void OnSessionChanged()
        {
            RefreshMarkers(true);
        }

        private void ReleaseTextures()
        {
            ReleaseRenderTexture(ref minimapTexture);
            ReleaseRenderTexture(ref largeMapTexture);
        }

        private static void ReleaseRenderTexture(ref RenderTexture texture)
        {
            if (texture == null)
            {
                return;
            }

            texture.Release();
            if (Application.isPlaying)
            {
                Destroy(texture);
            }
            else
            {
                DestroyImmediate(texture);
            }

            texture = null;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private sealed class MapMarkerView
        {
            public MapMarkerView(MMOMapMarkerData marker, RectTransform icon, RectTransform area)
            {
                Marker = marker;
                Icon = icon;
                Area = area;
                if (marker.MarkerType == MMOMapMarkerType.Corpse)
                    CorpseSymbol = MMOHudStyle.Draw(icon, MMOHudGraphic.Shape.Tombstone);
            }

            public MMOHudGraphic CorpseSymbol { get; }
            private bool pointing;

            public void PointToBody(Vector2 local, bool clamped)
            {
                // Both map cameras are north-up. The clamped offset preserves the
                // bearing, independent of player facing, camera yaw and altitude.
                Icon.localRotation = clamped
                    ? Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, local))
                    : Quaternion.identity;
                if (pointing == clamped) return;
                pointing = clamped;
                CorpseSymbol.SetShape(clamped ? MMOHudGraphic.Shape.CorpseArrow : MMOHudGraphic.Shape.Tombstone);
            }

            public MMOMapMarkerData Marker { get; set; }
            public RectTransform Icon { get; }
            public RectTransform Area { get; }
            public MMOMapMarkerTooltipTrigger TooltipTrigger { get; set; }
        }

        private static Sprite CreateCircleSprite(int size, bool ring)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                name = ring ? "Generated UI Ring" : "Generated UI Circle",
                hideFlags = HideFlags.HideAndDontSave
            };

            float center = (size - 1) * 0.5f;
            float outer = center;
            float inner = ring ? center - size * 0.075f : 0f;
            Color clear = new(1f, 1f, 1f, 0f);
            Color solid = Color.white;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    bool visible = distance <= outer && distance >= inner;
                    texture.SetPixel(x, y, visible ? solid : clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateTriangleSprite(int size)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                name = "Generated UI Triangle",
                hideFlags = HideFlags.HideAndDontSave
            };

            Color clear = new(1f, 1f, 1f, 0f);
            for (int y = 0; y < size; y++)
            {
                float normalizedY = y / (float)(size - 1);
                float halfWidth = Mathf.Lerp(size * 0.08f, size * 0.42f, 1f - normalizedY);
                float center = (size - 1) * 0.5f;
                for (int x = 0; x < size; x++)
                {
                    bool visible = Mathf.Abs(x - center) <= halfWidth && normalizedY > 0.08f;
                    texture.SetPixel(x, y, visible ? Color.white : clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                name = "Generated UI Diamond",
                hideFlags = HideFlags.HideAndDontSave
            };

            float center = (size - 1) * 0.5f;
            float radius = size * 0.42f;
            Color clear = new(1f, 1f, 1f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Abs(x - center) + Mathf.Abs(y - center);
                    texture.SetPixel(x, y, distance <= radius ? Color.white : clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }

    public sealed class MMOMapMarkerTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Func<MMOMapMarkerData> markerProvider;

        public void Configure(Func<MMOMapMarkerData> newMarkerProvider)
        {
            markerProvider = newMarkerProvider;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (markerProvider == null)
            {
                return;
            }

            MMOGameTooltipPresenter.ShowContent(BuildTooltip(markerProvider.Invoke()), eventData.position, () => BuildTooltip(markerProvider.Invoke()));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            MMOGameTooltipPresenter.HideTooltip();
        }

        private void OnDisable()
        {
            MMOGameTooltipPresenter.HideTooltip();
        }

        private static MMOTooltipContent BuildTooltip(MMOMapMarkerData marker)
        {
            string title = string.IsNullOrWhiteSpace(marker.Label) ? FormatMarkerTitle(marker.MarkerType) : marker.Label;
            MMOTooltipContent content = new(title, marker.Color);
            if (!string.IsNullOrWhiteSpace(marker.Detail))
            {
                string detailPrefix = marker.IsQuestIndicator || marker.MarkerType is MMOMapMarkerType.PlayerCharacter or MMOMapMarkerType.Resource or MMOMapMarkerType.Corpse ? string.Empty : "Quest: ";
                content.Add($"{detailPrefix}{marker.Detail}", 11, FontStyle.Bold, new Color(1f, 0.86f, 0.35f, 1f));
            }

            content.Add(FormatMarkerType(marker.MarkerType), 11, FontStyle.Normal, new Color(0.86f, 0.82f, 0.72f, 1f));
            return content;
        }

        private static string FormatMarkerTitle(MMOMapMarkerType markerType)
        {
            return markerType == MMOMapMarkerType.PlayerCharacter ? "Player" : "Quest Objective";
        }

        private static string FormatMarkerType(MMOMapMarkerType markerType)
        {
            return markerType switch
            {
                MMOMapMarkerType.Corpse => "Your body",
                MMOMapMarkerType.Resource => "Gathering node",
                MMOMapMarkerType.PlayerCharacter => "Player",
                MMOMapMarkerType.QuestAvailable => "Available quest",
                MMOMapMarkerType.QuestTurnIn => "Ready to turn in",
                MMOMapMarkerType.QuestNpc => "Speak objective",
                MMOMapMarkerType.QuestCreatureArea => "Creature objective",
                MMOMapMarkerType.QuestWorldObject => "World object objective",
                MMOMapMarkerType.QuestArea => "Objective location",
                _ => "Quest objective"
            };
        }
    }
}
