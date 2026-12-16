"""Run from project root. Writes only transient rasters and placement records under Library, plus the route ledger."""
from pathlib import Path
import numpy as np, math, random, csv
from scipy.ndimage import distance_transform_edt as edt, zoom, gaussian_filter
from scipy.interpolate import CubicSpline
out=Path('Library/ClassicStudy');out.mkdir(parents=True,exist_ok=True)
here=Path(__file__).resolve().parent.parent
rng=np.random.default_rng(5631)
random.seed(583)
N=2049; D=1.5
Z,X=np.mgrid[:N,:N].astype('f')*D
def noise(k):
    a=rng.normal(0,1,(k,k)).astype('f')
    return zoom(a,N/k,order=3)
def ramp(t):
    t=np.clip(t,0,1);return t*t*(3-2*t)
def dist(x,z):return np.hypot(X-x,Z-z)
def sample(a,x,z):return float(a[round(z/D),round(x/D)])
def spline(pts):
    p=np.array(pts);t=np.r_[0,np.linalg.norm(np.diff(p,axis=0),axis=1).cumsum()]
    return CubicSpline(t,p,bc_type='natural')(np.linspace(0,t[-1],int(t[-1]*2)))
def mask(lines):
    a=np.ones_like(X,dtype=bool)
    for line in lines:
        x,z=np.rint(line.T/D).astype(int);a[z,x]=False
    return (edt(a)*D).astype('f')
A=(2070,445);B=(1060,1120);C=(1960,2310)
wolf=(2540,720);ash=(360,1320);command=(1320,2700)
routes={}
def path(name,*p):routes[name]=spline(p)
path('01 Hearth to Korga',A,(2070,506),(2040,601),(1920,732),(1710,775),(1625,900),(1470,1020),(1260,985),(1160,1060),(1110,1110),B)
path('02 Korga to Forward Watch',B,(1030,1190),(1045,1360),(892,1510),(930,1700),(1150,1765),(1260,1895),(1450,1950),(1640,2090),(1810,2130),(1920,2240),C)
path('03 Watch to the breach',C,(1865,2345),(1700,2325),(1580,2400),(1450,2540),(1320,2560),(1140,2610),(930,2490),(770,2495),(590,2430),(435,2510))
path('04 Shard walk',A,(2025,450),(1960,410),(1870,421),(1800,480))
path('05 Hide meadows',(2070,506),(2150,530),(2260,475),(2370,490))
path('06 Raider spur',(1920,732),(1880,655),(1790,600),(1680,560))
path('07 Wolf run',(2070,506),(2180,620),(2240,740),(2400,711),wolf)
path('08 Canyon road',B,(935,1110),(810,1160),(710,1250),(590,1230),(472,1317),ash)
path('09 Tusk circuit',(935,1110),(835,1000),(710,930),(600,1010),(590,1230))
path('10 Supply trail',(1045,1360),(1160,1410),(1280,1490),(1330,1630),(1260,1705),(1150,1765))
path('11 First wave',(892,1510),(730,1550),(675,1660),(750,1780),(930,1700))
path('12 Mill road',C,(2040,2330),(2170,2280),(2260,2180),(2430,2170),(2530,2300),(2440,2490),(2240,2510),(2110,2410),(2040,2330))
path('13 Ledger cut',(1320,2560),(1316,2610),command)
path('14 North gate',C,(1950,2410),(1880,2570),(1940,2690),(1820,2880))
path('15 Fossil track',(1640,2090),(1650,1910),(1780,1820),(1970,1820),(2100,1660),(2240,1620))
path('16 Old pack trail',(2240,740),(2250,890),(2130,1050),(2140,1190),(2260,1340),(2240,1620))
path('17 Redoubt cut',(1580,2400),(1480,2290),(1310,2240),(1160,2350),(1140,2610))
path('18 Cairn staircase',(1800,480),(1740,510),(1680,560))
path('19 Orchard gate',(2430,2170),(2580,2010),(2750,1950),(2900,2010))
path('20 Dry fall',(750,1780),(590,1880),(475,2010),(590,2220),(590,2430))
path('21 Quarry descent',(472,1317),(490,1460),(610,1510),(730,1550))
r=list(routes.values()); trunk=mask(r[:3]);trail=mask(r[3:]);road=np.minimum(trunk,trail)
n1,n2,n3,n4,n5,n6=[noise(k) for k in (10,27,65,135,340,770)]
# Linked scarps interrupt long views. Trails are graded into the shoulders, with broad passes at the saddles.
H=54+9*n1+6*n2+2.7*n3+1.1*n4+.32*n5+.08*n6+54*ramp((Z-1450)/870)+28*ramp((X-2160)/540)
edge=np.minimum.reduce([X,Z,3072-X,3072-Z])
ridge=165*ramp((300-edge+n2*24+n3*12)/225)
for width,h,pts in [
 (224,180,[(1320,150),(1420,530),(1490,745),(1830,970),(2030,1190),(1860,1400),(1510,1450)]),
 (155,126,[(1620,270),(1920,215),(2200,222),(2450,300),(2690,510),(2690,870),(2490,1130)]),
 (114,94,[(2100,920),(1940,980),(1890,1190)]),
 (190,157,[(280,660),(565,700),(880,610),(1150,730),(1270,590)]),
 (125,112,[(325,1080),(360,1190),(288,1390),(360,1660),(250,1960)]),
 (125,121,[(700,1360),(610,1400),(550,1650),(410,1740)]),
 (143,97,[(1170,1200),(1360,1200),(1500,1400),(1510,1690),(1690,1710)]),
 (150,142,[(805,1950),(1060,2030),(1210,2140),(1390,2110)]),
 (183,167,[(1670,2690),(1510,2820),(1250,2830),(960,2800),(610,2700)]),
 (186,136,[(2090,2800),(2210,2740),(2480,2720),(2710,2630),(2770,2300)]),
 (144,130,[(1860,1530),(1720,1390),(1470,1400)]),
 (170,173,[(2420,1190),(2590,1470),(2500,1770),(2300,1930),(2140,2000)]),
 (110,96,[(980,2270),(860,2150),(785,2160)])]:
    d=mask([spline(pts)])+n3*10+n4*4+n5*1.5
    v=h*(.48*ramp(1-d/width)+.52*ramp((.55-d/width)*3.7))
    ridge=np.maximum(ridge,v)
H+=ridge*np.clip(1+.19*n2+.08*n3+.035*n4, .58,1.48)*ramp((road-12)/136)
H+=2.5*n4*ramp((ridge-10)/55)*ramp(road/65)
def smooth(a,k):return gaussian_filter(a,k)
H+=(smooth(H,12)-H)*ramp((28-road)/25)
# Chambers, camp terraces, way stations and defended sight lines
sites=[(A,61),(B,70),(C,92),((710,1250),36),((1790,600),42),((1680,560),40),((1880,655),31),((730,1550),32),((675,1660),41),((1450,2540),43),((1580,2400),45),((1140,2610),42),((1320,2560),38),((1310,2240),39),((590,2430),38),((435,2510),46),((1970,1820),40),((2240,1620),42),((475,2010),30),((1625,900),30),((1260,985),24),((930,1700),28),((1450,1950),28),((1810,2130),29),((1800,480),22),((2370,490),22)]
mills=[(2164,2260),(2430,2193),(2455,2506),(2227,2530)]
sites+=[(p,23) for p in mills]
caves=[(wolf,270,4.5,'01 Hide hollow'),(ash,90,5.3,'02 Furnace'),(command,180,5,'03 War vault')]
sites+=[(p,58) for p,*_ in caves]
wear=np.zeros_like(H)
for (x,z),rad in sites:
    d=dist(x,z)
    H+=(sample(H,x,z)-H)*ramp((rad*1.65-d)/(rad*.65))
    wear=np.maximum(wear,ramp((rad*.94-d+n4*4+n5*2)/(rad*.51)))
H=np.clip(H,4,395)
# Round abrupt terrace transitions on the traveled strip while retaining level building pads.
def grade(H,road,wear):
    r=ramp((17-road)/9)*(1-ramp((wear-.32)/.52))
    for _ in range(4):
        softened=smooth(H,6)
        H+=r*(softened-H)
    return H
pads=np.zeros_like(H)
for (x,z),rad in sites:pads=np.maximum(pads,ramp((rad*1.25-dist(x,z))/(rad*.48)))
H=grade(H,road,pads)
slope=np.hypot(*np.gradient(H,D))
records=[];ex=[];trees=[];rocks=[];spawns=[]
def put(group,key,x,z,yaw=0,size=1,y=0,rad=2):
    records.append((group,key,round(x,2),round(z,2),round(yaw,2),round(size,3),round(y,3)))
    if rad:ex.append((x,z,rad))
def prop(g,p,*items):
    for i,x,z,*a in items:put(g,str(i),p[0]+x,p[1]+z,*a)
def actor(g,name,p,yaw=0,dy=0):put(g,'@'+name,*p,yaw,1,dy,4)
def npc(region,p,*people):
    for name,x,z,yaw in people:
        actor('04 People/'+region,('Quest Giver - ' if '-' not in name else '')+name,(p[0]+x,p[1]+z),yaw)
def quest(name,ps,y):
    for j,p in enumerate(ps): actor('05 Objectives/'+name,name+' '+str(j+1),p,0,y)
a='02 Settlements/01 Oathfire'; b='02 Settlements/02 Redwater'; c='02 Settlements/03 Sailwatch'
# A north-facing introduction, sheltered by the arms of a split fossil.
prop(a,A,(11,-19,11,100,1.48),(11,13,9,-95,1.42),(25,-7,8,15),(30,-12,5,65),(18,9,4),(31,8,9),(35,10,-4,55),(27,13,-5,8),(27,15,-4,-14),(18,14,-2),(34,-14,-9,38),(24,-11,-8),(11,-17,-21,12,1.25),(33,22,-16,-18,.85),(10,-12,39,18,1.35),(10,12,38,-13,1.35),(31,-7,35),(31,7,35),(21,30,19,-37,1.85),(22,24,29,29,1.3),(23,35,5,154,1.1))
for x in [-29,-23,-17,17,23,29]:prop(a,A,(19,x,43,-5 if x>0 else 6,1.32))
npc('Oathfire',A,('Scout',6,8,-123),('Seer',-7,-4,100),('Vendor - Quartermaster',10,13,-85),('Trainer - Warrior',17,-13,-40))
quest('Valley Rune Shard',[(1930,402),(1890,416),(1854,435),(1806,476)],.35)
quest('Damaged Fence Post',[(2034,493),(2039,494),(2044,495),(2096,495),(2101,494)],.67)
prop(a+'/Outer line',A,(19,-34,49,0,.95),(19,-29,50,0,.95),(19,29,50,8,1),(35,31,54,65),(27,29,55))
prop(b,B,(10,22,29,219,2.45),(11,-29,22,135,1.48),(11,19,-15,-35,1.6),(11,-12,-27,24,1.45),(28,-27,-10,75,1.25),(33,-22,-4,84,.8),(18,-22,-11),(35,-18,-11,160),(27,-14,-16),(27,-12,-15),(31,11,21),(31,15,17),(34,9,5,10,1.22),(24,6,3),(25,-10,10),(30,-17,16,60),(18,13,-11),(27,15,-10,23),(10,44,7,-18,1.7),(10,-42,-23,32,1.4),(22,-4,37,20,1.8),(21,10,47,60,1.5))
npc('Redwater',B,('Warchief',11,16,-154),('Beastwarden',-17,10,125),('Huntmaster',-12,15,160),('Trainer - Shaman',-4,28,170),('Vendor - Blacksmith',-19,-6,85))
prop(b+'/Scout blind',(710,1250),(11,4,13,-10),(27,-1,10),(24,-3,10),(31,0,14),(10,-11,15,5),(19,-16,6,50),(19,-18,10,50))
npc('Canyon',(710,1250),('Canyon Scout',0,7,170))
quest('Smoldering Vent',[(577,1243),(493,1284),(423,1328)],.14)
# The watch has an older orc perimeter and a newer mill quarter.
prop(c,C,(17,-39,40,138,1.6),(11,-19,61,165,1.66),(14,39,-33,-51,1.35),(17,44,35,211,1.28),(14,17,57,238,1.24),(11,-24,17,142,1.55),(11,29,-4,-75,1.5),(29,9,-9,26,1.35),(28,-44,-7,95,1.4),(33,-36,-12,93),(31,-35,-5),(35,30,22,120),(27,27,22),(18,27,24),(18,26,26),(27,24,25,16),(25,-12,15),(34,19,27,85),(24,18,24),(30,22,1,72),(18,-18,14),(27,-19,12),(10,-54,-31,27,1.8),(10,-21,-54,31,1.8),(10,68,15,75,1.6),(10,61,44,70,1.6),(10,-24,79,0,1.4))
for j in range(7):
    prop(c,C,(32,67-j*4.3,-7-j*5,40,1.25),(19,-65+j*4,-32-j*3,34,1.22),(19,-22+j*5,-63,0,1.21))
npc('Sailwatch',C,('Millwright',24,19,-125),('Outrider',-14,21,145),('Shieldguard',-30,-9,78),('Vendor - Tailor',21,-3,-70),('Vendor - Huntsman',-20,9,130),('Trainer - Mage',17,42,-175))
for j,p in enumerate(mills):
    yaw=[0,174,225,147][j];g=c+'/Sail '+str(j+1)
    prop(g,p,(12,0,0,yaw,1.55),(27,9,1,32),(18,11,2),(35,10,-3,70),(32,-9,-3),(32,-9,2))
quest('Windmill Repair Line',[(x+6,z-3) for x,z in mills[:3]]+[(2235,2523)],.12)
# A convoy comes apart in stages on the road to the north.
def stop(title,p,*items):prop('07 Waysides/'+title,p,*items)
stop('Last water',(1625,900),(34,14,2),(24,13,4),(10,17,-8,60,1.2),(27,17,2),(35,16,5,28))
stop('Wheel lost',(1260,985),(35,2,-9,42),(27,6,-9,18),(18,8,-8),(18,9,-6))
stop('Abandoned watch',(930,1700),(10,-12,12,32,1.65),(19,-12,5,26),(19,-17,7,26),(31,-8,10),(27,-9,12),(22,-21,1,0,1.2))
stop('Ransacked convoy',(1450,1950),(35,-2,-12,144),(27,2,-14,76),(27,6,-18,-13),(18,7,-16),(18,11,-19),(22,1,-19,57),(19,-8,-13,64))
stop('The relief post',(1810,2130),(10,-15,12,30,1.6),(11,-6,19,15,1.2),(31,-8,15),(25,-2,13),(27,-4,16),(18,-6,15))
stop('The oath',(1800,480),(21,0,-11,50,1.5),(22,-3,-3,125),(20,12,-13,145))
stop('Bleached giant',(2240,1620),(22,-9,12,80,2.4),(21,14,10,14,2.7),(23,31,4,94,2.1),(20,51,-5,97,2))
stop('The great kill',(1970,1820),(21,2,16,5,2.4),(23,-22,11,95,1.6),(25,14,12),(30,19,8,-40,1.4))
stop('Ogre pens',(475,2010),(20,18,-3,64),(30,15,-10,33),(25,14,4,11,1.4),(21,23,10,61,1.6))
stop('Final picket',(435,2510),(21,-15,13,55,1.5),(22,-21,3,16,1.4),(23,9,15,120),(10,22,-25,62,1.3),(31,21,-20),(11,-17,-13,72,1.7),(28,-26,-4,90,1.5))
stop('Broken barricade',(590,2430),(19,-5,10,22),(19,8,12,153),(19,13,13,-24),(10,15,-17,36),(27,16,-11),(27,18,-10))
def camp(p,title,yaw,big=False):
    g='06 Territories/'+title
    def at(i,x,z,ang=0,s=1):
        t=math.radians(yaw)
        put(g,str(i),p[0]+x*math.cos(t)+z*math.sin(t),p[1]+z*math.cos(t)-x*math.sin(t),ang+yaw,s,0,6 if i in [10,11,21] else 2.2)
    at(11,6,17,22,1.3);at(25,2,11);at(30,10,11,60);at(27,-2,16,4);at(18,-4,17);at(31,-1,14);at(19,15,6,17,1.4);at(19,21,4,17,1.4)
    if big:
        at(10,-18,15,-27,1.6);at(22,-12,10,30);at(11,-9,24,-16,1.45);at(33,-14,22,-66,.8);at(27,-5,20);at(27,-6,18,40);at(31,-10,20);at(19,-20,7,-28,1.3);at(19,-25,4,-28,1.3)
for p,n,yaw,large in [((1880,655),'Hide thieves',-125,False),((1790,600),'Bone market',160,True),((1680,560),'Raider gate',-30,True),((730,1550),'Western probes',65,False),((675,1660),'Spear line',-75,True),((1580,2400),'First orders',45,True),((1450,2540),'Banner hill',19,False),((1140,2610),'Horn sentries',0,True),((1310,2240),'Hidden line',180,True),((1320,2560),'Ledger guards',195,False)]:camp(p,n,yaw,large)
quest('Bristleback Battle Plans',[(1586,2406),(1458,2546),(1312,2551),(1135,2623),(1306,2227)],.11)
actor('05 Objectives/Ledger','Bristleback Command Cache',(1320,2706),180,.24)
for p,yaw,s,name in caves:
    put('03 Hollows/'+name,'13',*p,yaw,s,0,35)
    t=math.radians(yaw)
    for side in [-1,1]:
        for k in range(3):
            f=(6-k*5)*s;w=side*(5.4+k*.5)*s
            rocks.append((p[0]+w*math.cos(t)+f*math.sin(t),p[1]-w*math.sin(t)+f*math.cos(t),s*(2.1+k*.54),s*(4+k*1.65),yaw+side*9))
stop('Den bones',wolf,(22,-51,-10,-72),(23,-63,-15,33),(20,-50,14))
stop('Ash altar',ash,(28,59,13,72),(22,56,-15,92,1.3),(31,55,9),(31,56,6),(25,19,-6))
stop('Inside orders',command,(19,13,-55,20,1.4),(19,-15,-55,-20,1.4),(31,-10,-52),(10,21,-61,12,1.45),(27,-5,-20),(18,-4,-17),(31,-4,4),(27,-2,6),(27,3,7),(25,4,-10))
# Density follows wooded drainage basins. Individual crowns are held off the track.
woods=np.zeros_like(H)
for x,z,rx,rz in [(1880,390,165,86),(2270,606,192,98),(2440,806,162,149),(1990,695,92,127),(2150,1110,157,222),(2190,1390,120,200),(1160,975,185,101),(850,901,142,135),(653,967,111,91),(1180,1385,188,185),(1340,1590,131,129),(955,1690,123,109),(1570,1910,175,110),(1920,2110,175,140),(2300,2350,303,137),(2480,2470,161,174),(2700,2070,150,126),(1950,2580,123,115),(1530,2270,170,88),(685,2210,117,240),(700,2500,151,122),(570,1820,138,129),(1920,1750,220,117),(1390,880,110,110)]:
    woods=np.maximum(woods,ramp(1.34-((X-x)/rx)**2-((Z-z)/rz)**2))
woods=np.clip(woods+.19*n3+.11*n4,0,1)
def clear(x,z,rad,items):return all((x-u)**2+(z-v)**2>(rad+w)**2 for u,v,w in items)
# Break up ridge profiles with stepped sandstone stacks and matching talus.
for x,z,sz,h in [(2004,541,14,28),(2021,558,9,19),(2126,544,11,18),(1860,811,24,68),(1834,810,17,45),(1642,817,18,47),(1570,913,17,49),(1136,1154,16,38),(790,1192,14,35),(542,1296,15,43),(549,1155,27,71),(773,1620,18,48),(1110,1715,15,35),(1490,2016,26,75),(1512,2012,13,61),(1865,2378,18,41),(2013,2220,19,47),(1258,2534,17,50),(1184,2670,22,70),(555,2480,19,50),(1820,2870,21,47),(2890,2060,24,68)]:
    if sample(road,x,z)>sz+6:rocks.append((x,z,sz,h,random.randrange(360)))
for x,z,sz,h,yaw in rocks:ex.append((x,z,sz*1.28))
for _ in range(6200):
    x,z=rng.uniform(120,2952,2);d=sample(road,x,z);sl=sample(slope,x,z)
    if d<17 or d>355 or sl<.27 or sl>1.8 or sample(wear,x,z)>.1:continue
    sz=random.uniform(4,min(24,d*.56));h=sz*random.uniform(1.05,2.9)
    if clear(x,z,sz*1.2,ex):
        rocks.append((x,z,sz,h,random.randrange(360)));ex.append((x,z,sz*1.2))
    if len(rocks)>320:break
for x,z,sz,h,yaw in rocks:put('08 Stone/Buttes','rock',x,z,yaw,sz,h,0)
for i in range(3400):
    x,z=rng.uniform(180,2890,2);d=sample(road,x,z);sz=random.uniform(1.1,5.5)
    if d>135 or d<sz+7 or sample(slope,x,z)>.75 or sample(wear,x,z)>.25 or not clear(x,z,sz*1.2,ex):continue
    put('08 Stone/Scree','rock',x,z,random.randrange(360),sz,sz*random.uniform(.56,1.5),sz*1.16)
# Final home positions are keyed by the original serial order, including dummies.
for row in (here/'Review/Encounters.tsv').read_text().splitlines():
    group,key,x,z,yaw,scale,offset=row.split('\t')
    spawns.append((float(x),float(z),key[1:]))
    put(group,key,float(x),float(z),float(yaw),1,0,5)
# Full-size trees from the same layout used by the Unity scene pass.
treeMask=np.zeros_like(H)
for row in (here/'Review/ScenicTrees.tsv').read_text().splitlines():
    group,model,x,z,yaw,scale,dy=row.split('\t')
    assert model in ('36','37','38') and float(scale)==1
    x,z=float(x),float(z)
    trees.append((x,z,model));treeMask[round(z/D),round(x/D)]=1
    put(group,model,x,z,float(yaw),1,0,0)
roots=smooth(treeMask,3)*56
meadow=np.clip(.16+.7*woods+.14*n2+.14*n4+.08*n5+.03*n6-.7*roots,0,1)
stone=ramp((slope-.25+.08*n4+.05*n5)/.68)
stone=np.maximum(stone,.67*ramp((320-dist(414,1300))/205))
stone=np.maximum(stone,.45*ramp((280-dist(1320,2700))/180))
dirt=ramp((np.maximum(6.4-trunk,3.6-trail)+.66*n5+.42*n6)/3.2)
dirt=np.maximum(dirt,wear*np.clip(.63+.14*n5+.09*n6,.21,.94))
def save(name,a):a.astype('f').tofile(out/name)
save('height',H/400)
def pixels(a):return (a[1:,1:]+a[1:,:-1]+a[:-1,1:]+a[:-1,:-1])/4
save('paint',np.stack([pixels(v) for v in [meadow*(1-dirt)*(1-stone),(1-meadow)*(1-dirt)*(1-stone),stone*(1-dirt),dirt]],axis=2))
density=ramp((road-5)/6)*ramp((.56-slope)/.32)*(1-wear)*(1-stone)*np.clip(.11+meadow*.73+.25*n5+.2*n6,0,1)
for i in range(7):
    prob=pixels(density)*(.34 if i<4 else .068)*np.clip(.7+noise(174)[:-1,:-1]*.85,0,1.7)
    ((rng.random(prob.shape)<prob)*(2 if i<4 else 1)).astype('uint8').tofile(out/('grass'+str(i)))
with (out/'places.tsv').open('w') as f:
    for row in records:print(*row,sep='\t',file=f)
with (here/'Routes.csv').open('w',newline='') as f,(out/'roads.tsv').open('w') as data:
    w=csv.writer(f);w.writerow(['Route','Metres','Seconds at 7.25','Peak grade degrees over 6m'])
    for n,p in routes.items():
        q=p[::12];ys=np.array([sample(H,*a) for a in q]);d=np.linalg.norm(np.diff(q,axis=0),axis=1)
        length=np.linalg.norm(np.diff(p,axis=0),axis=1).sum()
        w.writerow([n,round(length),round(length/7.25),round(np.degrees(np.arctan(np.max(abs(np.diff(ys))/d))),1)])
        for x,z in q[::3]:print(n,round(x,1),round(z,1),sep='\t',file=data)
np.savez(out/'chart',h=H,wood=woods,road=road,stone=stone,meadow=meadow)
print('Trees',len(trees),'actors',len(spawns),'placements',len(records),'range',H.min(),H.max())


