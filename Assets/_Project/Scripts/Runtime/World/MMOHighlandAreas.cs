using UnityEngine;

namespace RPGClone.World
{
    internal static class MMOHighlandAreas
    {
        // X/Z in metres from the Razorcrag atlas (Docs/Razorcrag-Quest-Gaps.csv).
        // Approximate local footprints with ellipses. Smaller sites come before
        // their surrounding towns or hunting grounds so the first match wins.
        private static readonly (string name, float x, float z, float radiusX, float radiusZ)[] Sites =
        {
            ("Oathfire Trade District", 2049, 455, 17, 13),
            ("Oathfire Practice Yard", 2041, 426, 15, 10),
            ("Oathfire Graveyard", 2085, 498, 13, 10),
            ("Oathfire", 2070, 450, 77, 65),
            ("Oathfire Spring", 2114, 368, 92, 36),
            ("Rune Mill", 1818, 477, 27, 26),
            ("Meadow Mill", 2370, 483, 30, 28),
            ("Hide Meadows", 2269, 499, 155, 61),
            ("Copperstep Falls", 1579, 524, 69, 104),
            ("Raider Gate", 1678, 560, 48, 47),
            ("Bone Market", 1789, 592, 56, 49),
            ("Hide Thieves", 1873, 647, 54, 44),
            ("Ash Lookout", 1978, 715, 21, 21),
            ("Pass Mill", 1949, 701, 26, 26),
            ("Ash Cut", 1851, 788, 127, 46),
            ("High Mill", 2176, 757, 32, 29),
            ("East Watch", 2256, 727, 25, 19),
            ("Hide Hollow", 2530, 720, 61, 45),
            ("East Pickets", 2394, 708, 88, 77),
            ("Last Water", 1640, 901, 31, 32),
            ("The Pass", 1650, 832, 101, 95),
            ("Pass Marker", 1450, 1001, 22, 22),
            ("East Pass", 1480, 989, 181, 80),

            ("Redwater Graveyard", 1049, 1063, 14, 10),
            ("Redwater Caravan Yard", 1095, 1090, 16, 13),
            ("Redwater Cloth Market", 1079, 1105, 12, 10),
            ("Redwater", 1057, 1120, 87, 76),
            ("Reed Crossing", 917, 1181, 36, 27),
            ("Reedmere", 844, 1236, 72, 103),
            ("Old Blind", 704, 1264, 35, 32),
            ("Dry Wash", 648, 1123, 119, 63),
            ("Tusk Flats", 717, 951, 178, 102),
            ("Cinderhook Hollow", 468, 955, 85, 67),
            ("The Furnace", 390, 1320, 100, 66),
            ("Western Probes", 730, 1550, 44, 43),
            ("Spear Line", 675, 1660, 56, 51),
            ("Dry Falls Lookout", 784, 1761, 39, 38),
            ("Abandoned Watch", 917, 1708, 45, 40),
            ("Ogre Pens", 501, 2010, 17, 28),
            ("Dry Falls", 475, 2010, 83, 88),
            ("Supply Trail Wreck", 1160, 1398, 32, 30),
            ("Patrol Camp", 1281, 1599, 37, 35),
            ("Cloudbreak Falls", 1700, 1604, 117, 83),

            ("Ransacked Convoy", 1452, 1934, 48, 44),
            ("The Relief Post", 1803, 2145, 54, 48),
            ("The Great Kill", 1973, 1832, 51, 48),
            ("Bleached Giant", 2245, 1620, 66, 48),
            ("Bone Orchard", 2109, 1717, 145, 106),
            ("Sailwatch Market", 1958, 2330, 34, 16),
            ("Sailwatch", 1950, 2317, 125, 105),
            ("North Watch", 2082, 2502, 59, 61),
            ("North Gate", 1820, 2880, 79, 75),
            ("East Mill · Sail 1", 2164, 2260, 39, 39),
            ("Sail 2", 2430, 2193, 39, 39),
            ("Sail 3", 2455, 2506, 39, 39),
            ("Sail 4", 2227, 2530, 39, 39),
            ("Orchard", 2516, 2148, 60, 58),
            ("Orchard Gate", 2900, 2010, 68, 62),
            ("First Orders", 1580, 2400, 46, 45),
            ("Hidden Line", 1310, 2240, 56, 50),
            ("Banner Hill", 1450, 2540, 65, 60),
            ("War Vault", 1320, 2680, 66, 86),
            ("Horn Sentries", 1140, 2610, 58, 51),
            ("Broken Barricade", 601, 2429, 29, 35),
            ("The Breach", 399, 2501, 135, 116),
            ("The Breach", 367, 2612, 140, 126),
        };

        // Simplified road centre lines from the Highlands route survey.
        private static readonly (string name, float radius, Vector2[] points)[] Trails =
        {
            ("Rune Walk", 30, new Vector2[] { new(2070, 445), new(1987, 428), new(1901, 408), new(1823, 456), new(1810, 469) }),
            ("Wolf Run", 30, new Vector2[] { new(2070, 506), new(2139, 563), new(2190, 642), new(2227, 728), new(2298, 742) }),
            ("Supply Trail", 30, new Vector2[] { new(1045, 1360), new(1128, 1396), new(1208, 1434), new(1280, 1490), new(1329, 1574),
                new(1315, 1657), new(1243, 1716), new(1164, 1758) }),
            ("Old Pack Trail", 30, new Vector2[] { new(2240, 740), new(2257, 834), new(2237, 915), new(2177, 984), new(2126, 1059),
                new(2125, 1151), new(2169, 1232), new(2231, 1300), new(2273, 1372), new(2278, 1458),
                new(2260, 1552), new(2243, 1611) }),
            ("Fossil Track", 25, new Vector2[] { new(1640, 2090), new(1632, 1996), new(1650, 1910), new(1712, 1844), new(1803, 1818),
                new(1899, 1827), new(1979, 1815), new(2035, 1747), new(2090, 1669), new(2168, 1630),
                new(2224, 1622) }),
            ("Mill Road", 35, new Vector2[] { new(1960, 2310), new(2048, 2330), new(2135, 2306), new(2202, 2243), new(2263, 2178),
                new(2351, 2153), new(2443, 2177), new(2509, 2242), new(2532, 2330), new(2505, 2420),
                new(2440, 2490), new(2353, 2522), new(2260, 2517), new(2180, 2476), new(2114, 2414),
                new(2054, 2346), new(2042, 2333) }),
            ("Redoubt Cut", 30, new Vector2[] { new(1580, 2400), new(1523, 2330), new(1453, 2272), new(1366, 2240), new(1276, 2249),
                new(1198, 2300), new(1148, 2376), new(1130, 2462), new(1134, 2555), new(1138, 2593) }),
        };

        internal static string Resolve(float x, float z)
        {
            foreach (var site in Sites)
            {
                float dx = (x - site.x) / site.radiusX;
                float dz = (z - site.z) / site.radiusZ;
                if (dx * dx + dz * dz <= 1f) return site.name;
            }

            Vector2 point = new(x, z);
            foreach (var trail in Trails)
            {
                for (int i = 1; i < trail.points.Length; i++)
                {
                    Vector2 start = trail.points[i - 1];
                    Vector2 segment = trail.points[i] - start;
                    float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
                    if ((point - (start + t * segment)).sqrMagnitude <= trail.radius * trail.radius)
                        return trail.name;
                }
            }

            // Open country follows the Highlands wildlife territory divisions.
            if (x > 1520 && z < 886)
            {
                if (z < 565) return x > 2050 ? "South Meadows" : "Rune Foothills";
                return x < 2000 ? "Ash Slopes" : "East Den";
            }
            if (z < 640) return "Southern Basin";
            if (z < 1180) return x > 1220 ? "Pass Country" : "Tusk Plains";
            if (z < 1740) return x < 950 ? "Furnace Scrub" : x < 1650 ? "Redwater Range" : "Long Return";
            if (x >= 2100 && x < 2580 && z >= 2180 && z < 2600) return "North Mills";
            if (z < 2220) return x < 1180 ? "Dry Falls Ridge" : x < 2300 ? "Orchard Steppe" : "Mill Country";
            return x < 950 ? "Breach Flats" : x < 1710 ? "Vault Ridges" : "North Watch";
        }
    }
}
