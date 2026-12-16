"""Build periodic linear data maps for the Unity water materials. Run from project root."""
from pathlib import Path
import numpy as np
from PIL import Image

dest = Path("Assets/_Project/Water")
rng = np.random.default_rng(1307)
y, x = np.indices((512, 512)) / 512


def noise(u, v, nu, nv):
    # Periodic cubic value noise, with independent lattice frequencies.
    table = rng.standard_normal((nv, nu))
    i, j = (u * nu).astype(int), (v * nv).astype(int)
    def fade(t):
        return t * t * (3 - 2 * t)
    a, b = fade(u * nu - i), fade(v * nv - j)
    def row(k):
        return table[k % nv, i % nu] * (1 - a) + table[k % nv, (i + 1) % nu] * a
    return row(j) * (1 - b) + row(j + 1) * b


def field(nx, ny):
    return .5 + .215 * sum(noise(x, y, nx << k, ny << k) * .59**k for k in range(4))


def save(name, *channels):
    data = np.stack(channels, axis=-1).clip(0, 1)
    Image.fromarray(np.rint(255 * data).astype(np.uint8)).save(dest / (name + ".png"))


# R and G warp UVs. B forms thin threads. Alpha breaks up the falling sheet.
save("Silk", field(6, 6), field(8, 8), field(42, 3), field(17, 4))
# Tangent flow around the fall impact, with an outward component.
a = np.arctan2(.5 - y, x - .5) + 1.02
d = 2 * np.hypot(x - .5, y - .5)
foam = field(10, 10)
save("Eddy", .5 + .49 * np.cos(a), .5 + .49 * np.sin(a), foam,
     (1 - d + .32 * (foam - .5)) * 1.5)
mist = np.clip(1 - d, 0, 1)**1.6 * (.38 + field(6, 6))
ring = np.exp(-((d - .76 - .055 * (foam - .5)) / .055)**2)
save("Spray", mist, ring, foam)
