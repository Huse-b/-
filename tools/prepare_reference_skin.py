"""Prepare a desktop skin from the user-provided reference sheet, locally.
Reference artwork retains its original ownership. No image service is used.
"""
from pathlib import Path
from collections import deque
from io import BytesIO
import hashlib
import json
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import cairosvg

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'references'/'deepseek-chan-reference.jpg'
SKIN=ROOT/'skins'/'deepseek-chan'
SIZE=(640,640)


def canvas():
    return Image.new('RGBA',SIZE,(0,0,0,0))


def polygon_mask(size,points,feather=0):
    mask=Image.new('L',size,0)
    ImageDraw.Draw(mask).polygon(points,fill=255)
    return mask.filter(ImageFilter.GaussianBlur(feather)) if feather else mask


def connected_mask(image,threshold=215,sheet_y=0):
    """Remove edge-connected light background; preserve enclosed white lace."""
    rgb=image.convert('RGB');w,h=rgb.size;pixels=rgb.load()
    visited=bytearray(w*h);queue=deque()
    def enqueue(x,y):
        i=y*w+x
        limit=155 if y+sheet_y>=540 else threshold
        if not visited[i] and min(pixels[x,y])>=limit:
            visited[i]=1;queue.append((x,y))
    for x in range(w):enqueue(x,0);enqueue(x,h-1)
    for y in range(h):enqueue(0,y);enqueue(w-1,y)
    while queue:
        x,y=queue.popleft()
        if x:enqueue(x-1,y)
        if y:enqueue(x,y-1)
        if x+1<w:enqueue(x+1,y)
        if y+1<h:enqueue(x,y+1)
    remaining=bytearray(1-v for v in visited);best=[]
    for start in range(w*h):
        if not remaining[start]:continue
        remaining[start]=0;component=[start];queue=deque([start])
        while queue:
            i=queue.popleft();x,y=i%w,i//w
            for j in ((i-1 if x else -1),(i+1 if x+1<w else -1),(i-w if y else -1),(i+w if y+1<h else -1)):
                if j>=0 and remaining[j]:
                    remaining[j]=0;component.append(j);queue.append(j)
        if len(component)>len(best):best=component
    data=bytearray(w*h)
    for i in best:data[i]=255
    return Image.frombytes('L',(w,h),bytes(data))


def extract(sheet,box,bottom_clip=None):
    image=sheet.crop(box).convert('RGBA');mask=connected_mask(image,sheet_y=box[1])
    mask=mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.3))
    if bottom_clip:
        mask=ImageChops.multiply(mask,polygon_mask(image.size,[(x-box[0],y-box[1]) for x,y in bottom_clip]))
    image.putalpha(mask)
    return image


def fitted(image,top=27,height=540):
    bounds=image.getbbox();image=image.crop(bounds);factor=height/image.height
    size=(round(image.width*factor),height);resized=image.resize(size,Image.Resampling.LANCZOS)
    out=canvas();x=(640-size[0])//2;out.alpha_composite(resized,(x,top))
    return out,(factor,x-bounds[0]*factor,top-bounds[1]*factor)


def local_layer(sheet,box,points,transform,stretch=1):
    """Anchor shoulder and extend sleeve, retaining its immediate background."""
    f,ox,oy=transform;patch=sheet.crop(box).convert('RGBA')
    patch.putalpha(polygon_mask(patch.size,[(x-box[0],y-box[1]) for x,y in points],.5))
    patch=patch.resize((round(patch.width*f),round(patch.height*f*stretch)),Image.Resampling.LANCZOS)
    out=canvas();out.alpha_composite(patch,(round(ox+box[0]*f),round(oy+box[1]*f)))
    return out


def face_patch(sheet,source_box,target_box,transform,points):
    patch=sheet.crop(source_box).convert('RGBA');patch.putalpha(polygon_mask(patch.size,points,.65))
    f,ox,oy=transform;out=canvas()
    patch=patch.resize((round((target_box[2]-target_box[0])*f),round((target_box[3]-target_box[1])*f)),Image.Resampling.LANCZOS)
    out.alpha_composite(patch,(round(ox+target_box[0]*f),round(oy+target_box[1]*f)))
    return out


def keyboard():
    keys=''
    for row in range(3):
        for col in range(12):
            x=214+col*17.4+row*1.8;y=463+row*8.3
            color='#e8f5ff' if (row+col)%4 else '#9ed6f6'
            keys+=f'<rect x="{x:.1f}" y="{y:.1f}" width="14.2" height="5.4" rx="1.5" fill="{color}"/>'
    svg=f'''<svg xmlns="http://www.w3.org/2000/svg" width="640" height="640" viewBox="0 0 640 640">
<defs><linearGradient id="k" x2="0" y2="1"><stop stop-color="#53658e"/><stop offset="1" stop-color="#263555"/></linearGradient></defs>
<path d="M207 455Q208 449 216 449H425Q432 449 434 456L450 494Q452 501 442 503H201Q190 503 192 495Z" fill="#1b2b4d" stroke="#192947" stroke-width="2"/>
<path d="M208 452H431L446 492H196Z" fill="url(#k)" stroke="#829bbb" stroke-width="1.8"/>
<path d="M204 497H438" stroke="#79d8ed" stroke-width="2" opacity=".8"/>
{keys}<rect x="262" y="488" width="113" height="4" rx="1.8" fill="#c3e8f6"/><circle cx="424" cy="457" r="2" fill="#97e8fb"/>
</svg>'''
    (SKIN/'keyboard.svg').write_text(svg,encoding='utf-8')
    return Image.open(BytesIO(cairosvg.svg2png(bytestring=svg.encode()))).convert('RGBA')


def compose(layers,face='face',left='left-up',right='right-up'):
    out=canvas()
    for name in ['tail','body',face,'keyboard',left,right]:out.alpha_composite(layers[name])
    return out


def main():
    SKIN.mkdir(parents=True,exist_ok=True);sheet=Image.open(SOURCE).convert('RGB')
    if sheet.size!=(1440,1080):raise ValueError('Expected supplied 1440x1080 reference sheet.')
    front_box=(16,123,375,576)
    front_clip=[(16,123),(375,123),(375,544),(262,544),(255,566),(247,572),(216,574),(204,567),(200,550),(191,551),(189,568),(180,574),(153,574),(145,568),(142,547),(95,550),(16,544)]
    front=extract(sheet,front_box,front_clip);front_layer,local_transform=fitted(front)
    factor,ox,oy=local_transform
    transform=(factor,ox-front_box[0]*factor,oy-front_box[1]*factor)
    poses={'front':front_layer}
    for name,box in [('side',(375,129,683,576)),('back',(688,129,1036,575)),('singing',(1035,114,1432,577))]:
        pose=extract(sheet,box)
        poses[name]=fitted(pose)[0]
    for name,image in poses.items():image.save(SKIN/(name+'.png'),optimize=True)
    layers={'body':front_layer.copy(),'tail':canvas()}
    target=(122,305,272,377)
    neutral_points=[(0,0),(150,0),(150,58),(119,69),(73,72),(28,66),(0,50)]
    layers['face']=face_patch(sheet,target,target,transform,neutral_points)
    # Transfer only expression features; the original face shape and fringe stay.
    def feature(source_box,destination_box,feather=1.8):
        patch=sheet.crop(source_box).convert('RGBA')
        mask=Image.new('L',patch.size,0)
        ImageDraw.Draw(mask).ellipse((1,1,patch.width-2,patch.height-2),fill=255)
        patch.putalpha(mask.filter(ImageFilter.GaussianBlur(feather)))
        f,tx,ty=transform
        patch=patch.resize((round((destination_box[2]-destination_box[0])*f),round((destination_box[3]-destination_box[1])*f)),Image.Resampling.LANCZOS)
        result=canvas()
        result.alpha_composite(patch,(round(tx+destination_box[0]*f),round(ty+destination_box[1]*f)))
        return result
    layers['happy']=layers['face'].copy()
    layers['happy'].alpha_composite(feature((289,875,322,905),(180,346,214,376)))
    blink=layers['face'].copy()
    blink.alpha_composite(feature((435,843,486,884),(123,307,180,355),1.2))
    blink.alpha_composite(feature((508,843,562,884),(213,307,271,355),1.2))
    layers['blink']=blink
    layers['keyboard']=keyboard()
    left_box=(103,394,158,476)
    left_points=[(115,396),(143,395),(151,411),(155,435),(151,463),(143,472),(125,474),(110,466),(105,449),(109,425),(110,411)]
    right_box=(246,394,300,476)
    right_points=[(257,395),(282,397),(290,413),(296,432),(299,452),(292,468),(276,474),(258,471),(249,456),(247,431),(251,412)]
    for label,box,points in [('left',left_box,left_points),('right',right_box,right_points)]:
        layers[label+'-up']=local_layer(sheet,box,points,transform,1.25)
        layers[label+'-down']=local_layer(sheet,box,points,transform,1.42)
    for name,image in layers.items():image.save(SKIN/(name+'.png'),optimize=True)
    compose(layers).save(SKIN/'preview.png',optimize=True)
    icon=front_layer.crop((140,30,500,390)).resize((256,256),Image.Resampling.LANCZOS)
    icon.save(ROOT/'desktop'/'deepseek-chan.ico',format='ICO',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
    compose(layers,'happy','left-down','right-down').save(SKIN/'typing-preview.png',optimize=True)
    mapping={key:key.replace('Up','-up').replace('Down','-down')+'.png' for key in ['tail','body','face','blink','happy','keyboard','leftUp','leftDown','rightUp','rightDown']}
    manifest={'id':'deepseek-chan','name':'Deepseek Chan · 小鲸','width':640,'height':640,'layers':mapping,
              'artwork':{'source':'User-provided Deepseek Chan reference sheet','sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                         'license':'Reference artwork retains its original ownership; excluded from project MIT license.'}}
    (SKIN/'skin.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (SKIN/'ARTWORK.txt').write_text('Deepseek Chan reference artwork supplied by the user.\nVisible sheet credit: @namemily2050; authorship not independently verified.\nProcessing: connected-background removal, pose extraction, expression compositing, anchored arm deformation.\nReference and derived character PNGs retain original ownership and are not relicensed under MIT.\nProject code and new keyboard SVG are MIT licensed. No image-generation service was used.\n',encoding='utf-8')
    metadata={'referenceSha256':manifest['artwork']['sha256'],'size':[640,640],'frontSheetTransform':transform,'layers':{},'poses':list(poses)}
    for name,image in layers.items():metadata['layers'][name]={'bbox':image.getbbox(),'alphaRange':image.getchannel('A').getextrema()}
    (SKIN/'processing.json').write_text(json.dumps(metadata,indent=2)+'\n',encoding='utf-8')
    print('Prepared Deepseek Chan: 10 runtime layers, 4 isolated poses and previews.')

if __name__=='__main__':main()
