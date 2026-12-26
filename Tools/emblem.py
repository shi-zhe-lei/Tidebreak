"""Rasterise the three planes from Marks.Flagship at desktop icon resolution."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageColor

size = 2048
root = Path(__file__).resolve().parents[1]
canvas = Image.new("RGBA", (size, size))
pen = ImageDraw.Draw(canvas)
border = 56
pen.rounded_rectangle((border, border, size - border, size - border), radius=424, fill="#071930")
mask = canvas.getchannel("A")


def colour(a, b, t):
    lo, hi = ImageColor.getrgb(a), ImageColor.getrgb(b)
    return tuple(round(x+(y-x)*t) for x, y in zip(lo, hi))


for y in range(size):
    pen.line((0, y, size, y), fill=colour("#124871", "#03132a", y / size))
pen.polygon([(0,1580),(2048,1152),(2048,2048),(0,2048)],fill="#072741")
pen.polygon([(0,1740),(2048,1312),(2048,2048),(0,2048)],fill="#04182f")
pen.polygon([(0,1832),(2048,1404),(2048,2048),(0,2048)],fill="#092c4b")


def plane(points, tint):
    pen.polygon([(round(235+x*1186),round(370+y*1186)) for x,y in points],fill=tint)


plane([(0,.79),(.79,0),(.53,.78)],"#e1ff41")
plane([(.63,.79),(.85,.11),(1.14,.67),(.86,.79)],"#fafff5")
plane([(.12,.87),(.87,.87),(1.31,.68),(1.04,1)],"#60efff")
plane([(.12,.87),(.87,.87),(1.04,1)],"#23bdde")
canvas.putalpha(mask)
canvas.resize((1024,1024),Image.Resampling.LANCZOS).save(root / "Assets/Tidebreak/Icon.png")
