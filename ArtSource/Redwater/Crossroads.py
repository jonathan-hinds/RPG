"""Run from the project root with numpy and scipy, then use Redwater/Import ground.
One linear control tile, west to east, south to north. Units are world metres.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import zoom
from scipy.spatial import cKDTree

rng = np.random.default_rng(1120)
size = 2048
origin = (964, 1024)
scale = size / 192
z, x = (np.indices((size, size), dtype='f') + .5) / scale
x += origin[0]
z += origin[1]


def noise(n):
    return zoom(rng.uniform(-1, 1, (n, n)).astype('f'), size / n, order=1)


def fade(t):
    t = np.clip(t, 0, 1)
    return t*t*(3-2*t)


def strokes(*lines):
    # Union of signed distances to polylines. Restrict work to each stroke.
    result = np.full_like(x, 100)
    for width, *coords in lines:
        for a, b, c, d in zip(coords[::2], coords[1::2], coords[2::2], coords[3::2]):
            def span(u, v, start):
                return slice(max(0, int((min(u,v)-start-width-5)*scale)),
                             int((max(u,v)-start+width+5)*scale))
            sl = span(b,d,origin[1]), span(a,c,origin[0])
            dx, dz = c-a, d-b
            u, v = x[sl]-a, z[sl]-b
            t = np.clip((u*dx+v*dz)/max(.0001, dx*dx+dz*dz), 0, 1)
            np.minimum(result[sl], np.hypot(u-t*dx,v-t*dz)-width, out=result[sl])
    return result


# Let the wagon road swing wide at the smithy and narrow between the pickets.
road = (964,1109, 989,1111, 1008,1112.5, 1024,1115, 1041,1117, 1055,1119.6,
        1063,1120, 1086,1117, 1099,1114.5, 1107,1111.3, 1119,1104, 1133,1093, 1151,1073)
passage = (1053,1119, 1055,1124, 1051,1134, 1047,1144, 1045,1153, 1042,1160,
           1036,1170, 1030,1189)
delivery = (1113,1108, 1102,1105, 1095,1100, 1092,1094)
well = np.hypot(x-1069, z-1128)
rough = noise(56)+.52*noise(169)+.26*noise(433)+.15*noise(1536)
lane = strokes((3.88,*road), (3.15,*passage), (2.38,*delivery),
    (5.1,1043,1118,1057,1120,1066,1120), (3,1056,1124,1062,1129,1064,1138),
    (2.5,1061,1127,1068,1128,1077,1132,1085,1135), (2,1074,1120,1075,1129),
    (2.1,1069,1127,1068,1117,1069,1112,1064,1096,1064,1092),
    (2.3,1061,1117,1059,1109,1064,1097), (1.4,1075,1131,1080,1142),
    (2.1,1096,1115,1103,1121,1103,1135,1098,1135),
    (2,1070,1115,1078,1106,1089,1098,1087,1087), (2.3,1102,1104,1109,1096),
    (1.8,1077,1107,1086,1108,1098,1104),
    (2,1055,1119,1041,1111,1034,1105,1030,1100),
    (1.7,1053,1115,1055,1105,1044,1103), (1.3,1041,1110,1041,1103,1046,1098),
    (1.9,1022,1115,1029,1119,1030,1128,1025,1130),
    (2.58,1030,1129,1037,1127,1043,1127,1051,1122),
    (1.8,1042,1118,1038,1126,1040,1136), (1.55,1043,1135,1051,1132),
    (1.83,990,1110,992,1118,992,1120), (1.4,1012,1113,1012,1107),
    (1.4,1031,1164,1039,1162), (1.63,1107,1113,1107.4,1121))
lane = np.minimum(lane, well-4.1)
# The straight roads are wheel width plus clearance. Let the packed earth
# pinch in at the worn steps and the short walk to the lodge back door.
lane = np.minimum(lane, strokes((1.18,992,1136,992,1139,1000,1138,1006,1131,1004,1127),
    (1.42,1004,1127,1006,1124,1001,1117,993,1116), (1.15,1081,1136,1079,1141),
    (1.46,1102,1102,1105,1095,1109,1094), (1.24,1094,1097,1087,1092,1086,1088)))
tread = fade((1.13-lane+rough*.87)/2.66) * (.9+.09*rough)
# Wheel tracks converge at the forks and vanish where stone takes over.
ruts = np.zeros_like(x)
for route, strength in [(road,.34), (passage,.24), (delivery,.38)]:
    dist = strokes((1.18,*route))
    rut = fade(1.05-np.abs(dist+.13*rough+.15*np.sin(.54*x+.25*z))/.43)
    ruts = np.maximum(ruts, strength*rut*fade(.78+.48*noise(115)+.27*rough))

# Cut stone at the three public doors and in the drainage apron. Older patches
# remain where carts turn. Stagger the units and let whole stones disappear.
stone = strokes((2.6,1025,1129,1036,1128,1041,1126,1051,1121,1061,1120,1071,1119),
    (2.78,1055,1120,1060,1125,1063,1130,1063,1138),
    (2.22,1063,1130,1069,1128,1077,1132,1084,1135), (1.72,1076,1131,1075,1121),
    (1.58,1068,1124,1068,1116,1069,1112), (1.85,1064,1093,1064,1101),
    (1.47,1031,1100,1034,1106,1040,1110), (1.85,1046,1118,1055,1123,1050,1134),
    (1.82,992,1114,992,1119), (1.56,1108,1096,1107,1100),
    (1.65,1103,1130,1102,1135,1099,1135), (1.51,1086,1089,1088,1093),
    (1.48,1012,1106,1012,1111), (1.51,1029,1163,1035,1163),
    (1.5,1107.6,1121,1107,1116))
stone = np.minimum(stone+.31,well-4.17)
stone = np.minimum(stone,strokes((1.17,1003.5,1127.4,1006,1127.7),
    (1.25,992,1136,992,1138), (1.28,1078,1141,1079.5,1135)))
mask = stone < 2.2
# Keep the cobbles roughly a boot and a half long. Separate stream so
# refinements to the pavers never shift the surrounding soil.
stones = np.random.default_rng(1069)
j,i = np.indices((504,352))
points = np.column_stack(((962+.57*(i+.5*(j%2)+stones.uniform(-.14,.14,i.shape))).ravel(),
                          (1022+.405*(j+stones.uniform(-.13,.13,j.shape))).ravel()))
query = np.column_stack(((x+.019*noise(480)+.075*noise(49))[mask],
                         (z+.016*noise(377)+.088*noise(52))[mask]))
distance, ids = cKDTree(points).query(query, 2)
gap = distance[:,1]-distance[:,0]
shade = rng.random(len(points))[ids[:,0]]
light = (points[ids[:,1]]-points[ids[:,0]]) @ [.67,.74]
relief = .27+.55*fade((gap-.017)/.142)+.41*light*np.exp(-((gap-.105)/.06)**2)
loss = fade((.58-stone[mask]+.57*rough[mask]+1.48*(shade-.5))/1.17)
paving = np.zeros_like(x)
paving[mask] = loss * relief * (.69+.42*shade)

# Earth caught in the lee of masonry, timber footings and working equipment.
edges = []
for a,b,c,d in [(985,1120,997,1136),(997,1124,1004,1132),(1015,1125,1026.6,1140),(1058,1138,1074,1150),
                (1083,1124.5,1100,1145.5),(1020,1084,1046,1099.6),
                (1058,1076,1070,1093.6),(1079,1078,1090,1088),(1101,1085,1117,1097),
                (1006.5,1095,1014,1107),(1105,1120,1113,1132),(1020,1161,1032,1169)]:
    edges.append((.14,a,b,c,b,c,d,a,d,a,b))
for ab in [(1012,1144.5,1031,1144.5),(1054,1136,1054,1151),(1056,1153,1067,1153),
           (1076,1134,1076,1143),(1054,1079,1054,1095,1062,1096),(1067,1096,1075,1096),
           (1073,1077,1073,1092),(1096,1077,1096,1090),(1098,1080,1113,1080),
           (1120,1083,1120,1096),(1085,1123,1098,1123),(1015,1106,1026,1106),
           (1044,1107,1054,1107),(1076,1095,1089,1095),(1030,1153,1041,1154),
           (1095.7,1100.2,1096.8,1095.5),(1077.7,1140.1,1078.4,1141.7),
           (1059.25,1137.8,1063.75,1137.8),(1036,1134,1036,1138),
           (1036,1131,1038,1131.5),(1102,1099,1104,1099),(1081.6,1103.5,1082,1106.7)]:
    edges.append((.31,*ab))
for a,b,angle,s in [(1039,1135,169,.95),(1035.7,1108.2,0,.91),(1079,1105,-35,1)]:
    t = np.radians(angle)
    for u in (-4.58*s,4.58*s):
        for v in (-3.78*s,3.78*s):
            p,q = a+u*np.cos(t)+v*np.sin(t), b+v*np.cos(t)-u*np.sin(t)
            edges.append((.46,p,q,p,q))
for a,b,r in [(1069,1128,2),(1045,1131,1.5),(1097,1159,5),(1012,1155,4),(1006,1090,4),
              (1087,1106,1.18),(1092,1093,1.25),(1048,1101,1.12),(1029,1136,1.15),
              (1093,1090,1.65),(1082,1104,1.1),(1034,1107,1.22),(1036,1131,1.14)]:
    edges.append((r,a,b,a,b))
edge = strokes(*edges)
contact = .32*fade((.46-edge+.125*rough)/.76)+.195*fade((1.87-edge+.4*rough)/2.13)
spill = strokes((.28,1068,1128,1066.2,1126,1065.2,1125.1),(.35,1070,1128,1072,1129,1073,1128.6))
damp = .21*fade((4.2-well+.36*rough)/2.14)+.22*fade((.6-spill+.3*rough)/1.14)
ash = .36*fade((3.4-np.hypot(x-1045,z-1131)+.56*rough)/2.64)
dark = np.maximum(contact,ruts*(1-fade(paving*2))) + damp + ash + .068*fade(.4+rough)
border = np.minimum.reduce([x-968,1148-x,z-1056,1192-z])
coverage = fade((border+1.3*rough)/16)
data = np.stack([dark,tread,paving,coverage],axis=-1)
data[coverage==0] = 0
out = Path('Library/ClassicStudy/Redwater')
out.mkdir(parents=True,exist_ok=True)
(np.clip(data,0,1)*255+.5).astype('u1').tofile(out/'Crossroads.rgba')
