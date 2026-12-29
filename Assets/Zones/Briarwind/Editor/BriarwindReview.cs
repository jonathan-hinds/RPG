using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Briarwind.EditorTools
{
    // Scene view bookmarks only. No runtime components or changes to the game camera.
    internal static class BriarwindReview
    {
        private const string Root = "Assets/Zones/Briarwind/";
        private const string ScenePath = Root + "Scenes/Briarwind - Coast Study.unity";
        private const string Menu = "Tools/Briarwind/";

        [MenuItem(Menu + "1   North passage")]
        private static void Pass() => Look(220, 236, 4, -12, 2);

        [MenuItem(Menu + "2   Valley fork")]
        private static void Valley() => Look(167, 389, 8, 115, 4);

        [MenuItem(Menu + "3   Three crowns")]
        private static void Trees() => Look(197, 320, 7, 116, -16);

        [MenuItem(Menu + "4   Heather and sedge")]
        private static void GroundCover() => Look(214, 371, 2.1f, 134, 10);

        [MenuItem(Menu + "5   Golden hollow")]
        private static void Hollow() => Look(224, 324, 2.3f, 94, 0);

        [MenuItem(Menu + "6   Cliff road")]
        private static void Descent() => Look(496, 427, 11, 122, 19);

        [MenuItem(Menu + "7   Shingle beach")]
        private static void Beach() => Look(585, 335, 3.2f, 6, 5);

        [MenuItem(Menu + "8   Heather hillside")]
        private static void Heather() => Look(383.12f, 363.85f, 2.8f, 304, 8);

        private static bool InStudy()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                SceneManager.GetActiveScene().path == ScenePath)
                return true;

            Debug.Log("Open Briarwind - Coast Study in Edit Mode to use the Briarwind tools.");
            return false;
        }

        private static void Look(float x, float z, float height, float yaw, float pitch)
        {
            if (!InStudy()) return;

            var view = EditorWindow.GetWindow<SceneView>();
            var position = new Vector3(x, height, z);
            var data = Tile(x < 512 ? "Uplands" : "Strand");
            position.y += data.GetInterpolatedHeight((x < 512 ? x : x - 512) / data.size.x, z / data.size.z);
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            view.sceneLighting = true;
            view.drawGizmos = false;
            view.sceneViewState.showFog = true;
            view.orthographic = false;
            view.LookAtDirect(position + rotation * Vector3.forward * 15, rotation, 7.5f);
            view.Repaint();
        }

        private static TerrainData Tile(string name) =>
            AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "Terrain/" + name + ".asset");

        // Highland.shader samples a fixed 3072-unit world square. Pack the two smaller
        // terrain control maps into the southwest corner without stretching the road.
        [MenuItem(Menu + "Refresh terrain paint", false, 100)]
        private static void RefreshPaint()
        {
            if (!InStudy()) return;

            const int resolution = 2048;
            const float step = 3072f / resolution;
            const string path = Root + "Terrain/Textures/Paint.png";
            var pixels = new Color32[resolution * resolution];
            foreach (string name in new[] { "Uplands", "Strand" })
            {
                var terrain = Tile(name);
                if (terrain.alphamapLayers != 4)
                    throw new InvalidDataException("The Highland shader expects four layers on " + name);

                int width = terrain.alphamapWidth;
                int height = terrain.alphamapHeight;
                var weights = terrain.GetAlphamaps(0, 0, width, height);
                float offset = name == "Uplands" ? 0 : 512;
                for (int z = 0; z < terrain.size.z / step; z++)
                for (int x = 0; x < (offset + terrain.size.x) / step; x++)
                {
                    float localX = (x + .5f) * step - offset;
                    if (localX < 0 || localX >= terrain.size.x) continue;
                    int u = (int)(localX * width / terrain.size.x);
                    int v = (int)((z + .5f) * step * height / terrain.size.z);
                    pixels[z * resolution + x] = new Color(weights[v,u,0], weights[v,u,1],
                        weights[v,u,2], weights[v,u,3]);
                }
            }

            var map = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            try
            {
                map.SetPixels32(pixels);
                map.Apply();
                File.WriteAllBytes(path, map.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                SceneView.RepaintAll();
            }
            finally
            {
                Object.DestroyImmediate(map);
            }
        }
    }
}
