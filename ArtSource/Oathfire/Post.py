"""Run with Python (numpy and Pillow), then run Forge.py in Blender from the project root."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

out = Path("Assets/_Project/Art/Oathfire")
out.mkdir(exist_ok=True)
rng = np.random.default_rng(361)
atlas = Image.new("RGB", (1024, 1024))
y, x = np.mgrid[:256, :256]/255

def noise(w, h):
    return np.array(Image.fromarray(rng.standard_normal((h,w)).astype("f")).resize((256,256), Image.Resampling.BICUBIC))

for i, base in enumerate([(141,70,34),(111,51,25),(165,87,37),(89,41,20),
                          (62,61,69),(94,87,83),(188,115,41),(240,183,78),
                          (216,172,111),(24,14,18),(155,29,22),(89,13,20),
                          (109,45,23),(129,60,30),(194,145,84),(51,32,27)]):
    n = noise(5,6)*.075 + noise(21,22)*.04 + noise(76,74)*.026 + noise(256,256)*.025
    if i in (0,1,2,3,12,13):
        u = y + .022*np.sin(x*6+y*9) + .013*noise(4,5) + .003*noise(14,16)
        d = np.hypot((x-rng.uniform(.15,.85))*2.1, y-rng.uniform(.22,.78))
        u += .06*np.cos(d*16)*np.exp(-d*5)
        veins = np.sin(u*87+2*np.sin(u*41))*.5+.5
        n += .12*noise(3,21) + .08*noise(6,80) + .09*np.sin(173*u) - .34*veins**12
        n -= .65*np.exp(-d*d*90)
    elif i in (8,14):
        n += noise(3,35)*.06 + .25*(x-.5)
    else:
        n += noise(8,12)*.07 + noise(3,64)*.035 + .18*np.sin(y*4)
    edge = np.minimum.reduce([x,y,1-x,1-y])
    n += .27*np.exp(-((edge-.045)/.022)**2)-.63*np.exp(-edge*21)
    n += .15-.21*y
    tile = Image.fromarray(np.clip(np.array(base)*(1+n[...,None]),0,255).astype("uint8"))
    brush = ImageDraw.Draw(tile)
    for _ in range(37):
        a,b = rng.integers(4,245,2)
        col = tuple(int(c*.48) for c in base)
        brush.polygon([(a,b),(a+rng.integers(3,45),b+rng.integers(-3,3)),(a+3,b+1)],fill=col)
    atlas.paste(tile, (i%4*256,i//4*256))

# Painted banner with a gold broken-chevron border and wax-sealed letter.
cloth = Image.new("RGB",(512,512),(168,23,19))
p = ImageDraw.Draw(cloth)
for x0, x1, z in [(0,511,482),(14,497,466),(31,480,439),(40,471,426)]:
    color = {0:"#541121",14:"#d48b36",31:"#671323",40:"#b32319"}[x0]
    p.polygon([(x0,0),(x1,0),(x1,365),(256,z),(x0,365)],color)
for q in [-1,1]:
    def mark(coords, col):
        p.polygon([(256+q*a,b) for a,b in coords],col)
    mark([(0,85),(79,32),(154,41),(95,49),(0,116)],"#6d1521")
    mark([(0,385),(119,332),(67,374),(0,412)],"#661020")
    mark([(126,366),(185,326),(181,349)],"#f6b947")
    mark([(132,102),(175,64),(173,92)],"#e59934")
p.polygon([(254,44),(279,71),(254,99),(229,71)],"#f4b657")
p.polygon([(254,58),(265,71),(254,84),(243,71)],"#8b2719")
p.polygon([(69,133),(445,121),(452,321),(73,330)],"#540f18")
p.polygon([(82,141),(434,135),(439,309),(85,317)],"#db9945")
p.polygon([(88,156),(211,230),(89,301)],"#ffdc87")
p.polygon([(429,153),(299,228),(434,300)],"#ffdc87")
p.polygon([(92,307),(250,216),(425,301)],"#ffefab")
p.polygon([(79,143),(253,264),(436,135)],"#802519")
p.polygon([(78,136),(253,236),(437,128)],"#fff2bf")
p.ellipse((216,200,294,276),"#861320",outline="#c07228",width=6)
p.ellipse((227,207,286,264),"#db3918")
p.polygon([(255,215),(273,234),(255,255),(237,234)],"#ffcb5e")
v,u=np.mgrid[:512,:512]/511
weave = 1.05+.09*np.sin(u*27+v*5)+.05*np.sin(u*48-v*8) - .35*v**4-.38*np.exp(-v*15)
weave += rng.standard_normal((512,512))*.048 + np.sin(u*780)*.027
atlas.paste(Image.fromarray(np.clip(np.array(cloth)*weave[...,None],0,255).astype('uint8')), (512,512))
atlas.save(out/"Oathfire.png")
