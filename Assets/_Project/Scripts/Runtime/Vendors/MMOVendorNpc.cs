using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.UI;
using RPGClone.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RPGClone.Vendors
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOStandardNpcIdentity))]
    public sealed class MMOVendorNpc : MonoBehaviour
    {
        [SerializeField] private string vendorId = "vendor";
        [SerializeField] private string displayNameOverride;
        [SerializeField] private string title = "General Goods Merchant";
        [SerializeField] private List<MMOVendorStockEntry> stock = new();
        [SerializeField] private bool buysTrash = true;
        [SerializeField, Min(1f)] private float interactionDistance = 5f;
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField] private bool snapToGroundOnStart = true;

        private MMOCharacterIdentity identity;
        private MMOStandardNpcIdentity standardIdentity;
        private MMONpcInteractionFacing interactionFacing;

        public string VendorId => string.IsNullOrWhiteSpace(vendorId) ? name : vendorId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayNameOverride) ? name : displayNameOverride;
        public string Title => string.IsNullOrWhiteSpace(title) ? "General Goods Merchant" : title;
        public IReadOnlyList<MMOVendorStockEntry> Stock => stock;
        public bool BuysTrash => buysTrash;
        public float InteractionDistance => interactionDistance;

        private void Awake()
        {
            placedAtCourt = TryPlaceAtCourt();
            ApplyGeneralGoodsStock();
            EnsureIdentity();
            RegisterInteractionFacing();
        }

        private void ApplyGeneralGoodsStock()
        {
            if (VendorId != "quartermaster_grakka") return;
            stock.RemoveAll(entry => entry == null || !entry.Item || entry.Item.IsEquipment);
            AddSupply("highland_sage", 5, 10);
            AddSupply("rock_salt", 5, 10);
            AddSupply("skinning_knife", 1, 82);
            AddSupply("hearthtwig_wand", 1, 10);
            AddSupply("coarse_thread", 1, 2);
        }

        private void AddSupply(string id, int quantity, int price)
        {
            var item = MMOItemCatalog.FindLoadedById(id);
            if (item && !stock.Exists(entry => entry.Item == item))
                stock.Add(new MMOVendorStockEntry(item, quantity, price));
        }

        private bool placedAtCourt;

        private bool TryPlaceAtCourt()
        {
            var site = MMOPatrolWorld.VendorSite(VendorId);
            if (site == default || gameObject.scene.name != "Experimental_ClassicInspiredWorld") return false;
            var ground = Terrain.activeTerrain;
            if (!ground) return false;
            MMOPatrolWorld.PlaceTradeNpc(transform, ground, site);
            return true;
        }

        private void Start()
        {
            // Terrain can register after this vendor's Awake.
            if (placedAtCourt || TryPlaceAtCourt()) return;
            if (snapToGroundOnStart)
            {
                MMOGroundingUtility.SnapTransformToGround(transform, GetComponent<Collider>());
            }
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.wasPressedThisFrame || RPGClone.UI.MMOEnchantTarget.BlocksClick)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 pointerPosition = mouse.position.ReadValue();
            if (IsPointerOverThisVendor(pointerPosition))
            {
                Interact(pointerPosition);
            }
        }

        public void Configure(string newVendorId, string newDisplayName, IEnumerable<MMOVendorStockEntry> newStock, bool newBuysTrash)
        {
            Configure(newVendorId, newDisplayName, "General Goods Merchant", newStock, newBuysTrash);
        }

        public void Configure(string newVendorId, string newDisplayName, string newTitle, IEnumerable<MMOVendorStockEntry> newStock, bool newBuysTrash)
        {
            vendorId = newVendorId;
            displayNameOverride = newDisplayName;
            title = string.IsNullOrWhiteSpace(newTitle) ? "General Goods Merchant" : newTitle;
            stock = newStock != null ? new List<MMOVendorStockEntry>(newStock) : new List<MMOVendorStockEntry>();
            placedAtCourt = TryPlaceAtCourt();
            ApplyGeneralGoodsStock();
            buysTrash = newBuysTrash;
            EnsureIdentity();
            RegisterInteractionFacing();
        }

        private void EnsureIdentity()
        {
            if (standardIdentity == null)
            {
                standardIdentity = GetComponent<MMOStandardNpcIdentity>();
                if (standardIdentity == null)
                {
                    standardIdentity = gameObject.AddComponent<MMOStandardNpcIdentity>();
                }
            }

            standardIdentity.Configure(standardIdentity.Profile, DisplayName, Title, MMONpcIdentityRole.Vendor, false);
            identity = standardIdentity.Identity;
        }

        public bool TryBuy(MMOVendorStockEntry entry, MMOInventoryContainer inventory, MMOCurrencyWallet wallet)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(inventory))
                return entry != null && RPGClone.Multiplayer.MMORealmCommands.Send("vendor.buy", VendorId, stock.IndexOf(entry));
            if (entry == null || !entry.IsValid || inventory == null || wallet == null)
            {
                return false;
            }

            var purchase = entry.Item.AsVendorPurchase();
            if (wallet.Copper < entry.PriceCopper || !inventory.CanAddItem(purchase, entry.Quantity))
            {
                return false;
            }

            if (!wallet.TrySpendCopper(entry.PriceCopper))
            {
                return false;
            }

            bool added = inventory.TryAddItem(purchase, entry.Quantity, out int remaining) && remaining <= 0;
            if (!added)
            {
                // A failed purchase restores the balance without earning money.
                wallet.SetCopper(wallet.Copper + entry.PriceCopper);
            }

            return added;
        }

        public int SellTrash(MMOInventoryContainer inventory, MMOCurrencyWallet wallet)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(inventory))
            {
                RPGClone.Multiplayer.MMORealmCommands.Send("vendor.trash", VendorId);
                return 0;
            }
            if (!buysTrash || inventory == null || wallet == null)
            {
                return 0;
            }

            int earnedCopper = 0;
            for (int i = 0; i < inventory.Slots.Count; i++)
            {
                MMOItemStack stack = inventory.Slots[i];
                if (stack == null || stack.IsEmpty || stack.Item.ItemType != MMOItemType.Trash || stack.Item.VendorValueCopper <= 0)
                {
                    continue;
                }

                earnedCopper += stack.Item.VendorValueCopper * stack.Quantity;
                inventory.SetSlot(i, null, 0);
            }

            if (earnedCopper > 0)
            {
                wallet.AddCopper(earnedCopper);
            }

            return earnedCopper;
        }

        public bool TrySellInventorySlot(MMOInventoryContainer inventory, MMOCurrencyWallet wallet, int slotIndex, out int earnedCopper, out string itemName)
        {
            earnedCopper = 0;
            itemName = string.Empty;
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(inventory))
                return RPGClone.Multiplayer.MMORealmCommands.Send("vendor.sell", VendorId, slotIndex);
            if (inventory == null || wallet == null)
            {
                return false;
            }

            MMOItemStack stack = inventory.GetSlot(slotIndex);
            if (stack == null || stack.IsEmpty || stack.Item.VendorValueCopper <= 0)
            {
                return false;
            }

            earnedCopper = stack.Item.VendorValueCopper * stack.Quantity;
            itemName = stack.Item.DisplayName;
            inventory.SetSlot(slotIndex, null, 0);
            wallet.AddCopper(earnedCopper);
            return true;
        }

        private void Interact(Vector2 screenPosition)
        {
            if (!MMOInteractionContext.TryCreateForLocalPlayer(out MMOInteractionContext context))
            {
                return;
            }

            interactionFacing.FaceInteractor(
                MMONpcInteractionFacing.VendorInteractionKey(VendorId),
                context.ActorTransform,
                MMOGameplaySessionService.LocalPlayer.CharacterId);
            MMOVendorPresenter.Open(
                this,
                context.Inventory,
                context.Wallet,
                screenPosition);
        }

        private void RegisterInteractionFacing()
        {
            interactionFacing = MMONpcInteractionFacing.GetOrAdd(gameObject);
            interactionFacing.RegisterInteractionKey(
                MMONpcInteractionFacing.VendorInteractionKey(VendorId),
                interactionDistance);
        }

        private bool IsPointerOverThisVendor(Vector2 pointerPosition)
        {
            Camera camera = MMOGameplaySessionService.LocalPlayer.MainCamera;
            if (camera == null)
            {
                return false;
            }

            Ray ray = camera.ScreenPointToRay(pointerPosition);
            if (!Targeting.MMOTargetSelectionController.RaycastUnit(ray, out RaycastHit hit, 250f, interactionMask)
                || hit.collider == null
                || hit.collider.GetComponentInParent<MMOVendorNpc>() != this)
            {
                return false;
            }

            Transform playerTransform = MMOGameplaySessionService.LocalPlayer.PlayerTransform;
            Vector3 interactorPosition = playerTransform != null ? playerTransform.position : camera.transform.position;
            return Vector3.Distance(interactorPosition, transform.position) <= interactionDistance;
        }
    }
}
