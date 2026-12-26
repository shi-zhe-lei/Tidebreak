"""Bake a compact bilingual alpha atlas. The checked-in atlas suffices for release builds."""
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
for face,(source,letters,height) in enumerate([(args.regular,latin,68),(args.condensed,''.join(c for c in latin if c not in "TIDEBRAK"),120),(args.chinese,han,59),(args.condensed,'TIDEBRAK',360)]):
    font=ImageFont.truetype(str(source),height)
    if face==3:
        face=1
        y+=row+8
        row=0
        x=6
    if face==2:
        font.set_variation_by_axes([750])
    for c in letters:
        left,top,right,bottom=font.getbbox(c,anchor='ls')
        w,h=right-left,bottom-top
        if x+w+8>=page.width:
            x=4
            y+=row+8
            row=0
        if y+h+4>page.height:
            raise RuntimeError('Text atlas is full')
        draw.text((x-left,y-top),c,font=font,anchor='ls',fill='white')
        table.extend(struct.pack('<BHHHHHhhff',face,ord(c),x,y,w,h,left,top,font.getlength(c),height))
        x+=w+8
        row=max(row,h)
page.save(dest/'Letters.png')
(dest/'Metrics.bytes').write_bytes(table)
print(len(han),'CJK and punctuation glyphs;',y+row,'rows used')
