"""Build a single-file, offline browser preview from the user-supplied reference skin."""
from pathlib import Path
import base64
import re

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'dist' / 'WhaleGirl-preview.html'

def build():
    html = (ROOT / 'web' / 'index.template.html').read_text(encoding='utf-8')
    html = html.replace('/* INLINE_CSS */', (ROOT/'web'/'style.css').read_text(encoding='utf-8'))
    html = html.replace('/* INLINE_JS */', (ROOT/'web'/'pet.js').read_text(encoding='utf-8'))
    skin = ROOT / 'skins' / 'deepseek-chan'
    def asset(match):
        name = match.group(1)
        raw = (skin / f'{name}.png').read_bytes()
        return 'data:image/png;base64,' + base64.b64encode(raw).decode('ascii')
    def extra(match):
        name = match.group(1)
        raw = (skin / f'{name}.png').read_bytes()
        return 'data:image/png;base64,' + base64.b64encode(raw).decode('ascii')
    def hd_asset(match):
        name = match.group(1)
        files = {
            'front-keyboard-partner': 'front-keyboard-partner.jpg',
            'front-smile': 'front-smile.jpg',
        }
        if name not in files:
            raise ValueError(f'Unknown high-resolution preview asset: {name}')
        raw = (ROOT / 'references' / 'hd-demo' / files[name]).read_bytes()
        return 'data:image/jpeg;base64,' + base64.b64encode(raw).decode('ascii')
    html = re.sub(r'ASSET:([a-z-]+)', asset, html)
    html = re.sub(r'EXTRA:([a-z-]+)', extra, html)
    html = re.sub(r'HD:([a-z-]+)', hd_asset, html)
    assert 'ASSET:' not in html and 'EXTRA:' not in html and 'HD:' not in html and 'INLINE_CSS' not in html and 'INLINE_JS' not in html
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(html, encoding='utf-8')
    app_preview = OUTPUT.parent / 'WhaleGirl' / OUTPUT.name
    app_preview.parent.mkdir(parents=True, exist_ok=True)
    app_preview.write_text(html, encoding='utf-8')
    print(f'Offline preview built: {OUTPUT} ({OUTPUT.stat().st_size:,} bytes)')

if __name__ == '__main__':
    build()
