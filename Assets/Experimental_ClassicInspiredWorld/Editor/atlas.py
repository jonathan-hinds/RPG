"""Produce a relief map from sampled heights, centerlines and authored placements."""
from pathlib import Path
import numpy as np
import matplotlib as mpl
mpl.use('Agg')
import matplotlib.pyplot as plt,matplotlib.patheffects as pe
from matplotlib.colors import LinearSegmentedColormap
from scipy.ndimage import gaussian_filter
from collections import defaultdict
out=Path('Library/ClassicStudy');dest=Path(__file__).resolve().parent.parent/'Review'
dest.mkdir(exist_ok=True)
f=np.load(out/('chart2.npz' if (out/'chart2.npz').exists() else 'chart.npz'))
h=f['h'];veg=f['wood']
light=mpl.colors.LightSource(azdeg=305,altdeg=41)
colors=LinearSegmentedColormap.from_list('ridge',['#d29562','#c58950','#ac6443','#94513c','#643831','#432930'])
rgb=colors(np.clip((h-48)/250,0,1))[:,:,:3];m=np.clip(veg*.72,0,.84)[:,:,None]
rgb=rgb*(1-m)+m*np.array([.32,.41,.20])
rgb=.26*rgb+.74*light.shade_rgb(rgb,gaussian_filter(h,1.3),vert_exag=1.9,dx=1.5,dy=-1.5,blend_mode='overlay')
bg='#201c1b';ink='#fff1c9';gold='#f8c36b';dark='#301d1a'
fig=plt.figure(figsize=(16.4,12),facecolor=bg);ax=fig.add_axes([.022,.03,.688,.94]);ax.set_axis_off()
ax.imshow(rgb,origin='lower',extent=(0,3072,0,3072))
def line(x,z,**kw):ax.plot(x,z,solid_capstyle='round',**kw)
def label(x,z,s,sz,col=ink,**kw):
    ax.text(x,z,s,c=col,fontsize=sz,ha='center',va='center',path_effects=[pe.withStroke(linewidth=3.4,foreground=dark)],**kw)
roads=defaultdict(list);trees=[];enemies=[]
for row in (dest/'Centerlines.tsv').read_text().splitlines():
 n,x,z=row.split('\t');roads[n].append([float(x),float(z)])
for row in (dest/'Encounters.tsv').read_text().splitlines():
 group,k,x,z,*_=row.split('\t')
 if k.startswith('!') and 'Dummy' not in k:enemies.append((float(x),float(z)))
for row in (dest/'ScenicTrees.tsv').read_text().splitlines():
 group,k,x,z,*_=row.split('\t')
 trees.append((float(x),float(z)))
ax.scatter(*np.array(trees).T,s=9,c='#364328',alpha=.54,edgecolors='none')
ax.scatter(*np.array(enemies).T,s=9,c='#962e24',edgecolors='#ffcc8a',linewidth=.3)
for n,p in reversed(list(roads.items())):
 x,z=np.array(p).T;main=int(n[:2])<=3
 line(x,z,color='#46231a',lw=5.4 if main else 2.6,alpha=.85);line(x,z,color='#ffda78' if main else '#f5deaf',lw=3.1 if main else 1.35)
for code,x,z,title,dz in [('A',2070,445,'Oathfire',-99),('B',1060,1120,'Redwater',-104),('C',1960,2310,'Sailwatch',-116)]:
 ax.scatter(x,z,s=490,color=bg,edgecolor=gold,linewidth=2,zorder=5);ax.text(x,z,code,color=gold,ha='center',va='center',fontsize=13,weight='bold',zorder=6)
 label(x,z+dz,title,17,weight='bold',family='Georgia')
for idx,(x,z,name,dx,dz) in enumerate([(2540,720,'Hide Hollow',38,89),(360,1320,'The Furnace',25,92),(1320,2700,'War Vault',0,98),(1780,600,'Hide thieves',-119,-37),(710,1250,'Old blind',0,94),(740,930,'Tusk flats',-48,-84),(1280,1490,'Wolf run',170,-22),(676,1660,'Old picket',-140,74),(1970,1820,'Bone orchard',0,103),(2430,2193,'North mills',115,-85),(1310,2240,'Hidden line',0,-88),(435,2510,'The breach',0,97),(475,2010,'Dry falls',-93,62),(1820,2880,'North gate',20,81),(2900,2010,'Orchard gate',-108,-92),(1800,480,'Rune walk',-80,-94)]):
 ax.scatter(x,z,s=129 if idx<3 else 49,marker='^' if idx<3 else 'D',color='#2a211e',edgecolor=ink,linewidth=1.35,zorder=4)
 label(x+dx,z+dz,name,12 if idx<3 else 10,weight='bold')
label(2720,2890,'N',14,weight='bold');ax.annotate('',xy=(2720,2840),xytext=(2720,2690),arrowprops=dict(arrowstyle='-|>',lw=2,color=ink))
line([185,685],[165,165],lw=3,color=ink)
for x in [185,435,685]:line([x,x],[150,180],lw=2,color=ink)
label(435,239,'500 m',11,weight='bold')
ax.set_xlim(0,3072);ax.set_ylim(0,3072)
def txt(y,s,sz=12,c=ink,**kw):fig.text(.735,y,s,color=c,fontsize=sz,ha='left',va='top',**kw)
txt(.95,'FIELD ATLAS    /    01',12,gold,weight='bold')
txt(.904,'Razorcrag\nHighlands',32,family='Georgia',linespacing=1.06)
txt(.794,'3.072 km square   •   North up',12,'#dac2ab')
txt(.733,'THE LONG ROAD',12,gold,weight='bold')
txt(.692,'A   Oathfire',17,weight='bold',family='Georgia')
txt(.653,'All 19 quests fit in the valley.\nSee the detailed valley map.',12,linespacing=1.45)
txt(.58,'B   Redwater',17,weight='bold',family='Georgia')
txt(.541,'Future second hub beyond the\npass, for levels 5 to 9.',12,linespacing=1.45)
txt(.468,'C   Sailwatch',17,weight='bold',family='Georgia')
txt(.429,'Reserved crossroads, levels 8 to 12.\nThe northern mills supply the watch.',12,linespacing=1.45)
txt(.352,'RUN TIME   /   7.25 m per second',11,gold,weight='bold')
txt(.312,'A to B                         3 min 10 s\nB to C                         4 min 26 s\nC to the breach         3 min 55 s',12,linespacing=1.55)
txt(.192,'MAP KEY',11,gold,weight='bold')
txt(.157,'━   Main road      ─   Side trail\n▲   Cave             ◆   Landmark\n●   Creature homes in red\n●   Tree cover in green',12,linespacing=1.6)
fig.savefig(dest/'Atlas.png',dpi=153)


# Companion to the tour. Equal-scale sections use actual spawn and road coordinates.
import csv
from matplotlib.patches import Circle
defs={v['Definition']:v for v in csv.DictReader((dest.parent/'Creatures.csv').open(encoding='utf-8-sig'))}
posts=[]
for row in (dest/'Encounters.tsv').read_text().splitlines():
    _,k,x,z,*_=row.split('\t')
    unit=defs[k[1:]]
    if float(unit['Aggro']):posts.append((float(x),float(z),float(unit['Aggro']),float(unit['Roam'])))
fig=plt.figure(figsize=(15,7.45),facecolor=bg)
def note(x,y,s,size,color=ink,**kw):fig.text(x,y,s,fontsize=size,color=color,**kw)
note(.035,.92,'Razorcrag Highlands',28,family='Georgia')
note(.97,.925,'ENCOUNTERS     /     110 × 110 UNITS     /     NORTH UP',11,gold,ha='right',weight='bold')
for i,(x,z,t,cap) in enumerate([(2273,484,'03    Hide meadows','Boars graze apart along the trail.'),(1790,602,'04    Bone market','Outer sentries screen the pair at the fire.'),(2500,720,'09    Hide Hollow','The cave mouth narrows the approach.')]):
    left=.035+.318*i
    note(left,.826,t,20,family='Georgia')
    a=fig.add_axes([left,.211,.294,.592],facecolor='#342b26')
    a.set_xlim(x-55,x+55);a.set_ylim(z-55,z+55);a.set_aspect('equal')
    a.set_xticks([]);a.set_yticks([])
    for s in a.spines.values():s.set_color('#655244')
    for arr in roads.values():
        u,v=np.array(arr).T
        a.plot(u,v,color='#947553',lw=6,alpha=.65,zorder=.1)
        a.plot(u,v,color='#c8a875',lw=1,zorder=.11)
    for u,v,r,roam in posts:
        if abs(u-x)>78 or abs(v-z)>78:continue
        a.add_patch(Circle((u,v),r+roam,fill=False,edgecolor='#bda284',ls=(0,(3,4)),lw=.9,alpha=.72))
        a.add_patch(Circle((u,v),r,facecolor='#ea592f66',edgecolor='#f28a5e',lw=1.15))
        a.scatter([u],[v],s=47,c=ink,edgecolors=dark,zorder=4)
    note(left,.163,cap,12)
note(.035,.085,'●  Spawn      ━  Road      ◯  Detection at home      - - -  Outer reach with roaming',12,gold)
note(.035,.041,'Overlapping circles mark possible simultaneous pulls. Terrain, movement, target size and timing can change the outcome.',11,'#d6c4af')
fig.savefig(dest/'Pulls.png',dpi=130)

# Close view. Geometry and distances come from the saved scene's NavMesh survey.
import csv
from matplotlib.patches import Rectangle
walk=list(csv.DictReader((dest/'Walks.tsv').open(encoding='utf-8-sig'),delimiter='\t'))
fig=plt.figure(figsize=(16.8,10.25),facecolor=bg)
ax=fig.add_axes([.035,.165,.93,.704]);ax.set_axis_off()
ax.imshow(rgb,origin='lower',extent=(0,3072,0,3072))
for n,p in reversed(list(roads.items())):
    x,z=np.array(p).T;main=n.startswith('01')
    line(x,z,color='#46231a',lw=6.2 if main else 3.8,alpha=.75)
    line(x,z,color='#ffda78' if main else '#f5deaf',lw=3.1 if main else 1.65)
ax.scatter(*np.array(trees).T,s=90,c='#253822',alpha=.58,edgecolors='none')
ax.scatter(*np.array(enemies).T,s=19,c='#8c1d17',edgecolors='#fcbf79',linewidth=.55)
def pin(x,z,marker,colour,size):
    ax.scatter(x,z,s=size,marker=marker,c=colour,edgecolors='#2a1d19',linewidths=1.35,zorder=7)
teal='#8cf2e3'
for row in walk:
    x,z=float(row['X']),float(row['Z']);k=row['Location']
    if k.startswith('Windmill'):pin(x,z,'X',teal,178)
    if k.startswith(('Bristleback Battle','Smoldering Vent','Valley Rune','Damaged Fence')):pin(x,z,'D',ink,49)
    if k.endswith(('Canyon Scout','Outrider')):pin(x,z,'o',gold,128)
    if 'Command Cache' in k:pin(x,z,'^',ink,200)
pin(2070,445,'H',gold,440)
def name(x,z,s,sz=12,c=ink):label(x,z,s,sz,c,weight='bold',zorder=10)
for x,z,s in [(1696,840,'To Redwater'),(1862,823,'Ash cut'),(1777,645,'Raider camps'),(1902,378,'Rune trail'),(2303,409,'Boar meadows'),(2190,583,'Wolf run'),(2506,763,'Ledger cave'),(2427,614,'Armoured camps')]:name(x,z,s)
for x,z,s in [(1748,477,'Rune mill'),(1887,721,'Pass mill'),(2121,789,'High mill'),(2443,485,'Meadow mill')]:name(x,z,s,11,teal)
name(2012,743,'Rakka',12,gold);name(2258,759,'Vesha',12,gold)
name(2070,397,'Oathfire',20,gold)
line([1650,1750],[385,385],lw=2,color=ink)
for x in [1650,1750]:line([x,x],[381,389],lw=2,color=ink)
name(1700,406,'100 m',10)
ax.set_xlim(1600,2600);ax.set_ylim(350,875)
def head(x,y,s,sz,colour=ink,**kw):fig.text(x,y,s,fontsize=sz,color=colour,**kw)
head(.058,.944,'RAZORCRAG HIGHLANDS     /     CHAPTER  01',11,gold,weight='bold')
head(.058,.891,'The Oathfire valley',29,family='Georgia')
head(.942,.94,'19 QUESTS      /      LEVELS  1–5      /      NORTH UP',11,gold,ha='right',weight='bold')
head(.942,.896,'Gold road to Redwater     •     Pale trails     •     Red creature homes     •     Diamonds for field objectives',11,ha='right')
for i,(k,v,distance) in enumerate([('01    HOME','Trainers, market and hall','Within 45 m'),('02    FIRST ERRANDS','Fence and rune trail','62–270 m'),('03    FOUR MILLS','A circuit from Torga','1.4 km round trip'),('04    OUTER LINE','Vents, orders and ledger','377–581 m')]):
    x=.058+.229*i
    head(x,.12,k,11,teal if i==2 else gold,weight='bold')
    head(x,.084,v,14,family='Georgia')
    head(x,.054,distance,11,'#d9c1a8')
fig.savefig(dest/'Valley.png',dpi=150)
plt.close(fig)


# Wildlife ranges. Each mark represents one saved home, including earlier encounters.
from matplotlib.lines import Line2D
from matplotlib.patches import Rectangle
homes=defaultdict(list)
for row in (dest/'Encounters.tsv').read_text().splitlines():
    _,k,x,z,*_=row.split('\t')
    family=k[1:].split('_')[0]
    if family!='Training':homes[family].append((float(x),float(z)))
symbols=[('Wolf','Wolves','#8ad9ff','o'),('Boar','Boars','#ceff94','s'),
         ('Orjin','Orjin','#ffce46','D'),('SunscaleOrjin','Sunscale Orjin','#ff6b59','^')]
fig=plt.figure(figsize=(16.4,12),facecolor=bg)
fig.text(.038,.94,'Wildlife of the Highlands',fontsize=29,color=ink,family='Georgia')
fig.text(.963,.95,'RAZORCRAG     /     CREATURE HOMES     /     NORTH UP',ha='right',fontsize=11,color=gold,weight='bold')
keys=[Line2D([],[],marker=m,markersize=9,ls='',color=c,label=f'{name}   {len(homes[k])}') for k,name,c,m in symbols]
keys.append(Line2D([],[],marker='x',ls='',color='#f2daca',label='Other creatures'))
fig.legend(handles=keys,loc='upper left',bbox_to_anchor=(.030,.922),ncol=5,frameon=False,labelcolor=ink,fontsize=12)
base=rgb*.60+np.array([.012,.015,.023])
def wildlife_panel(rect,box,size):
    a=fig.add_axes(rect)
    a.imshow(base,origin='lower',extent=(0,3072,0,3072))
    for n,pts in roads.items():
        main=int(n[:2])<=3
        a.plot(*np.array(pts).T,color='#f4d589' if main else '#e5dac6',alpha=.82 if main else .54,lw=1.65 if main else .85)
    for k,ps in homes.items():
        if k not in [s[0] for s in symbols]:a.scatter(*np.array(ps).T,color='#f2daca',marker='x',s=size*.55,lw=1,alpha=.82)
    for k,_,color,mark in symbols:
        a.scatter(*np.array(homes[k]).T,color=color,marker=mark,s=size,ec='#20191a',lw=.68,zorder=4)
    a.set(xlim=box[:2],ylim=box[2:],xticks=[],yticks=[])
    for spine in a.spines.values():spine.set_color('#896847')
    return a
ax=wildlife_panel([.038,.046,.598,.817],(0,3072,0,3072),21)
for x,z,title in [(2070,445,'Oathfire'),(1060,1120,'Redwater'),(1960,2310,'Sailwatch')]:
    label(x,z,title,12,weight='bold',family='Georgia',zorder=8)
line([160,660],[145,145],lw=2,color=ink)
label(410,201,'500 m',10)
for i,(title,x,z,subtitle) in enumerate([
    ('East den',2310,609,'Wolves range south into the boar meadow.'),
    ('Redwater',1221,1473,'Orjin graze just beyond the supply trail.'),
    ('Hidden line',1383,2213,'Sunscales skirt the Bristleback pickets.')]):
    y=.851-i*.282
    ax.add_patch(Rectangle((x-205,z-122),410,244,lw=1.1,ec=ink,fill=False,zorder=6))
    label(x-176,z+156,str(i+1),13,weight='bold',zorder=7)
    fig.text(.663,y,f'{i+1}    {title}',family='Georgia',fontsize=17,color=gold)
    wildlife_panel([.663,y-.229,.3,.212],(x-205,x+205,z-122,z+122),53)
    fig.text(.663,y-.249,subtitle,color=ink,fontsize=11)
fig.savefig(dest/'Wildlife.png',dpi=160)
plt.close(fig)

