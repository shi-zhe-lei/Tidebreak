"""Bake two periodic turbulence fields and a two-channel water-slope lookup for the shaders."""
from pathlib import Path
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Resources"
OUT.mkdir(exist_ok=True, parents=True)
size = 512
random = np.random.default_rng(6719)
def noise(n):
    grid = random.standard_normal((n,n))
    axis = np.arange(size) * n / size
    i = axis.astype(int)
    u = axis - i
    u = u*u*u*(u*(u*6-15)+10)
    def interp(a):
        return a[:,i]*(1-u) + a[:,(i+1)%n]*u
    return interp(interp(grid).T).T
def fractal(start, end, gain):
    f = sum(noise(2**k) * gain**(k-start) for k in range(start,end))
    return (f-f.mean())/f.std()
def slope(f, axis):
    v = np.roll(f,1,axis) - np.roll(f,-1,axis)
    return v / v.std()
water = fractal(3,8,.47)
channels = (fractal(2,9,.57), fractal(3,9,.65), slope(water,1),slope(water,0))
pixels = np.clip(np.stack(channels,2)*46+127.5,0,255).astype('uint8')
Image.fromarray(pixels).save(OUT/'Roughness.png')
