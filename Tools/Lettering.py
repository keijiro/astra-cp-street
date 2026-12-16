"""Typeset the neon and enamel glyph atlas and generate repeatable material noise."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
from scipy.ndimage import gaussian_filter
from glob import glob

root = Path("Assets/AfterRain")
glyphs = "夢じゃない夜の果てでここにいるまたどか空酒猫珈琲電気街食堂階段路地星月光温泉湯営業中東京南口出口危険高圧注意横丁薬局音楽喫茶休憩所深海風雨駅花園新宿区配管立入禁止荘号室北閉店ラーメンコンビニ" + "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-./+▲◆"
assert len(glyphs) <= 160
cell = 160
sheet = Image.new("L", (16 * cell, 10 * cell))
draw = ImageDraw.Draw(sheet)
jp = ImageFont.truetype(glob("/System/Library/Fonts/*ック W3.ttc")[0], 130)
en = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 158)
for i, char in enumerate(glyphs):
    font = en if char.isascii() else jp
    a,b,c,d = draw.textbbox((0,0), char, font=font)
    x, y = (i%16)*cell, (i//16)*cell
    draw.text((x+(cell-c-a)/2,y+(cell-b-d)/2),char, font=font, fill=255)
Image.merge("RGB",(sheet, sheet.filter(ImageFilter.GaussianBlur(6)),sheet.filter(ImageFilter.GaussianBlur(19)))).save(root / "Type.png")

rng = np.random.default_rng(702)
def noise(size):
    v = gaussian_filter(rng.normal(size=(1024,1024)),size,mode="wrap")
    return v/v.std()

channels = [noise(21)*.69+noise(7)*.32+noise(2)*.2+noise(.6)*.12,
            noise((1.8,8))*.76+noise((.5,3))*.32,noise(3)*.7+noise(.4)*.4]
Image.fromarray(np.clip(128+np.stack(channels,2)*52,0,255).astype('uint8')).save(root / "Patina.png")
