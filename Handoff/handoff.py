"""Create a portable, versioned snapshot; no camera frames or calibration data."""
import hashlib
import io
import json
from datetime import datetime, timezone
from pathlib import Path
import zipfile
from settings import SCHEMA

ROOT=Path(__file__).resolve().parent

def make_bundle(config):
    stamp=datetime.now(timezone.utc).isoformat()
    raw=json.dumps(config,indent=2)+'\n'
    revision=hashlib.sha256(raw.encode()).hexdigest()[:12]
    fields=[dict(key=r[0],group=r[1],label=r[2],default=r[3],minimum=r[4],maximum=r[5],step=r[6],meaning=r[7]) for r in SCHEMA]
    manifest={'format':'mammoth-mapping-handoff','version':3,'exportedAtUtc':stamp,'settingsRevision':revision,
              'stage':'prototype; three-person validation pending; Unity integration not implemented',
              'roles':{'left':'speed','center':'direction','right':'jump_and_grab'},'coordinateSystem':'mirrored image, x right, y down',
              'settings':config,'parameters':fields}
    readme=f'''# Mammoth mapping handoff

Exported: {stamp}
Settings revision: {revision}

This is a snapshot of SAVED settings. It is not a trained model, not a Unity package, and not evidence of a successful three-person test. No camera images or personal calibration values are included.

## Package contents
- settings.json: exact numeric settings; keep names unchanged.
- manifest.json: units/meaning/ranges, roles, version and timestamp.
- signals.py / settings.py: authoritative, dependency-free reference mapping implementation.
- test_signals.py / test_settings.py: reference behavioral tests; run python -m unittest -v.
- UNITY_HANDOFF.md: formulas, rearming, loss behavior and integration options.

## Current gestures
Speed unchanged; raise one hand to steer; raise both hands to jump; visual clap to grab. Old lean and physical-jump settings are obsolete.

## Team workflow
1. Mapping owner: test with three people, change one value at a time, Save & apply, recalibrate, retest, then export.
2. Share this entire ZIP and your test notes with the Unity owner. Keep the revision in your notes.
3. Unity owner: explicitly implement one integration option in UNITY_HANDOFF.md. Copying settings into Assets alone does NOT connect the elephant.
4. Agree how one test-world unit maps to Unity scene scale. Recheck speed, lane spacing and jump height in the actual environment.
5. Calibrate each play session. Keep shoulders and both wrists visible.

Suggested test notes: revision | participants/positions | camera distance | action | expected result | observed result | next change.
'''
    out=io.BytesIO()
    with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED) as z:
        z.writestr('settings.json',raw)
        z.writestr('manifest.json',json.dumps(manifest,indent=2))
        z.writestr('README.md',readme)
        for name in ['signals.py','settings.py','test_signals.py','test_settings.py','UNITY_HANDOFF.md']:
            z.writestr(name,(ROOT/name).read_bytes())
    return out.getvalue(),f'mammoth-mapping-{revision}.zip'
