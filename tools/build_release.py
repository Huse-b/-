"""Build Windows PE/CLR executable, skin packs and a source archive.

Requires Mono mcs on Linux or .NET Framework csc on Windows.
No deployment, installer, registry edits or network access occur here.
"""
from pathlib import Path
import hashlib
import json
import os
import shutil
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DIST = ROOT/'dist'
APP = DIST/'WhaleGirl'


def zip_tree(destination, entries):
    with zipfile.ZipFile(destination,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
        for disk_path, archive_path in entries:
            archive.write(disk_path,str(archive_path))
    print(f'Packed {destination.name}: {destination.stat().st_size:,} bytes')


def build():
    DIST.mkdir(exist_ok=True)
    APP.mkdir(exist_ok=True)
    sources=sorted((ROOT/'desktop').glob('*.cs'))
    compiler=shutil.which('mcs') or shutil.which('csc')
    if not compiler and os.name=='nt':
        for platform in ('Framework64','Framework'):
            candidate=Path(os.environ.get('WINDIR',r'C:\Windows'))/'Microsoft.NET'/platform/'v4.0.30319'/'csc.exe'
            if candidate.exists(): compiler=str(candidate); break
    if not compiler:
        raise SystemExit('Need Mono mcs (Linux) or .NET Framework csc (Windows).')
    prefix='-' if Path(compiler).name.startswith('mcs') else '/'
    args=[compiler, prefix+'target:winexe',prefix+'optimize+',prefix+'platform:anycpu',prefix+'out:'+str(APP/'WhaleGirl.exe'),
          prefix+'win32icon:'+str(ROOT/'desktop'/'deepseek-chan.ico')]
    manifest=ROOT/'desktop'/'app.manifest'
    if manifest.exists(): args.append(prefix+'win32manifest:'+str(manifest))
    args += [prefix+'r:'+name for name in ('System.Windows.Forms.dll','System.Drawing.dll','System.Web.Extensions.dll','System.Core.dll')]
    args += list(map(str,sources))
    subprocess.run(args,check=True,cwd=ROOT)
    if not (APP/'WhaleGirl.exe').read_bytes().startswith(b'MZ'):
        raise SystemExit('Compiler output is not a Windows PE executable.')
    # Both skins share the same runtime interface. Keep the old optional skin
    # for existing saved selections; new installations default to deepseek-chan.
    for skin_name in ('deepseek-chan','whale-girl'):
        skin_target=APP/'skins'/skin_name
        skin_target.mkdir(parents=True,exist_ok=True)
        for file in (ROOT/'skins'/skin_name).iterdir():
            if file.suffix=='.png' or file.name in ('skin.json','ARTWORK.txt'):
                shutil.copyfile(file,skin_target/file.name)
    (APP/'WhaleGirl.exe.config').write_text('<?xml version="1.0" encoding="utf-8"?>\n<configuration><startup useLegacyV2RuntimeActivationPolicy="true"><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.0"/></startup></configuration>\n',encoding='utf-8')
    shutil.copyfile(ROOT/'README.md',APP/'README.md')
    shutil.copyfile(ROOT/'LICENSE',APP/'LICENSE.txt')
    for name in ('SOURCES.md','VERIFICATION.md'):
        if (ROOT/name).exists(): shutil.copyfile(ROOT/name,APP/name)
    entries=[(p,Path('WhaleGirl')/p.relative_to(APP)) for p in sorted(APP.rglob('*')) if p.is_file() and p.name != 'WhaleGirl-preview.html']
    zip_tree(DIST/'WhaleGirl-Windows.zip',entries)
    integration=ROOT/'integrations'/'bongocat-osu'/'skin-package'
    if (integration/'config.json').exists():
        zip_tree(DIST/'WhaleGirl-BongoCat-skin.zip',[(p,p.relative_to(integration)) for p in sorted(integration.rglob('*')) if p.is_file()])
    native_skin=ROOT/'skins'/'deepseek-chan'
    zip_tree(DIST/'WhaleGirl-native-skin.zip',[(p,Path('deepseek-chan')/p.relative_to(native_skin)) for p in sorted(native_skin.rglob('*')) if p.is_file() and (p.suffix=='.png' or p.name in ('skin.json','ARTWORK.txt'))])
    excluded={'dist','node_modules','.git','__pycache__'}
    entries=[]
    for file in sorted(ROOT.rglob('*')):
        relative=file.relative_to(ROOT)
        if file.is_file() and not any(part in excluded for part in relative.parts) and file.suffix not in ('.pyc','.pdb','.mdb','.zip'):
            entries.append((file,Path('deepseek-whale-pet')/relative))
    zip_tree(DIST/'WhaleGirl-source.zip',entries)
    outputs={}
    for file in sorted(DIST.glob('WhaleGirl-*')):
        if file.is_file():outputs[file.name]={'bytes':file.stat().st_size,'sha256':hashlib.sha256(file.read_bytes()).hexdigest()}
    (DIST/'SHA256SUMS.json').write_text(json.dumps(outputs,indent=2)+'\n',encoding='utf-8')
    print('Release built. Native Windows integration still requires Windows desktop smoke testing.')

if __name__=='__main__':build()
