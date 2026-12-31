using System.Collections.Generic;
using UnityEngine;
using Stop = RPGClone.Characters.MMOPatrolRoute.Stop;

namespace RPGClone.Characters
{
    public static partial class MMOHighlandPatrols
    {
        public sealed class Walker
        {
            public readonly byte Id;
            public readonly string Name, Title, Greeting, HairColor, Chest, Hands, Legs, Feet;
            public readonly MMOPatrolRoute Route;
            public readonly double StartSeconds;

            public Walker(byte id, string name, string title, string greeting, string color,
                string chest, string hands, string legs, string feet, MMOPatrolRoute route, double startSeconds = 0)
            {
                Id = id;
                Name = name;
                Title = title;
                Greeting = greeting;
                HairColor = color;
                Chest = chest;
                Hands = hands;
                Legs = legs;
                Feet = feet;
                Route = route;
                StartSeconds = startSeconds;
            }
        }

        public static Walker[] Create()
        {
            var walkers = new List<Walker>(SouthernRoutes());
            walkers.AddRange(SailwatchRoutes());
            return walkers.ToArray();
        }

        private static Walker[] SouthernRoutes() => new Walker[]
        {
            // Oathfire. Roka's post, north barricade and Torak's corner.
            new(1, "Brakka", "Oathfire Guard", "Quiet past the barricade today. I can hear the smith from the far end of my rounds.",
                "hair_raven_black", "bogiron_hauberk", "bogiron_gauntlets", "bogiron_legguards", "bogiron_warboots",
                new MMOPatrolRoute(1.42f,
                    new(2075.3f, 473, 32, 2076, 475), new(2073, 477), new(2074, 486, 19, 2071, 501),
                    new(2067, 486), new(2066, 476), new(2064, 465), new(2055, 464, 25, 2053, 465),
                    new(2061, 460), new(2070, 462)), 14),
            // Torga's cart, Grakka's stall, the huntmaster and the seer.
            new(2, "Suli", "Cook's Apprentice", "I asked for a haunch and they sent a whole boar. Have you seen the size of my pot?",
                "hair_copper", "heatherwind_tunic", "heatherwind_handwraps", "heatherwind_breeches", "heatherwind_slippers",
                new MMOPatrolRoute(1.28f,
                    new(2081.8f, 444.7f, 23, 2084, 445), new(2074, 448), new(2073, 455),
                    new(2075.9f, 456.7f, 39, 2078, 454), new(2070, 458), new(2063, 457),
                    new(2059, 454), new(2060, 449), new(2057.6f, 446.7f, 29, 2056, 448), new(2062, 445),
                    new(2065, 441, 17, 2063, 441), new(2073, 442)), 25),
            // Redwater. Kanruk, the western approach and the fire.
            new(3, "Ormak", "Redwater Guard", "I check the western trail twice before I report to Kanruk. Once for tracks, once for stragglers.",
                "hair_soft_black", "breakwater_hauberk", "breakwater_gauntlets", "breakwater_legguards", "breakwater_sabatons",
                new MMOPatrolRoute(1.39f,
                    new(1044.7f, 1105, 34, 1044, 1103), new(1051, 1105), new(1053, 1103),
                    new(1054, 1112), new(1046, 1114), new(1041, 1120),
                    new(1025, 1118, 19, 1005, 1116), new(1033, 1122), new(1036.6f, 1124.7f, 29, 1035, 1126),
                    new(1045, 1125), new(1055, 1122), new(1054, 1112), new(1053, 1103), new(1051, 1105)), 21),
            // From the well to Dren, then south to Izra.
            new(4, "Vela", "Water Carrier", "The well runs cold even at midday. Fill your flask before you go over the pass.",
                "hair_chestnut", "reedbank_jerkin", "reedbank_gloves", "reedbank_leggings", "reedbank_treads",
                new MMOPatrolRoute(1.31f,
                    new(1069, 1122, 23, 1069, 1125), new(1068, 1116), new(1069, 1111.6f, 31, 1071, 1112),
                    new(1067, 1106), new(1064, 1098, 27, 1064, 1096), new(1059, 1107),
                    new(1061, 1119), new(1063, 1126, 12, 1050, 1130)), 32),
            new(5, "Kesh", "Road Courier", "Letters for the watch, then a long walk home. I know every bend between here and Oathfire.",
                "hair_dark_brown", "duskhide_jerkin", "duskhide_gloves", "duskhide_leggings", "duskhide_treads",
                Road(1.44f, .85f), 92),
            new(6, "Tovan", "Traveling Tanner", "I trade hides for salt in Redwater. The walk back is easier on my shoulders.",
                "hair_silver_gray", "wolfpelt_vest", "wolfpelt_grips", "wolfpelt_leggings", "wolfpelt_treads",
                Road(1.35f, -.85f), 1190),
            // Short errands away from the main market lanes.
            new(7, "Darra", "Dyer", "Dust in the dye again. I should have carried the water first.",
                "hair_honey_brown", "threadbare_cloth_tunic", "threadbare_cloth_gloves", "threadbare_cloth_pants", "threadbare_cloth_shoes",
                new MMOPatrolRoute(1.23f,
                    new(2056, 439, 24, 2056, 436), new(2052, 438), new(2052, 432),
                    new(2057, 429, 18, 2053, 424), new(2062, 427, 42, 2061, 425),
                    new(2063, 434), new(2061, 439)), 38),
            new(8, "Jorr", "Forge Hand", "Throk says I can have my own hammer when I stop losing his.",
                "hair_auburn", "ashguard_vest_leather", "razorcrag_grips_leather", "valley_watch_leggings_leather", "wolfpelt_treads",
                new MMOPatrolRoute(1.32f,
                    new(1032, 1102.5f, 38, 1030, 1101), new(1037, 1103), new(1040, 1107, 27, 1042, 1109),
                    new(1037, 1103), new(1034, 1103, 20, 1033, 1110)), 8),
            // Beyond the north barricade and along the meadows.
            new(9, "Gorun", "Picket Guard", "The meadow looks empty from the gate. Look again when the grass moves.",
                "hair_silver_gray", "ashguard_vest_mail", "bogiron_gauntlets", "valley_watch_leggings_mail", "bogiron_warboots",
                new MMOPatrolRoute(1.4f,
                    new(2065, 481, 15, 2058, 484), new(2065, 496), new(2073, 508), new(2087, 514),
                    new(2096, 516, 32, 2110, 532), new(2087, 509), new(2076, 503),
                    new(2076, 490, 22, 2087, 488), new(2076, 484), new(2073, 482)), 42),
            new(10, "Tala", "Hide Gatherer", "Take the trail by the grass. The boar tracks are easier to see there.",
                "hair_ash_blonde", "wolfpelt_vest", "duskhide_gloves", "reedbank_leggings", "wolfpelt_treads",
                OutAndBack(1.3f, new(2103, 521, 16, 2108, 510), new(2122, 528), new(2140, 530),
                    new(2156, 529), new(2172, 524, 21, 2174, 540), new(2188, 515), new(2204, 505),
                    new(2220, 495, 37, 2235, 493)), 11),
            new(11, "Runi", "Stone Cutter", "I mark the best stone at dawn. By noon every crack looks like a vein of silver.",
                "hair_dark_brown", "reedbank_jerkin", "wolfpelt_grips", "duskhide_leggings", "duskhide_treads",
                OutAndBack(1.34f, new(2021, 448, 24, 2033, 453), new(2002, 439), new(1987, 428),
                    new(1972, 417), new(1956, 409, 18, 1949, 395), new(1938, 405), new(1920, 405),
                    new(1901, 408, 37, 1883, 415)), 60),
            // Redwater's north pass, canyon trail and east watch.
            new(12, "Korra", "Pass Warden", "I count the wagons going north. My brother counts them coming back.",
                "hair_golden_blonde", "scaleguard_hauberk", "scalehunter_grips", "scaleguard_legguards", "scalehunter_treads",
                OutAndBack(1.41f, new(1054, 1130, 32, 1050, 1130), new(1051, 1136), new(1046, 1154),
                    new(1036, 1169), new(1031, 1186, 18, 1010, 1190), new(1029, 1204),
                    new(1029, 1222, 25, 1032, 1241)), 70),
            new(13, "Brek", "Canyon Guide", "Keep the canyon wall on your left until you see the fork. Then take a good long look at the sky.",
                "hair_raven_black", "duskhide_jerkin", "duskhide_gloves", "wolfpelt_leggings", "reedbank_treads",
                OutAndBack(1.38f, new(1023, 1114, 23, 1018, 1097), new(1006, 1112), new(988, 1111),
                    new(970, 1110, 15, 964, 1125), new(952, 1109), new(934, 1110), new(916, 1112),
                    new(898, 1115, 38, 885, 1122)), 133),
            new(14, "Sarna", "Redwater Lookout", "You can see the dust of an incoming caravan well before you hear the wheels.",
                "hair_chestnut", "bogiron_hauberk", "scalehunter_grips", "scaleguard_legguards", "bogiron_warboots",
                OutAndBack(1.37f,
                    new(1075, 1125, 18, 1069, 1125), new(1084, 1121),
                    new(1099, 1117), new(1107, 1115, 35, 1128, 1101)), 27),
            new(15, "Mevi", "Herb Seller", "The sweetest leaves grow just over the rise. They keep well if you pack them in damp cloth.",
                "hair_auburn", "cinderweave_robe", "cinderweave_handwraps", "cinderweave_trousers", "cinderweave_sandals",
                OutAndBack(1.26f, new(2066, 523, 25, 2051, 532), new(2063, 535), new(2058, 552),
                    new(2052, 569), new(2045, 585, 21, 2035, 578), new(2037, 602), new(2029, 618),
                    new(2020, 635, 31, 2014, 645)), 61)
        };

        private static MMOPatrolRoute OutAndBack(float speed, params Stop[] stops)
        {
            List<Stop> path = new(stops);
            for (int i = stops.Length - 2; i > 0; --i) path.Add(stops[i]);
            return new MMOPatrolRoute(speed, path.ToArray());
        }

        private static MMOPatrolRoute Road(float speed, float lane)
        {
            // Centreline from the terrain's graded Oathfire–Redwater road, at ~18 m intervals.
            Vector2[] bends =
            {
                new(2071.2f, 481.2f), new(2070.6f, 499.1f), new(2068.6f, 516.8f), new(2065.1f, 534.3f),
                new(2060.2f, 551.5f), new(2054.2f, 568.6f), new(2047.2f, 585.6f), new(2039.3f, 602.4f),
                new(2030.7f, 619.1f), new(2021.4f, 635.5f), new(2011.3f, 651.4f), new(2000.4f, 666.6f),
                new(1988.7f, 681f), new(1976.1f, 694.3f), new(1962.6f, 706.4f), new(1948.1f, 717.1f),
                new(1932.7f, 726.2f), new(1916.3f, 733.4f), new(1898.9f, 738.9f), new(1880.8f, 742.8f),
                new(1862.1f, 745.6f), new(1843.1f, 747.6f), new(1823.9f, 749.1f), new(1804.9f, 750.6f),
                new(1786.3f, 752.4f), new(1768.2f, 754.8f), new(1750.9f, 758.2f), new(1734.6f, 762.9f),
                new(1719.5f, 769.4f), new(1705.8f, 778f), new(1693.6f, 788.7f), new(1682.7f, 801.3f),
                new(1672.6f, 815.5f), new(1663.2f, 831f), new(1654.1f, 847.4f), new(1645f, 864.3f),
                new(1635.7f, 881.6f), new(1625.8f, 898.7f), new(1615f, 915.6f), new(1603.5f, 931.8f),
                new(1591.1f, 947.3f), new(1578.1f, 961.8f), new(1564.3f, 975.2f), new(1549.8f, 987.2f),
                new(1534.7f, 997.7f), new(1519.1f, 1006.4f), new(1503f, 1013.1f), new(1486.3f, 1017.7f),
                new(1469.2f, 1020f), new(1451.8f, 1019.9f), new(1434f, 1017.8f), new(1416f, 1014.1f),
                new(1397.9f, 1009.3f), new(1379.6f, 1003.8f), new(1361.4f, 998.1f), new(1343.2f, 992.7f),
                new(1325.2f, 988.1f), new(1307.5f, 984.6f), new(1290f, 982.8f), new(1272.9f, 983f),
                new(1256.3f, 985.9f), new(1240.2f, 991.5f), new(1224.7f, 999.6f), new(1209.8f, 1009.8f),
                new(1195.5f, 1021.8f), new(1181.8f, 1035.1f), new(1168.9f, 1049.4f), new(1156.6f, 1064.3f),
                new(1144.8f, 1079.2f), new(1132.6f, 1092.9f), new(1119.4f, 1104.4f), new(1104.3f, 1112.4f),
                new(1087.2f, 1116.9f),
            };
            List<Stop> path = new() { new(2074, 452 + lane, 38, 2076, 453), new(2071 + lane, 462) };
            for (int i = 0; i < bends.Length; ++i)
            {
                Vector2 tangent = (bends[Mathf.Min(i + 1, bends.Length - 1)] - bends[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 point = bends[i] + lane * new Vector2(tangent.y, -tangent.x);
                path.Add(new Stop(point.x, point.y));
            }
            path.Add(new Stop(1076, 1117 + lane));
            path.Add(new Stop(1071 + lane, 1114.2f, 41, 1071, 1112));
            return OutAndBack(speed, path.ToArray());
        }
    }
}
