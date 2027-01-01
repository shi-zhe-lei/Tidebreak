"""Generate repeatable linear material data for the hydrofoil using only the standard library.

The three 2048x1024 atlases hold eight tiled 512x512 swatches. Rows in shader UV order:
carbon, drawn aluminium, titanium, rubber / lacquer, ceramic, glass, hot ceramic.
Alpha always carries data. Import with mipmaps, sRGB and transparency disabled.
"""
from math import cos, sin, sqrt, tau, exp
from pathlib import Path
from random import Random
from struct import pack
from zlib import compress, crc32

OUT = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Resources"
N = 512
rng = Random(32731)


def write(name, data, width=N, height=N):
    """Pack raw RGBA channels as PNG scanlines, with the first row at the UV origin."""
    def chunk(tag, buf):
        return pack(">I", len(buf)) + tag + buf + pack(">I", crc32(tag + buf))
    rows = b"".join(b"\0"+data[4*y*width:4*(y+1)*width] for y in reversed(range(height)))
    head = pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    (OUT / f"{name}.png").write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", head) +
        chunk(b"IDAT", compress(rows, 7)) + chunk(b"IEND", b""))


def byte(v):
    return min(255, max(0, int(v + .5)))


def laminate():
    # Metallic, perceptual roughness, clear coat, directional streak response.
    params = [(18, 94, 96, 61), (234, 83, 16, 206), (214, 103, 23, 88), (0, 216, 0, 0),
              (5, 76, 235, 0), (8, 114, 129, 0), (0, 36, 255, 0), (172, 124, 14, 39)]
    color, detail, masks = [bytearray(N*N*32) for _ in range(3)]
    for index, (metal, rough, coat, brush) in enumerate(params):
        heights = [0.] * (N*N)
        streak = [rng.gauss(0, .65) for _ in range(N)]
        for y in range(N):
            for x in range(N):
                i = y*N+x
                grain = rng.gauss(0, .27)
                if index == 0:
                    # Two-over-two twill, with finer filaments running along each strand.
                    u, v = (x+y)/32, (x-y)/32
                    t = u if (int(u//1)+int(v//1))%4 < 2 else v
                    grain = .95*abs(sin(t*tau/2))+.093*cos(t*tau*7)+grain*.14-.56
                elif index == 1:
                    grain += streak[x]*(.73+.26*cos((x+3*y)*tau/N))
                elif index == 2:
                    grain += .29*cos((x-y)*tau*54/N)+.18*sin(x*tau*119/N)
                elif index == 3:
                    grain += .32*cos(x*tau*64/N)*cos(y*tau*64/N)
                elif index in (4, 5, 6):
                    grain = grain*(.23 if index!=6 else .038)
                else:
                    grain += .42*cos(x*tau*8/N)+.21*sin((x+y)*tau*3/N)
                heights[i] = grain
        for y in range(N):
            for x in range(N):
                i = y*N+x
                p = 4*((index//4*N+y)*N*4+(index%4)*N+x)
                h = heights[i]
                dx = heights[y*N+(x-1)%N]-heights[y*N+(x+1)%N]
                dy = heights[((y-1)%N)*N+x]-heights[((y+1)%N)*N+x]
                value = 228+h*(45 if index==0 else 18)
                hot = index==7
                oxide = 18*sin(tau*(x+2*y)/N) if hot else 0
                color[p:p+4] = bytes((byte(value+oxide),byte(value),byte(value-oxide),byte(195+49*h) if hot else 0))
                detail[p:p+4] = bytes((byte(128+70*dx),byte(128+70*dy),byte(rough-34*h),byte(252+54*min(h,0))))
                masks[p:p+4] = bytes((metal,coat,byte(128+104*h),brush))
    for key, values in zip(("Laminate","LaminateDetail","LaminateMask"), (color,detail,masks)):
        write(key,values,N*4,N*2)


def film():
    # Hydrophobic beads and tails in RGB. Independent chipped paint mask in alpha.
    h = [0.]*(N*N)
    scratches = [0.]*(N*N)
    for _ in range(560):
        px, py = rng.randrange(N),rng.randrange(N)
        r = 1.1+6*rng.random()**4
        for y in range(-int(r+1),int(r*4)):
            for x in range(-int(r+1),int(r+1)):
                i = (py+y)%N*N+(px+x)%N
                drop = sqrt(max(0,1-((x/r)**2+(y/(1.22*r))**2)))
                tail = max(0,1-abs(x)/(.19*r))*.35*exp(-.76*abs(y)/r)
                h[i] = max(h[i],drop,tail)
    for _ in range(56):
        px,py = rng.randrange(N),rng.randrange(N)
        slope = rng.uniform(-.16,.16)
        for strand in range(rng.randint(2,6)):
            dx = rng.uniform(-9,9)
            length = rng.randrange(33,207)
            width = rng.uniform(.7,2.7)
            for y in range(length):
                x = px+dx+y*slope+sin(y*.09)*.46+rng.uniform(-.43,.43)
                w = width*sin(tau*.5*y/length)**.45
                for j in range(int(x)-3,int(x)+4):
                    i = (py+y)%N*N+j%N
                    scratches[i] = max(scratches[i],min(1,w-abs(j-x)+.4)*rng.uniform(.61,1))
    data = bytearray()
    for i, z in enumerate(h):
        y, x = divmod(i,N)
        dx = h[y*N+(x-1)%N]-h[y*N+(x+1)%N]
        dy = h[(i-N)%(N*N)]-h[(i+N)%(N*N)]
        data.extend((byte(128+dx*179),byte(128+dy*179),byte(z*255),byte(scratches[i]*255)))
    write("SprayFilm",data)


if __name__ == "__main__":
    laminate()
    film()
