"""From the repo root, run with numpy and scipy, then Sailwatch/Import ground.
Generate linear material weights in world space, south row first, 8 samples/m.
"""
from pathlib import Path
import csv
import numpy as np
from scipy.ndimage import zoom
from scipy.spatial import cKDTree

out = Path("Library/Sailwatch")
out.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(1936)
size, scale = 2048, 8
west, south = 1824, 2196
z, x = (np.indices((size, size), dtype="f") + .5) / scale
x += west
z += south


def noise(n):
    return zoom(rng.uniform(-1, 1, (n, n)).astype('f'), size/n, order=1)


def fade(t):
    t = np.clip(t, 0, 1)
    return t*t*(3-2*t)


def strokes(*lines):
    """Signed distance to the closest lane margin. Each line starts with its radius."""
    result = np.full_like(x, 100)
    for width, *coords in lines:
        assert len(coords) >= 4 and len(coords) % 2 == 0
        for a, b, c, d in zip(coords[::2], coords[1::2], coords[2::2], coords[3::2]):
            def span(u, v, start):
                return slice(max(0, int((min(u,v)-start-width-6)*scale)),
                             int((max(u,v)-start+width+6)*scale))
            sl = span(b,d,south), span(a,c,west)
            dx, dz = c-a, d-b
            u, v = x[sl]-a, z[sl]-b
            t = np.clip((u*dx+v*dz)/max(.0001, dx*dx+dz*dz), 0, 1)
            np.minimum(result[sl], np.hypot(u-t*dx,v-t*dz)-width, out=result[sl])
    return result


# Two long views intersect just south of the striped roofs. The northern
# wagon lane goes BETWEEN the cookfire and the eastern stall.
main = (1910,2222, 1917,2234, 1923,2247, 1927,2256, 1931,2268, 1938,2284,
        1946,2297, 1951,2311, 1952,2324, 1950,2342, 1951,2361, 1952,2378,
        1950,2390, 1949,2404, 1944,2421, 1939,2434)
cross = (1826,2344, 1851,2345, 1867,2344, 1885,2340, 1901,2334, 1911,2326,
         1926,2317, 1939,2314, 1951,2315, 1966,2319, 1984,2322,
         2002,2324, 2023,2327, 2056,2329, 2078,2330)
grain = (1951,2373, 1958,2379, 1966,2382, 1979,2384)
team = (1933,2273, 1945,2276, 1955,2274, 1968,2265, 1978,2258, 1982,2253)
wheels = (1947,2365, 1936,2377, 1920,2379, 1904,2375, 1898,2372, 1883,2372,
          1870,2369, 1863,2358, 1861,2345)
road = strokes((4.4,*main), (4.1,*cross), (3.1,*grain), (3.2,*team),
               (2.25,*wheels), (3,1937,2281,1926,2280,1917,2276,1910,2280),
               (2.4,1902,2334,1908,2334,1911,2342))
# Use the same plot pivots as the Unity seats. Each lane begins at the
# reference building's steps and fans out into the corresponding working yard.
plots, walks, aprons = [], [], []
with Path(__file__).with_name("Plots.csv").open() as source:
    for row in csv.DictReader(source):
        a,b,angle,lx,lz = [float(row[k]) for k in ('x','z','yaw','laneX','laneZ')]
        t = np.deg2rad(angle)
        tall = row['model']=='HouseTwoStory'
        u,v = (2.64,7.85) if tall else (-8.28,0)
        dx,dz = (np.sin(t),np.cos(t)) if tall else (-np.cos(t),np.sin(t))
        fx,fz = a+u*np.cos(t)+v*np.sin(t), b+v*np.cos(t)-u*np.sin(t)
        width = 2.5 if row['label']=='Exchange' else 1.4 if tall else 1.12
        walks.append((width,fx,fz,fx+dx*2.7,fz+dz*2.7,lx,lz))
        aprons.append((fx+dx,fz+dz,angle if tall else angle-90,width+.65,1.95))
        plots.append((a,b,6.18 if tall else 6.55,5.7 if tall else 6.38,angle))

# Deliveries, water carriers, trades and shortcuts between residential plots.
foot = strokes(*walks,
    (2.8,1937,2284,1929,2288,1926,2299,1922,2309,1910,2317,1898,2316),
    (2.1,1928,2290,1917,2293,1906,2295,1896,2295,1885,2294,1874,2293,1864,2294),
    (1.6,1876,2294,1877,2307,1875,2321,1883,2340),
    (1.4,1865,2293,1857,2296,1858,2313,1863,2321),
    (1.9,1910,2327,1906,2317,1908,2305,1916,2294),
    (2.7,1938,2314,1937,2320,1940,2329,1936,2335,1934,2339),
    (3.1,1952,2332,1941,2333,1933,2333,1927,2338),
    (2.2,1951,2348,1942,2345,1938,2338),
    (2.2,1952,2365,1942,2371,1935,2384),
    (1.9,1867,2373,1885,2374,1892,2372,1900,2373,1911,2376,1920,2378),
    (2.1,1903,2333,1915,2334,1924,2336,1931,2335),
    (1.7,1915,2334,1910,2346,1909,2357,1901,2373),
    (1.5,1935,2336,1935,2348,1925,2357,1917,2358),
    (2.2,1967,2394,1964,2384,1956,2374,1955,2354,1961,2336,1978,2335),
    (2.3,1988,2390,1982,2383,1986,2372,1986,2363,1989,2357,1979,2344,1979,2335),
    (1.8,1949,2359,1964,2362,1969,2362), (2,1956,2340,1968,2350),
    (1.45,1994,2357,1987,2355,1980,2347,1983,2337),
    (2.4,1953,2327,1966,2330,1976,2336,1983,2331,1995,2329,2004,2330,2014,2326),
    (2,1976,2335,1974,2328,1968,2320,1960,2306,1961,2290,1964,2264,1960,2252),
    (2.4,1953,2311,1966,2308,1975,2306,1986,2309,1998,2316,2011,2314,2014,2304),
    (2.6,1941,2291,1956,2292,1967,2294,1978,2291,1990,2285),
    (1.9,1976,2292,1982,2298,1986,2308,1982,2322),
    (1.7,1968,2294,1974,2281,1972,2265), (2,1930,2261,1943,2266,1956,2262,1964,2265),
    (2.1,1975,2262,1988,2260,1992,2255), (1.9,1985,2260,1996,2266,2007,2262,2013,2264),
    (2,2021,2326,2022,2318,2028,2311), (2.1,2024,2326,2030,2339,2031,2346,2033,2351),
    (1.45,2012,2304,2006,2297,2007,2289,2015,2286),
    (1.7,2015,2366,2010,2358,2017,2347,2030,2339))
yards = strokes((3.8,1918,2336,1927,2336),(3.4,1992,2332,2001,2335),
    (4.2,1989,2266,1996,2265),(3.2,2009,2285,2017,2285),(7,1935,2336,1944,2330), (6,1938,2324,1936,2323),
    (6,1950,2316,1961,2311), (6,1957,2332,1960,2335),
    (6,1942,2371,1945,2371), (5,1973,2383,1982,2384),
    (5.8,1977,2254,1985,2253), (4.6,1941,2269,1946,2266),
    (4,1894,2375,1899,2375), (6,1917,2293,1919,2305),
    (5,1978,2336,1986,2332), (5,1986,2307,1989,2306),
    (5,1976,2291,1979,2292), (5,1996,2331,2005,2331))
rough = noise(43) + .64*noise(118) + .34*noise(318) + .19*noise(985)
fine = noise(947)
r = np.hypot(x-1969,z-2301)
well = np.hypot(x-1979,z-2337)
tread = np.maximum.reduce([
    .97*fade((2.95-road+1.46*rough)/5.6),
    .85*fade((1.93-foot+rough)/3.8),
    .79*fade((2.7-yards+1.21*rough)/5.4),
    .85*fade((11.4-r+rough)/4)])
tread = np.clip(tread*(.96+.087*rough+.043*fine)+.10+.058*rough, 0, 1)
# The final metre on either side of a turning wagon gets intermittent double ruts.
axle = strokes(*[(0,*p) for p in (main,grain,team,wheels,cross)],
               (0,1901,2335,1909,2334,1911,2342),(0,1937,2281,1926,2280,1918,2277))
rut = np.abs(axle-1.02+.095*rough+.035*fine)
tracks = (.19*fade((.29-rut)/.21)+.09*fade((.57-rut)/.4))*fade(.51+rough+.34*fine)

# Staggered sandstone courses with a few missing stones at the earth edge.
def courses(u,v,extent,sl,radial=False):
    row = np.floor(v)
    if radial:
        u = u*np.round(2*np.pi*(row+.5)*.69/1.12)
    u = u + .5*(row%2) + .085*rough[sl]
    shade = np.mod(np.sin(np.floor(u)*42.36+row*72.83)*359.48, 1)
    du = abs(u%1-.5)
    dv = abs(v%1-.5)
    edge = np.minimum.reduce([(0.5-du)*1.12,(.5-dv)*.69,(.89-du-dv)*.59])
    relief = .26 + .51*fade((edge-.012)/.124) + .18*(v%1-.5)
    return relief*(.82+.35*shade)*fade((extent+.73*rough[sl]+1.73*(shade-.48))/.94)


flags = np.zeros_like(x)
for a,b,angle,width,depth in [*aprons,(1936,2333,-12,7.6,5.7),(1942,2331,28,5,3.4),
                              (1919,2301,5,5.8,5.6),(1941,2369,-15,4.9,3.5),
                              (1979,2336,-5,3.8,3.6),(1923,2336,145,4.8,3.9),
                              (2032,2351,63,2.9,2.2)]:
    sl = abs(x-a)+abs(z-b)<22
    t = np.deg2rad(angle)
    u = (x[sl]-a)*np.cos(t)-(z[sl]-b)*np.sin(t)
    v = (z[sl]-b)*np.cos(t)+(x[sl]-a)*np.sin(t)
    # Evaluate only near a threshold.
    extent = np.minimum(width-abs(u),depth-abs(v))
    flags[sl] = np.maximum(flags[sl],courses(u/1.12,v/.69+.042*rough[sl],extent,sl))
sl = r<11
flags[sl] = courses((np.arctan2(x[sl]-1969,z[sl]-2301)/np.pi+1)*.5,
                    r[sl]/.69+.032*rough[sl], 8.65-r[sl],sl,True)

# Use the Redwater fieldstone spacing and bevel on the public ways. Run
# broad courses up the grades and lose individual stones at the dirt joins.
stone = strokes(*walks,
    (2.45,1902,2333,1914,2334,1923,2336,1933,2334),
    (1.58,1909,2334,1908,2344,1909,2356,1904,2364),
    (1.9,1979,2336,1985,2333,1997,2335),
    (1.52,1986,2263,1994,2264,2005,2266),
    (3.1,1923,2249,1927,2256,1932,2269,1936,2276),
    (2.3,1930,2264,1936,2264,1942,2266,1945,2268),
    (2.15,1931,2257,1936,2257), (2.2,1978,2259,1988,2259,1993,2259),
    (2.6,1939,2285,1945,2295,1950,2308,1952,2324,1950,2341,1951,2353),
    (3.5,1943,2314,1953,2316,1965,2319,1976,2321),
    (2.75,1912,2326,1927,2317,1944,2314),
    (2.25,1917,2305,1924,2307,1931,2313,1938,2320,1941,2328),
    (3.2,1934,2324,1936,2334,1934,2340), (3.3,1941,2332,1952,2332,1960,2334),
    (2.1,1926,2337,1932,2334), (2.35,1937,2338,1944,2343,1950,2346),
    (2.05,1942,2293,1931,2291,1922,2292,1916,2293,1916,2300),
    (2.4,1951,2312,1963,2306), (2.3,1969,2295,1976,2291,1981,2292),
    (2.45,1973,2305,1981,2307,1988,2309,1994,2314,2002,2324),
    (2,1962,2318,1968,2311,1970,2307), (2.6,1973,2320,1977,2328,1979,2336),
    (2.25,1962,2335,1977,2335,1986,2331,1996,2330,2002,2324,2016,2326),
    (2,1997,2330,2006,2331,2013,2327), (1.9,2005,2324,2013,2315,2013,2305),
    (2.55,2022,2326,2033,2328,2044,2329), (2.1,2027,2312,2022,2319,2023,2327),
    (2.35,2024,2326,2029,2337,2031,2346,2034,2351),
    (1.7,2030,2341,2018,2347,2011,2359,2015,2366),
    (2.3,1949,2360,1952,2376,1950,2389,1949,2405),
    (2.8,1951,2366,1942,2371,1938,2376,1934,2384),
    (2.25,1952,2377,1966,2382,1974,2384), (1.9,1966,2382,1965,2390,1968,2396),
    (1.7,1979,2383,1985,2384,1991,2387), (1.9,1985,2373,1986,2364,1989,2356),
    (1.65,1934,2377,1922,2379,1911,2377,1899,2373,1884,2374,1868,2372),
    (2.75,1847,2345,1867,2344,1879,2341), (2.1,1888,2339,1902,2333,1913,2325),
    (2.2,1911,2325,1906,2318,1897,2310), (1.85,1910,2281,1917,2278,1925,2281),
    (1.68,1863,2294,1877,2294,1887,2295,1900,2295,1916,2293))
mask = (stone < 2) & (r > 7.7)
stones = np.random.default_rng(1069)
j,i = np.indices((644,464))
seeds = np.column_stack(((west-3+.57*(i+.5*(j%2)+stones.uniform(-.14,.14,i.shape))).ravel(),
                         (south-3+.405*(j+stones.uniform(-.13,.13,j.shape))).ravel()))
query = np.column_stack(((x+.019*noise(640)+.075*noise(65))[mask],
                         (z+.016*noise(503)+.088*noise(69))[mask]))
distance, ids = cKDTree(seeds).query(query, 2)
gap = distance[:,1]-distance[:,0]
shade = stones.random(len(seeds))[ids[:,0]]
lip = (seeds[ids[:,1]]-seeds[ids[:,0]]) @ [.67,.74]
relief = .27+.55*fade((gap-.017)/.142)+.41*lip*np.exp(-((gap-.105)/.06)**2)
loss = fade((.46-stone[mask]+.66*rough[mask]+1.48*(shade-.5))/1.17)
flags[mask] = np.maximum(flags[mask],loss*relief*(.69+.42*shade))

# Ground contact is strongest at the feet and fades out across the verge.
edges = []
for a,b,w,d,angle in [
    (1939,2255,6.1,3.7,0),(1903,2282,6.1,3.7,0),(1936,2390,3.7,6.1,0),
    (2033,2310,6.1,3.7,0),(2021,2364,6.1,3.7,0),
    *plots]:
    t = np.radians(angle)
    coords = []
    for u,v in [(-w,-d),(w,-d),(w,d),(-w,d),(-w,-d)]:
        coords += [a+u*np.cos(t)+v*np.sin(t), b+v*np.cos(t)-u*np.sin(t)]
    edges.append((.18,*coords))
for a,b,angle in [(1916,2292,87),(1944,2267,0),(1934,2337,-12),
    (1941,2371,165),(1936,2327,142),(1989,2306,285),
    (1958,2334,-25),(1977,2291,320)]:
    t = np.radians(angle)
    for u in (-4.58,4.58):
        for v in (-3.78,3.78):
            p,q = a+u*np.cos(t)+v*np.sin(t), b+v*np.cos(t)-u*np.sin(t)
            edges.append((.48,p,q,p,q))
for a,b,radius in [(1969,2301,4.18),(1979,2337,1.45),(1898,2324,3),(2009,2374,3),
                   (1916,2303,3.6),(1948,2325,1),(1897,2376,1),(1932,2335,1),
                   (1936,2325,1),(1941,2322,.94),(1914,2339,1.25),(1988,2307,1),
                   (1916,2370,3),(1864,2324,3),(1956,2251,3),(1903,2301,3),
                   (1968,2344,3),(2049,2339,3),(1899,2369,3.45),(1942,2388,1.2)]:
    edges.append((radius,a,b,a,b))
edge = strokes(*edges,(.3,1973,2253,1973,2248,1988,2248,1988,2253),
               (.52,2008,2270,2042.2,2291),(.4,1998,2334,2004,2334),(.5,1924,2295,1924,2301))
contact = .39*fade((.48-edge+.11*rough)/.89)+.18*fade((2.1-edge+.48*rough)/2.38)
soot = strokes((1.35,1948,2325,1949,2326), (1.25,1897,2376,1897,2377),
               (3.7,1916,2303,1918,2302))
spill = strokes((.48,1979,2336,1976,2333,1973,2332),(.42,1967,2304,1965,2307,1962,2308))
water = .24*fade((.88-spill+.35*rough)/1.5)+.21*fade((4.1-well+.57*rough)/2.4)+.17*fade((6.6-r+.36*rough)/2.6)
dark = np.maximum(tracks*(1-fade(flags*2)),contact)+water+.39*fade((2.5-soot+.51*rough)/3.14)+.05*fade(.49+rough)
border = np.minimum.reduce([x-1826,2078-x,z-2220,2429-z,
    z-2247+.44*(x-1900), z-2240-.64*(x-2001), 2417-z-.64*(x-2004)])
coverage = fade((border+1.2*rough)/17)
data = np.stack([dark,tread,flags,coverage],axis=-1)
data[coverage==0] = 0
(np.clip(data,0,1)*255+.5).astype('u1').tofile(out/'Exchange.rgba')

