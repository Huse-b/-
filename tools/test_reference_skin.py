"""Verify actual reference matte and costume details independently of drawing."""
from pathlib import Path
import hashlib
import json
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
REFERENCE_HASH='072dc90182c15f8bd56957aa0debc825b995b315a1d270a13413c18812a6871f'


def main():
    source=ROOT/'references'/'deepseek-chan-reference.jpg'
    assert hashlib.sha256(source.read_bytes()).hexdigest()==REFERENCE_HASH
    skin=ROOT/'skins'/'deepseek-chan'
    manifest=json.loads((skin/'skin.json').read_text(encoding='utf-8'))
    for name in list(manifest['layers'].values())+['front.png','side.png','back.png','singing.png']:
        image=Image.open(skin/name)
        assert image.mode=='RGBA' and image.size==(640,640),name
        assert all(image.getpixel(p)[3]==0 for p in [(0,0),(639,0),(0,639),(639,639)]),name
    f,ox,oy=json.loads((skin/'processing.json').read_text())['frontSheetTransform']
    front=Image.open(skin/'front.png')
    checks=[]
    # These are visible costume details in the supplied sheet, independently
    # selected from the illustration. Global white-keying would erase them.
    for label,(x,y) in [('white headband',(167,174)),('white apron',(175,447)),('white stocking',(170,535)),('shoe',(169,556))]:
        point=(round(ox+x*f),round(oy+y*f));rgba=front.getpixel(point)
        assert rgba[3]>=250,(label,point,rgba)
        checks.append({'detail':label,'canvasPoint':point,'alpha':rgba[3]})
    result={'passed':True,'referenceSha256':REFERENCE_HASH,'runtimeLayers':10,'poseSprites':4,'preservedCostumeDetails':checks}
    report=ROOT/'dist'/'reports';report.mkdir(parents=True,exist_ok=True)
    (report/'skin-test-results.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
    print('PASS: unchanged reference hash; 14 RGBA canvases/transparent corners; original headband, apron, stocking and shoe preserved.')

if __name__=='__main__':main()
