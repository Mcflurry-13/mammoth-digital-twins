# DIGIPHANT_SETUP — MediaPipe edition (December 6, 2026)

## Requirements and installation

- Unity **6000.6.10f1**.
- **Python 3.12** recommended and tested on Apple Silicon macOS. MediaPipe-supported Python >= 3.10 may work; other platforms need their own validation.
- Webcam, three players visible side by side, network for first-time packages/models.

From the repository root:

```sh
python3 Tools/restore_assets.py
python3 Tools/setup_mediapipe.py
```

Check `python3 --version` first: use `python3.12` in the setup command if another incompatible Python is your default. Setup creates a project-local `.venv`, installs `Tracking/requirements.txt`, and restores the MediaPipe Full float16 v1 model with the checksum in `Tracking/model.json`. Never rename or substitute an ONNX file for this `.task` model. `Tracking/requirements-lock-macos-arm64.txt` records the tested dependency versions. Neither the model nor `.venv` belongs in Git.

## Open the actual game

1. Add this repository root to Unity Hub and open with 6000.6.10f1.
2. Open `Assets/Scenes/Mammoth_UI_Design.unity`. Do not generate a new demo scene.
3. Press Play → Start adventure → camera setup. Unity automatically starts the local **MediaPipe** Python bridge. No browser is needed for the default path.
4. Allow camera access for the Python process if macOS asks. Stop other applications using the camera. This is separate from Unity's earlier webcam permission.
5. Stand in the left, center and right preview zones. Keep shoulders and wrists visible, hands lowered and apart, and hold still for calibration.
6. Continue through the tutorial and countdown.

| Player | Action | Game effect |
|---|---|---|
| Pink / left | Lower or raise hands | Slow down / speed up |
| Blue / center | Lean shoulders left or right | Steer |
| Lilac / right | Raise both hands | Jump |
| Lilac / right | Open hands then clap | Grab nearby acorn |

Low acorn: clap nearby. High acorn: jump, then clap. Early empty attempts are silent; MISS is shown only after passing an uncollected acorn. Existing gesture thresholds and gameplay/UI rules are retained.

## How recognition works

MediaPipe Pose Landmarker Full → 33 raw body landmarks + camera preview → authenticated loopback HTTP → Unity landmark adapter → existing `MammothGestureMapping` → game.

The adapter mirrors the coordinates once to match the displayed preview and converts selected MediaPipe points to the existing skeleton overlay indices. This index conversion does not use another recognition model. Unity no longer loads or runs YOLO, ONNX or the Inference Engine package. Camera frames remain in memory and are not uploaded or saved.

The service starts only when the camera component is enabled, exits when disabled, and also exits if its Unity parent stops or requests cease. Each play session uses an available loopback port and temporary token. Missing/stale frames clear tracking and disarm gestures rather than replaying the last action.

## Troubleshooting

- **Setup required**: run `python3.12 Tools/setup_mediapipe.py` from this project root.
- **No camera / access denied**: permit Python camera access in macOS settings, close competing camera applications, return Home and re-enter setup.
- **Two players in one zone**: that zone deliberately stays untracked. Spread out so each player's shoulders are clearly inside a different zone.
- **Slow first start**: allow package/model loading and font-cache initialization to finish. Subsequent runs reuse the local cache.
- **Keyboard preview**: `W/S` speed, `A/D` steer, `Space` jump, `E` grab, `Esc/P` pause. This is not a live gesture test.
- Standalone builds are not verified by this change. The bridge and `.venv` must be alongside the project's Assets folder for the default editor setup; plan a separate installer for distributed builds.

## Optional older browser path

The existing `Use browser camera` fallback also uses MediaPipe, with its older JavaScript mapping. It is not the default and its gesture tuning is not identical to the current C# mapping. For a performance use the default Python MediaPipe path above.

If needed: run `python3 -m http.server 8080 --bind 127.0.0.1` at the repo root, choose the browser camera button, and open http://localhost:8080/Web/index.html. It fetches Tasks Vision 0.10.14 and Pose Landmarker Lite v1 and sends local state to port 8765. Exit the Python camera mode before using it.

## Checks

```sh
python3 -m unittest discover -s Tracking -v
.venv/bin/python Tracking/pose_bridge.py --self-test
python3 Tools/restore_assets.py --verify
```

On Windows use `.venv\Scripts\python.exe` instead. The model self-test processes an empty image and does not open a camera.

Unity menu: `Mammoth > MediaPipe > Verify landmark adapter and grab regression`.
Editor check reports are written inside `Library/MammothDiagnostics`, so they do not require the author's folder layout.

For a reproducible diagnostic without opening a camera, developers may set `COLEX_MEDIAPIPE_TEST_IMAGE` to an absolute image path before launching Unity. This still runs the real MediaPipe model, but the status explicitly identifies diagnostic-image input. Unset this variable for normal play. Sample images are not bundled.

Original reference tests: `python3 -m unittest discover -s Handoff -v`.
Core tests: `bash Tools/core-tests/run.sh` with Mono installed.

Live three-person framing, clap sensitivity and operating-system camera permission still need an on-site test; automated checks do not replace that performance.
