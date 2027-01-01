using System.Reflection;
using NUnit.Framework;
using RPGClone.UI;
using RPGClone.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOMinimapAreaTests
    {
        private static MMOZoneDefinition Highlands => AssetDatabase.LoadAssetAtPath<MMOZoneDefinition>(
            "Assets/Experimental_ClassicInspiredWorld/Highlands zone.asset");

        [TestCase(2070, 445, "Oathfire")]
        [TestCase(2049, 455, "Oathfire Trade District")]
        [TestCase(1736, 449, "Rune Foothills")]
        [TestCase(1851, 788, "Ash Cut")]
        [TestCase(1450, 1001, "Pass Marker")]
        [TestCase(2540, 720, "Hide Hollow")]
        [TestCase(1060, 1120, "Redwater")]
        [TestCase(468, 955, "Cinderhook Hollow")]
        [TestCase(360, 1320, "The Furnace")]
        [TestCase(1650, 1920, "Fossil Track")]
        [TestCase(1668, 1848, "Orchard Steppe")]
        [TestCase(2180, 2432, "Mill Road")]
        [TestCase(372, 2574, "The Breach")]
        [TestCase(289, 2664, "The Breach")]
        [TestCase(601, 2429, "Broken Barricade")]
        [TestCase(570, 2427, "Breach Flats")]
        [TestCase(1960, 2310, "Sailwatch")]
        [TestCase(2345, 2360, "North Mills")]
        [TestCase(1320, 2700, "War Vault")]
        [TestCase(1820, 2880, "North Gate")]
        public void AreaFollowsMapCoordinatesRegardlessOfElevation(int x, int z, string expected)
        {
            Assert.AreEqual(expected, Highlands.AreaNameAt(new Vector3(x, 0, z)));
            Assert.AreEqual(expected, Highlands.AreaNameAt(new Vector3(x, 500, z)));
        }

        [Test]
        public void AreaNamesStayInsideTheirOwnZone()
        {
            var highlands = Highlands;
            var other = ScriptableObject.CreateInstance<MMOZoneDefinition>();
            try
            {
                other.Configure("other", "Other", highlands.WorldBounds);
                Assert.IsEmpty(other.AreaNameAt(new Vector3(2070, 0, 445)));
                Assert.IsEmpty(highlands.AreaNameAt(new Vector3(-1, 0, 445)));
                for (int x = 0; x <= 3072; x += 64)
                    for (int z = 0; z <= 3072; z += 64)
                        Assert.IsNotEmpty(highlands.AreaNameAt(new Vector3(x, 0, z)));
            }
            finally { Object.DestroyImmediate(other); }
        }

        [Test]
        public void QuestIconsStayOnWorldMapAndOnlyAppearInsideCircularMinimap()
        {
            var root = new GameObject("Map", typeof(RectTransform));
            try
            {
                var player = MMOUiFactory.CreateRect("Player", root.transform);
                var map = root.AddComponent<MMOMapHudPresenter>();
                map.Configure(null, player, null);
                var mini = MMOUiFactory.CreateRect("Minimap", root.transform);
                var large = MMOUiFactory.CreateRect("World map", root.transform);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                void Bind(string name, object value) => typeof(MMOMapHudPresenter).GetField(name, flags).SetValue(map, value);
                void Invoke(string name, params object[] args) => typeof(MMOMapHudPresenter).GetMethod(name, flags).Invoke(map, args);
                Bind("minimapMarkerLayer", mini);
                Bind("largeMapMarkerLayer", large);
                Bind("minimapZoom", 72f);
                var position = new Vector3(55, 200, 55);
                foreach (var type in new[] { MMOMapMarkerType.QuestAvailable, MMOMapMarkerType.QuestTurnIn })
                {
                    var marker = new MMOMapMarkerData(type.ToString(), "Chief", "Report", position, 0, type, Color.yellow, false);
                    Invoke("AddMinimapMarker", marker);
                    Invoke("AddLargeMapMarker", marker);
                }

                void Check(bool visible)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        string symbol = i == 0 ? "!" : "?";
                        Assert.AreEqual(visible, mini.GetChild(i).gameObject.activeSelf);
                        Assert.True(large.GetChild(i).gameObject.activeSelf);
                        Assert.AreEqual(symbol, mini.GetChild(i).GetComponent<Text>().text);
                        Assert.AreEqual(symbol, large.GetChild(i).GetComponent<Text>().text);
                    }
                }
                Check(false); // Inside the camera square, outside the circle, even on creation.
                Invoke("UpdateMarkerPositions");
                Check(false);
                Bind("minimapZoom", 108f);
                Invoke("UpdateMarkerPositions");
                Check(true);
                Assert.AreNotEqual(mini.GetChild(0).position, mini.GetChild(1).position);
                Assert.AreNotEqual(large.GetChild(0).position, large.GetChild(1).position);
                player.position = new Vector3(-100, 0, 0);
                Invoke("UpdateMarkerPositions");
                Check(false);
                // Walk across the NPC and through the old arrow exclusion radius.
                // Both symbols must move exactly with the map, including at center.
                Invoke("AddMinimapMarker", new MMOMapMarkerData("other", "Scout", "Visit", position + Vector3.forward * 3,
                    0, MMOMapMarkerType.QuestAvailable, Color.yellow, false));
                for (int x = -26; x <= 26; x++)
                {
                    player.position = position + Vector3.right * x;
                    Invoke("UpdateMarkerPositions");
                    Check(true);
                    var offer = ((RectTransform)mini.GetChild(0)).anchoredPosition;
                    var ready = ((RectTransform)mini.GetChild(1)).anchoredPosition;
                    var expected = Vector2.left * (x * 95f / 108f);
                    Assert.Less(Vector2.Distance(expected, (offer + ready) * .5f), .001f);
                    Assert.Less(Vector2.Distance(Vector2.right * 14f, ready - offer), .001f);
                    var scout = ((RectTransform)mini.GetChild(2)).anchoredPosition;
                    Assert.Less(Vector2.Distance(expected + Vector2.up * (3 * 95f / 108f), scout), .001f);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void MovingWithinZoneUpdatesOnlyMinimapSubtitleAndClearsItWhenPlayerLeaves()
        {
            var root = new GameObject("Map", typeof(RectTransform));
            try
            {
                var player = MMOUiFactory.CreateRect("Player", root.transform);
                player.position = new Vector3(2070, 50, 445);
                var service = root.AddComponent<MMOZoneService>();
                service.Configure(player, new[] { Highlands });
                int changes = 0;
                service.ZoneChanged += _ => changes++;
                var map = root.AddComponent<MMOMapHudPresenter>();
                map.Configure(service, player, null);
                var mini = MMOUiFactory.CreateRect("Minimap", root.transform);
                Text Label(string name) => MMOUiFactory.CreateText(name, mini, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
                var zone = Label("Zone");
                var area = Label("Area");
                var large = Label("World map");
                const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
                void Bind(string name, object value) => typeof(MMOMapHudPresenter).GetField(name, instance).SetValue(map, value);
                void Refresh() => typeof(MMOMapHudPresenter).GetMethod("UpdateZoneLabels", instance).Invoke(map, null);
                var style = typeof(MMOMapHudPresenter).Assembly.GetType("RPGClone.UI.MMOHudStyle");
                var plaque = (RectTransform)style.GetMethod("MinimapLabels", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { mini, zone, area });
                Bind("minimapZoneText", zone);
                Bind("minimapAreaText", area);
                Bind("minimapPlaque", plaque);
                Bind("largeMapZoneText", large);
                Refresh();
                Assert.AreEqual("Oathfire", area.text);
                player.position = new Vector3(2049, 50, 455);
                typeof(MMOZoneService).GetMethod("RefreshCurrentZone", instance).Invoke(service, new object[] { false });
                Refresh();
                Assert.AreEqual(0, changes);
                Assert.AreEqual("Razorcrag Highlands", zone.text);
                Assert.AreEqual(zone.text, large.text);
                Assert.AreEqual("Oathfire Trade District", area.text);
                Assert.LessOrEqual(area.rectTransform.anchoredPosition.y,
                    zone.rectTransform.anchoredPosition.y - zone.rectTransform.rect.height);
                Assert.LessOrEqual(area.preferredWidth, area.rectTransform.rect.width);
                Assert.LessOrEqual(area.preferredHeight, area.rectTransform.rect.height);
                Assert.LessOrEqual(12 - plaque.anchoredPosition.y + plaque.rect.height, 270);
                service.SetPlayer(null);
                Refresh();
                Assert.IsEmpty(area.text);
                Assert.AreEqual(plaque.rect.height, zone.rectTransform.rect.height);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
