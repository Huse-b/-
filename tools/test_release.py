"""Verify shipped archives and the real BongoCat PNG compatibility interface."""
from pathlib import Path, PurePosixPath
from io import BytesIO
import hashlib
import json
import struct
import zipfile
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
DIST=ROOT/'dist'


def verify_archive(path):
    archive=zipfile.ZipFile(path)
    assert archive.testzip() is None, f'CRC error: {path.name}'
    for name in archive.namelist():
        p=PurePosixPath(name)
        assert not p.is_absolute() and '..' not in p.parts and '\\' not in name, f'Invalid archive path: {name}'
    return archive


def main():
    with verify_archive(DIST/'WhaleGirl-Windows.zip') as archive:
        exe=archive.read('WhaleGirl/WhaleGirl.exe')
        assert exe[:2]==b'MZ'
        pe=struct.unpack_from('<I',exe,0x3c)[0]
        assert exe[pe:pe+4]==b'PE\0\0'
        assert struct.unpack_from('<H',exe,pe+24+68)[0]==2, 'Must be a GUI subsystem executable'
        for skin_name in ('deepseek-chan','whale-girl'):
            folder='WhaleGirl/skins/'+skin_name+'/'
            skin=json.loads(archive.read(folder+'skin.json'))
            assert len(skin['layers'])==10
            for relative in skin['layers'].values():
                image=Image.open(BytesIO(archive.read(folder+relative)))
                assert image.size==(640,640) and image.mode=='RGBA'
                assert all(image.getpixel(point)[3]==0 for point in ((0,0),(639,0),(0,639),(639,639)))
        folder='WhaleGirl/skins/deepseek-chan/'
        for pose in ('front','side','back','singing'):
            image=Image.open(BytesIO(archive.read(folder+pose+'.png')))
            assert image.size==(640,640) and image.mode=='RGBA' and image.getbbox()
        assert 'original ownership' in archive.read(folder+'ARTWORK.txt').decode()
        assert 'WhaleGirl/WhaleGirl.exe.config' in archive.namelist()
    with verify_archive(DIST/'WhaleGirl-BongoCat-skin.zip') as archive:
        config=json.loads(archive.read('config.json'))
        assert config['mode']==5 and config['custom']['mouse'] is False
        groups=config['custom']['keyContainers']
        assert len(groups)==3
        refs=[config['custom']['background']]
        for group in groups:
            refs.append(group['defaultImage'])
            for key in group['keys']:
                refs.append(key['image'])
                assert key['keyCodes'] and all(isinstance(v,int) for v in key['keyCodes'])
        for relative in refs:
            image=Image.open(BytesIO(archive.read(relative)))
            assert image.size==(612,352) and image.mode=='RGBA', f'Fixed upstream viewport mismatch: {relative}'
        left={v for key in groups[1]['keys'] for v in key['keyCodes']}
        right={v for key in groups[2]['keys'] for v in key['keyCodes']}
        assert set(map(ord,'QWERTASDFGZXCVB12345')) <= left
        assert set(map(ord,'YUIOPHJKLNM67890')) <= right
        assert {13,32} <= left and {13,32} <= right, 'Enter and Space must drive BOTH hands'
        assert 'LICENSE.txt' in archive.namelist() and 'UPSTREAM-MIT-LICENSE.txt' in archive.namelist()
        assert 'original ownership' in archive.read('ARTWORK.txt').decode()
    with verify_archive(DIST/'WhaleGirl-native-skin.zip') as archive:
        manifest=json.loads(archive.read('deepseek-chan/skin.json'))
        assert manifest['id']=='deepseek-chan' and len(manifest['layers'])==10
        assert 'deepseek-chan/ARTWORK.txt' in archive.namelist()
        for relative in manifest['layers'].values():
            assert Image.open(BytesIO(archive.read('deepseek-chan/'+relative))).size==(640,640)
    with verify_archive(DIST/'WhaleGirl-source.zip') as archive:
        names=archive.namelist()
        for file in ('desktop/Program.cs','desktop/KeyboardHook.cs','desktop/LayeredSurface.cs','desktop/deepseek-chan.ico','skins/whale-girl/skin.json','skins/deepseek-chan/skin.json','skins/deepseek-chan/ARTWORK.txt','references/deepseek-chan-reference.jpg','tools/prepare_reference_skin.py','web/pet.js','tools/build_release.py','tests/CoreTests.cs','LICENSE','SOURCES.md','VERIFICATION.md'):
            assert 'deepseek-whale-pet/'+file in names, f'Source missing {file}'
        assert not any('/node_modules/' in name or '/dist/' in name for name in names)
        reference=archive.read('deepseek-whale-pet/references/deepseek-chan-reference.jpg')
        assert hashlib.sha256(reference).hexdigest()=='072dc90182c15f8bd56957aa0debc825b995b315a1d270a13413c18812a6871f'
    report={'passed':True,'archives':{},'checks':['CRC and archive paths','Windows PE GUI executable','both native skins and 20 runtime PNGs','four transparent reference poses','native default skin package','BongoCat mode-5 viewport and key mapping','reference artwork provenance','complete source with unchanged reference hash']}
    for name in ('WhaleGirl-Windows.zip','WhaleGirl-BongoCat-skin.zip','WhaleGirl-native-skin.zip','WhaleGirl-source.zip'):
        file=DIST/name
        report['archives'][name]={'bytes':file.stat().st_size,'sha256':hashlib.sha256(file.read_bytes()).hexdigest()}
    (DIST/'reports').mkdir(exist_ok=True)
    (DIST/'reports'/'release-test-results.json').write_text(json.dumps(report,indent=2)+'\n')
    print('PASS: all archive CRCs and paths; Windows GUI executable; both skins and 20 runtime PNGs; four poses and provenance; native skin; BongoCat fixed viewport and both-hand mappings; reproducible source and unchanged reference hash.')

if __name__=='__main__':main()
