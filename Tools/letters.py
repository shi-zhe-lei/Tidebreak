"""Bake UI coverage into alpha and large hull digits into red on one linear texture."""
import argparse
from pathlib import Path
import re
import struct
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('regular', type=Path, help='Barlow Bold TTF')
parser.add_argument('condensed', type=Path, help='Barlow Condensed ExtraBold Italic TTF')
parser.add_argument('chinese', type=Path, help='Noto Sans SC variable TTF')
args = parser.parse_args()
dest = root / 'Assets/Tidebreak/Resources'
src = root / 'Assets/Tidebreak/Runtime'
text = ''.join(p.read_text(encoding='utf-8-sig') for p in sorted(src.rglob('*.cs')))
labels = '破潮退潮以前请按两次铃静音航道开始竞速局域网联机剧情空白六秒游隼晴岬群岛切换设置画质速度第一名'
labels += '，。？！「」·—…：／（）《》、×°％＋－～↑↓←→分钟秒联赛最高记录选择岛屿合作队友玩家手机模式'
han = ''.join(sorted({c for c in text+labels if ord(c)>127 and ord(c)<65535}))
latin = ''.join(chr(i) for i in range(32,127))
page = Image.new('RGBA',(2048,2048),(255,255,255,0))
draw = ImageDraw.Draw(page)
draw.rectangle((0,0,18,18),fill='white')
x,y,row = 28,4,20
table = bytearray()
numbers = Image.new('L',page.size)
chinese = Image.new('L',page.size)
for face,source,letters,height in [
    (0,args.regular,latin,68),
    (1,args.condensed,''.join(c for c in latin if c not in 'TIDEBRAK'),120),
    (1,args.condensed,'TIDEBRAK',360),
    (2,args.chinese,han,59),
    (3,args.condensed,'0123456789',800),
]:
    font=ImageFont.truetype(str(source),height)
    gap=4 if face==2 else 6
    if height==360:
        x,y,row=6,y+row+gap,0
    if face==2:
        # Independent green coverage for CJK preserves the large logo and number masks.
        alpha_rows=y+row
        draw=ImageDraw.Draw(chinese)
        x,y,row=6,6,0
    if face==3:
        # Leave space for downsampled mip levels on small windows.
        draw=ImageDraw.Draw(numbers)
        x,y,row,gap=32,32,0,64
    if face==2:
        font.set_variation_by_axes([750])
    for c in letters:
        left,top,right,bottom=font.getbbox(c,anchor='ls')
        w,h=right-left,bottom-top
        if x+w+gap>=page.width:
            x=max(4,gap//2)
            y+=row+gap
            row=0
        if y+h+max(4,gap//2)>page.height:
            raise RuntimeError('Text atlas is full')
        draw.text((x-left,y-top),c,font=font,anchor='ls',fill='white')
        table.extend(struct.pack('<BHHHHHhhff',face,ord(c),x,y,w,h,left,top,font.getlength(c),height))
        x+=w+gap
        row=max(row,h)
page=Image.merge('RGBA',(numbers,chinese,*page.split()[2:]))
page.save(dest/'Letters.png')
(dest/'Metrics.bytes').write_bytes(table)
print(len(han),'CJK and punctuation glyphs;',alpha_rows,'alpha rows;',y+row,'digit rows')
