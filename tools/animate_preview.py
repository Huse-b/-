"""Make a compact animation preview from the very same shipped skin layers."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import math

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'dist'/'WhaleGirl-motion.gif'
S = 420
skin = ROOT/'skins'/'deepseek-chan'
images = {p.stem:Image.open(p).convert('RGBA').resize((S,S), Image.Resampling.LANCZOS) for p in skin.glob('*.png') if p.stem != 'preview'}
background = Image.new('RGBA',(S,S),'#eff5ff')
draw = ImageDraw.Draw(background)
for y in range(10,S,19):
    for x in range(10,S,19):
        draw.ellipse((x,y,x+1,y+1),fill='#dde8fa')
draw.ellipse((43,62,377,396),outline='#dce8fb',width=1)
draw.ellipse((13,32,407,426),outline='#e1ebfc',width=1)
shadow = Image.new('RGBA',(S,S))
ImageDraw.Draw(shadow).ellipse((93,358,347,383),fill=(91,129,184,35))
background.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(8)))
frames=[]
for i in range(52):
    canvas = background.copy()
    character = Image.new('RGBA',(S,S))
    left = i in {4,5,6,12,13,14,20,21,22,30,31,32,33,34}
    right = i in {8,9,10,16,17,18,24,25,26,30,31,32,33,34}
    expression = 'happy' if 30 <= i <= 43 else ('blink' if i in (47,48) else 'face')
    for name in ('tail','body',expression,'keyboard','left-down' if left else 'left-up','right-down' if right else 'right-up'):
        character.alpha_composite(images[name])
    y = -round(2*math.sin(i/52*math.pi*2)) - (3 if 30 <= i <= 34 else 0)
    canvas.alpha_composite(character,(0,y))
    if 20 <= i <= 48:
        overlay=Image.new('RGBA',(S,S))
        d=ImageDraw.Draw(overlay)
        progress=(i-20)/29
        for j in range(6):
            px=135+j*29+math.sin(progress*5+j)*14
            py=335-progress*(110+j*6)
            r=3+(j%3)*2
            alpha=int(180*(1-progress))
            d.ellipse((px-r,py-r,px+r,py+r),fill=(203,239,255,int(alpha*.24)),outline=(111,176,231,alpha),width=1)
        canvas.alpha_composite(overlay)
    frames.append(canvas.convert('RGB'))
OUT.parent.mkdir(parents=True,exist_ok=True)
frames[0].save(OUT,save_all=True,append_images=frames[1:],duration=75,loop=0,optimize=True,disposal=2)
print(f'Animated preview built: {OUT} ({OUT.stat().st_size:,} bytes)')
