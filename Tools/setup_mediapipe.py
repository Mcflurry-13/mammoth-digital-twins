#!/usr/bin/env python3
"""Create a local MediaPipe environment and restore the checksum-pinned model."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import urllib.request
import venv

ROOT = Path(__file__).resolve().parents[1]

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--model-only', action='store_true')
    args = ap.parse_args()
    if not args.model_only:
        if sys.version_info < (3, 10):
            raise SystemExit('Use Python 3.12 (tested) or a MediaPipe-supported Python version >= 3.10.')
        env = ROOT / '.venv'
        if not (env / 'pyvenv.cfg').exists():
            venv.EnvBuilder(with_pip=True).create(env)
        python = env / ('Scripts/python.exe' if sys.platform == 'win32' else 'bin/python')
        subprocess.run([str(python), '-m', 'pip', 'install', '-r', str(ROOT / 'Tracking/requirements.txt')], check=True)
    manifest = json.loads((ROOT / 'Tracking/model.json').read_text())
    path = ROOT / 'Tracking/pose_landmarker_full.task'
    if path.exists():
        data = path.read_bytes()
    else:
        with urllib.request.urlopen(manifest['url'], timeout=120) as response:
            data = response.read()
    if hashlib.sha256(data).hexdigest() != manifest['sha256'] or len(data) != manifest['bytes']:
        raise SystemExit('MediaPipe model checksum mismatch; existing files were not overwritten.')
    if not path.exists():
        path.write_bytes(data)
    print('MediaPipe environment/model ready. Open Mammoth_UI_Design.unity and enter camera setup.')

if __name__ == '__main__':
    main()
