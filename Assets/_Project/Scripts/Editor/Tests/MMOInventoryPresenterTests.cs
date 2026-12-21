#if UNITY_EDITOR
using NUnit.Framework;
using RPGClone.Inventory;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOInventoryPresenterTests
    {
        private const string ItemPath = "Assets/_Project/Configs/Items/Brown_Leather_Satchel.asset";

        [TestCase(true)]
        [TestCase(false)]
        public void ReenabledBagWindow_RefreshesItemsGrantedWhileClosed(bool withIcon)
        {
            MMOItemDefinition item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<MMOItemDefinition>(ItemPath));
            GameObject inventoryObject = new("Inventory Test");
            GameObject panelObject = new("Inventory Panel Test", typeof(RectTransform));

            try
            {
                Assert.That(item.Icon, Is.Not.Null);
                if (!withIcon)
                {
                    using var copy = new SerializedObject(item);
                    copy.FindProperty("icon").objectReferenceValue = null;
                    copy.ApplyModifiedPropertiesWithoutUndo();
                }
                MMOInventoryContainer inventory = inventoryObject.AddComponent<MMOInventoryContainer>();
                MMOInventoryPresenter presenter = panelObject.AddComponent<MMOInventoryPresenter>();
                presenter.Configure(inventory);
                panelObject.SetActive(false);

                Assert.That(inventory.TryAddItem(item, 1, out int remaining), Is.True);
                Assert.That(remaining, Is.Zero);

                panelObject.SetActive(true);

                Transform centerTextTransform = panelObject.transform.Find(
                    "Slots/Inventory Slot 1/Slot Visual Layers/Center Text");
                Assert.That(centerTextTransform, Is.Not.Null);
                var slot = panelObject.transform.Find("Slots/Inventory Slot 1").GetComponent<MMOSlotView>();
                Assert.That(slot.Icon, Is.EqualTo(item.Icon));
                Assert.That(centerTextTransform.gameObject.activeSelf, Is.EqualTo(!withIcon));
                Assert.That(
                    centerTextTransform.GetComponent<Text>().text,
                    Is.EqualTo(withIcon ? string.Empty : MMOItemIconView.GetFallbackLabel(item)));
            }
            finally
            {
                Object.DestroyImmediate(panelObject);
                Object.DestroyImmediate(inventoryObject);
                Object.DestroyImmediate(item);
            }
        }
    }
}
#endif
