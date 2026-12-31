"""Rebuild Oathfire's linear terrain control channels from the repository root.
X 2008..2136, Z 388..516. Run with NumPy and SciPy, then import via the Unity hub tool.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import zoom
from scipy.spatial import cKDTree

rng = np.random.default_rng(3456)
n = 2048
z,x = (np.indices((n,n),dtype=np.float32)+.5)/16
x += 2008
z += 388
def noise(k):
    return zoom(rng.uniform(-1,1,(k,k)).astype('f'), n/k, order=1)
def smooth(v):
    t = np.clip(v,0,1)
    return t*t*(3-2*t)

# Distances are signed, in metres. Negative values lie inside a stroke.
def line(width,*coords):
    field = np.full_like(x,100)
    for a,b,c,d in zip(coords[::2],coords[1::2],coords[2::2],coords[3::2]):
        r=width+6
        sl=np.s_[max(0,int((min(b,d)-388-r)*16)):int((max(b,d)-388+r)*16),
                 max(0,int((min(a,c)-2008-r)*16)):int((max(a,c)-2008+r)*16)]
        u,v=x[sl]-a,z[sl]-b
        dx,dz=c-a,d-b
        t=np.clip((u*dx+v*dz)/max(.0001,dx*dx+dz*dz),0,1)
        np.minimum(field[sl],np.hypot(u-t*dx,v-t*dz)-width,out=field[sl])
    return field

def brush(*strokes):
    result=np.full_like(x,100)
    for s in strokes:
        np.minimum(result,line(*s),out=result)
    return result

# The defended road flares between the two stalls. The east turn skirts the
# mail stop and cuts through the opening south of the short barricade.
rough=noise(44)+.49*noise(135)+.25*noise(384)+.17*noise(960)
main=(4.1,2070,503,2070,485,2069,472,2070,461,2070,451,2069,444,2070,438)
hall=(2.65,2070,462,2077,465.8,2085,464.1,2090,464.7,2099,464.9)
trade=(2.25,2069,456,2064,456.6,2055,455,2048,455,2039,456.8)
school=(1.95,2070,440,2071,430,2071,418)
forge=(1.8,2071,446,2083,445,2090,444,2096,441,2096,438)
lane=brush(main,hall,trade,school,forge,
    (5,2067,447,2072,455,2070,463),(3,2060,448,2053,447,2046,446,2035,447,2010,449),
    (2,2068,445,2061,448,2053,451,2045,452),(2.4,2044,452,2047,459,2053,459),
    (1.6,2050,458,2053,464,2061,464,2070,461),(1.25,2047,459,2044,467),
    (1.6,2064,450,2061,444,2057,437),(1.6,2058,436,2063,439,2068,443),
    (1.55,2056,435,2051,430,2040,427),(1.25,2071,429,2061,425,2053,424),
    (1.55,2080,445,2084,440,2095,436),(1.45,2091,444,2102,447,2111,446,2111,442),
    (1.25,2095,465,2090,461,2088,451,2084,445),(1.6,2071,455,2083,454),
    (1.35,2077,466,2077,470,2072,477),(1.3,2070,481,2077,476,2082,477),
    (1.3,2068,478,2061,474,2057,475),(1.4,2072,434,2081,424,2082,406,2084,397))
well=np.hypot(x-2056,z-436)
lane=np.minimum(lane,well-4.2)
burial=(2070,490,2073,494,2077,497.8,2084,498,2087,498)
lane=np.minimum(lane,brush((2.1,*burial),(1.62,2058,474,2056.35,477,2056.35,482),
                           (1.65,2078,475,2080.35,476,2080.35,481)))
dust=smooth((1.9-lane+rough*1.2)/3.4)*(.9+.16*rough)
# Spaced wheel ruts emerge from the dirt at the gate, then disappear on stone.
axle=2070+.55*np.sin((z-480)*.18)
ruts=smooth(1-np.abs(np.abs(x-axle)-1.24+.11*rough)/.42)*smooth((z-470)/9)
shadow=.24*ruts+.09*smooth(rough+.3)
def foot(radius,*points,tone=.6):
    s=line(radius,*points)
    shadow[:]=np.maximum(shadow,tone*(.68*smooth((.48-s+.08*rough)/.78)+.32*smooth((2.05-s+.22*rough)/2.3)))
for x0,z0,x1,z1 in [(2098.5,456.8,2109,468),(2102,452,2108,457),(2029,454,2039,464),
                    (2030,464,2036,468),(2065,406,2077,418),(2105,431,2117,443),(2094,431,2105,439)]:
    foot(.48,x0,z0,x1,z0,x1,z1,x0,z1,x0,z0)
for a,b in [(2058,484),(2082,483)]:
    foot(.61,a-.24,b-6,a+3.7,b-6,a+3.7,b+6,a-3.7,b+6,a-3.7,b-6)
foot(.4,2080,495.5,2080,493,2090,493,2090,503,2080,503,2080,500.5)
foot(.84,2088.9,494.3,2088.9,501.7,tone=.75)
for b in [494.5,501.5]:
    foot(.65,2082.7,b,2086.1,b)
for a,b,c,d in [(2096,462.9,2096,467),(2041,455,2041,458),(2069,420,2073,420),
                (2094,440,2099,440),(2109,444,2113,444),(2024,454,2024,476),
                (2024,476,2046,476),(2025,439,2046,439),(2114,451,2114,473),
                (2121,429,2121,446),(2085,404,2085,417),(2059,404,2059,417),
                (2059,404,2085,404),(2086,421,2099,421),(2050,470,2059,467),
                (2081,467,2085,469),(2039,488,2054,488),(2086,488,2101,488)]:
    foot(.36,a,b,c,d,tone=.53)
for a,b in [(2046.48,452.15),(2048,461.16),(2055.56,459.9),(2053.93,450.82),
            (2086.23,458.72),(2086.97,449.93),(2079.74,449.25),(2079,458.08),
            (2056,420),(2049,422),(2050,428),(2057.5,426),(2078,469),(2078,454),(2079,449)]:
    foot(.48,a,b,a,b)
for a,b,r in [(2056,436,2.1),(2063,453,1.58),(2058,450,1.26),
              (2031,482,5),(2109,478,5),(2105,421,5),(2034,413,4),(2080,441,1.8),(2044,468,1.45)]:
    foot(r,a,b,a,b,tone=.66)
for p in [(2082,440,2085,442),(2079,460,2081,461),(2051,458,2052,459),(2094,467,2093,470),
          (2094,454,2094,458),(2043,462,2043,464),(2060,476,2061,476),(2065,422,2068,422)]:
    foot(.75,*p)
# Old fieldstone survives under the public way and at door sills, giving way
# to dirt at the cart track. Keep entire stones where the edges break up.
stone=brush((2.9,2069.6,478,2069,471,2070,462,2070,451,2069,444,2070,439),
            (3.95,2068,448,2071,456,2070,461),
            (2.05,*hall[1:]),(1.67,*trade[1:]),(1.5,*school[1:]),
            (1.44,2089,444,2096,441,2096,438),(1.5,2111,446,2111,442),
            (1.65,2076,466,2077,469),(2.24,2093,465,2098,465))
stone=np.minimum(stone,well-3.84)
stone=np.minimum(stone,brush((1.03,*burial),(1.22,2056.35,476.3,2056.35,481.5),
                             (1.22,2080.35,475.3,2080.35,480.5)))
mask=(stone<2)
# Staggered rows of slightly skewed stones. Distance to second neighbour
# controls mortar and the small lip facing the sun.
j,i=np.indices((214,174))
seeds=np.column_stack(((2006+(i+.5*(j%2)+rng.uniform(-.24,.24,i.shape))*.77).ravel(),
                       (386+(j+rng.uniform(-.24,.24,j.shape))*.62).ravel()))
query=np.column_stack(((x+.035*noise(384)+.012*noise(1200))[mask],(z+.035*noise(440)+.014*noise(1100))[mask]))
dist,idx=cKDTree(seeds).query(query,2)
gap=dist[:,1]-dist[:,0]
lip=(seeds[idx[:,1],0]-seeds[idx[:,0],0])*.65+(seeds[idx[:,1],1]-seeds[idx[:,0],1])*.65
rngshade=rng.random(len(seeds))[idx[:,0]]
bevel=.37+.33*smooth((gap-.02)/.16)+.21*lip*np.exp(-((gap-.14)/.085)**2)
value=bevel*(.72+.32*rngshade)
broken=smooth((.34-stone[mask]+.52*rough[mask]+1.05*(rngshade-.5))/1.03)
broken*=np.maximum(smooth((482-z[mask]+4*rough[mask]+7*(rngshade-.5))/8),.83*smooth((z[mask]-491)/6))
paving=np.zeros_like(x)
paving[mask]=value*broken
# Linear data with a feathered boundary before the regional roads.
edge=np.minimum.reduce([x-2013,2129-x,z-397,np.maximum(496-z,np.minimum.reduce([x-2064,2098-x,513-z]))])
alpha=smooth((edge+.8*rough)/9)
data=np.stack([shadow,dust,paving,alpha],axis=-1)
data[alpha==0]=0
out=Path('Library/ClassicStudy/Hub')
out.mkdir(parents=True,exist_ok=True)
(np.clip(data,0,1)*255+.5).astype('u1').tofile(out/'Court.rgba')
