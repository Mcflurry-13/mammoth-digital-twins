#!/usr/bin/env python3
"""Restore pinned upstream assets without changing existing, different files."""
import argparse
import hashlib
import json
from pathlib import Path
import urllib.request
import urllib.parse
import concurrent.futures

ROOT = Path(__file__).resolve().parents[1]

def digest(data):
    return hashlib.sha256(data).hexdigest()

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--verify', action='store_true', help='Verify only; never download')
    args = ap.parse_args()
    manifest = json.loads((ROOT / 'Tools/external-assets.json').read_text())
    def restore(entry):
        path = (ROOT / entry['path']).resolve()
        if ROOT not in path.parents:
            raise ValueError('Invalid manifest path')
        if path.exists():
            if digest(path.read_bytes()) != entry['sha256']:
                raise ValueError('Different local file; refusing to overwrite: ' + entry['path'])
            return 'OK ' + entry['path']
        if args.verify:
            raise FileNotFoundError('Missing: ' + entry['path'])
        url = 'https://raw.githubusercontent.com/{}/{}/{}'.format(
            manifest['repository'], manifest['commit'], urllib.parse.quote(entry['path']))
        with urllib.request.urlopen(url, timeout=120) as response:
            data = response.read()
        if len(data) != entry['bytes'] or digest(data) != entry['sha256']:
            raise ValueError('Downloaded checksum mismatch: ' + entry['path'])
        path.parent.mkdir(parents=True, exist_ok=True)
        # Exclusive create prevents overwriting files created during download.
        with path.open('xb') as output:
            output.write(data)
        return 'RESTORED ' + entry['path']
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        for result in pool.map(restore, manifest['files']):
            print(result)
    print('All {} pinned assets verified.'.format(len(manifest['files'])))

if __name__ == '__main__':
    main()
