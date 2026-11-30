"""Build packages from a hash-verified manual patch payload on Windows.

Requires Python 3.11+, Windows PowerShell and the .NET Framework C# compiler.
Supply the released manual archive's 패치파일 folder plus installer artwork.
Original game files, payloads and artwork are not included in this repository.
Rebuilt executables require separate testing before publication.
"""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import subprocess
import zipfile


def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--payload-root', type=Path, required=True)
    parser.add_argument('--logo', type=Path, required=True)
    parser.add_argument('--icon', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    root = Path(__file__).resolve().parent
    manifest = json.loads((root/'distribution/manifest.json').read_text('utf-8-sig'))
    payload_root = args.payload_root.resolve()
    out = args.output.resolve()
    if out.exists():
        parser.error('Use a new output directory.')
    for row in manifest['files']:
        path = (payload_root/row['path']).resolve()
        if not path.is_relative_to(payload_root) or not path.is_file() or sha(path) != row['patched']:
            parser.error('Missing or mismatched payload file: '+row['path'])
    if not args.logo.is_file() or not args.icon.is_file():
        parser.error('Both artwork files are required.')
    work = out/'build'
    shutil.copytree(root/'installer', work)
    shutil.copy2(args.logo, work/'InstallerLogo.jpg')
    shutil.copy2(args.icon, work/'InstallerIcon.ico')
    with zipfile.ZipFile(work/'payload.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for row in manifest['files']:
            archive.write(payload_root/row['path'], row['path'])
    powershell = shutil.which('pwsh') or shutil.which('powershell.exe')
    if not powershell:
        raise RuntimeError('PowerShell was not found.')
    subprocess.run([powershell, '-NoProfile', '-File', str(work/'Build.ps1'),
                    '-OutputDirectory', str(work/'compiled')], check=True)
    exe = work/'compiled/트릭 × 트릭 한국어 패치 v1.0.0.exe'
    automatic = out/'TrickTrick_Korean_Patch_v1.0.0.zip'
    manual = out/'TrickTrick_Korean_Patch_Manual_v1.0.0.zip'
    with zipfile.ZipFile(automatic, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        archive.write(exe, exe.name)
        archive.write(root/'distribution/automatic.txt', 'README.txt')
        archive.write(root/'THIRD_PARTY_NOTICES.txt', '제3자_라이선스_고지.txt')
    prefix = '트릭 × 트릭 한국어 패치 (수동)/'
    with zipfile.ZipFile(manual, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for row in manifest['files']:
            archive.write(payload_root/row['path'], prefix+'패치파일/'+row['path'])
        archive.write(root/'distribution/manual.txt', prefix+'README.txt')
        archive.write(root/'THIRD_PARTY_NOTICES.txt', prefix+'제3자_라이선스_고지.txt')
    for path in (manual, automatic):
        with zipfile.ZipFile(path) as archive:
            if archive.testzip() is not None:
                raise RuntimeError('Archive verification failed: '+path.name)
    (out/'SHA256SUMS.txt').write_text(''.join(sha(path)+'  '+path.name+'\n'
                                            for path in (manual, automatic)), 'utf-8')


if __name__ == '__main__':
    main()
