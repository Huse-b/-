"""Copy final deliverables into a NEW user-selected directory, without overwrites."""
from pathlib import Path
import argparse
import shutil

ROOT=Path(__file__).resolve().parents[1]


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('directory',help='A new, non-existing output directory')
    args=parser.parse_args()
    target=Path(args.directory).expanduser().resolve()
    if target.exists():raise SystemExit(f'Refusing to overwrite existing output directory: {target}')
    artifacts={
        'WhaleGirl-Windows.zip':ROOT/'dist'/'WhaleGirl-Windows.zip',
        'WhaleGirl-preview.html':ROOT/'dist'/'WhaleGirl-preview.html',
        'WhaleGirl-BongoCat-skin.zip':ROOT/'dist'/'WhaleGirl-BongoCat-skin.zip',
        'WhaleGirl-native-skin.zip':ROOT/'dist'/'WhaleGirl-native-skin.zip',
        'WhaleGirl-source.zip':ROOT/'dist'/'WhaleGirl-source.zip',
        'WhaleGirl-motion.gif':ROOT/'dist'/'WhaleGirl-motion.gif',
        'WhaleGirl-desktop.png':ROOT/'dist'/'reports'/'preview-desktop.png',
        'WhaleGirl-mobile.png':ROOT/'dist'/'reports'/'preview-mobile.png',
        'Deepseek-Chan.png':ROOT/'skins'/'deepseek-chan'/'preview.png',
        'skin-test-results.json':ROOT/'dist'/'reports'/'skin-test-results.json',
        'web-test-results.json':ROOT/'dist'/'reports'/'web-test-results.json',
        'release-test-results.json':ROOT/'dist'/'reports'/'release-test-results.json',
        'SHA256SUMS.json':ROOT/'dist'/'SHA256SUMS.json',
        'README.md':ROOT/'README.md',
        'SOURCES.md':ROOT/'SOURCES.md',
        'VERIFICATION.md':ROOT/'VERIFICATION.md',
    }
    missing=[str(p) for p in artifacts.values() if not p.is_file()]
    if missing:raise SystemExit('Missing deliverables: '+', '.join(missing))
    target.mkdir(parents=True,exist_ok=False)
    for name,source in artifacts.items():shutil.copyfile(source,target/name)
    print(f'Exported {len(artifacts)} files to {target}')
    for name in artifacts:print(f'  {name}: {(target/name).stat().st_size:,} bytes')

if __name__=='__main__':main()
