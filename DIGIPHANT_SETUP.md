# DIGIPHANT_SETUP

## Requirements

- Unity Editor **6000.6.10f1** (use the exact version recorded in ProjectSettings/ProjectVersion.txt).
- Python 3 (standard library only) for restoring assets and optional local web server.
- Internet for the initial pinned asset download and Unity package resolution.
- Webcam with permission to Unity. Three people must fit in the frame with shoulders and wrists visible. Native camera path uses **YOLOv8n-pose**, not MediaPipe. MediaPipe is used only by the optional browser fallback.
- macOS was the development platform; Windows and packaged builds have not been validated for this snapshot.

## Download and restore BEFORE opening Unity

Clone this repository (or download its ZIP and extract it). In a terminal at its root:

```sh
python3 Tools/restore_assets.py
python3 Tools/restore_assets.py --verify
```

The manifest fixes every omitted file to a full upstream commit and SHA-256. The restore command only fetches listed assets and refuses to replace a different existing file. All `.meta` files are committed to preserve GUIDs. Keep the folder structure unchanged. The course starter is https://github.com/kommanderpi/studentstarter ; this adapted game's exact model/mesh versions come from Cora's pinned PR commit, not a moving starter main branch.

## Open and play

1. Unity Hub → Add project from disk → select this repository root (the folder containing Assets, Packages and ProjectSettings).
2. Open with 6000.6.10f1; allow first package resolution, asset import and shader compilation to finish.
3. Open `Assets/Scenes/Mammoth_UI_Design.unity` and press Play.
4. Start adventure → allow camera access → stand side by side. The left/center/right zones on the preview determine roles. Keep hands lowered and apart, and hold still for the 3-second calibration.
5. Continue through the tutorial and ready/countdown screens.

| Player | Action | Effect |
|---|---|---|
| Left (pink) | Lower / raise hands | Slower / faster |
| Center (blue) | Lean shoulders left / right | Steer |
| Right (lilac) | Raise both hands | Jump |
| Right (lilac) | Open hands, then clap | Grab nearby acorn |

Move toward an acorn before clapping. High acorns require a jump followed by a clap. Opening hands again rearms the next clap. Early empty grabs intentionally have no MISS notification. MISS means an acorn has actually been passed without collection.

## Keyboard preview (no camera required)

Select **Keyboard preview** on setup. `W/S`: speed, `A/D`: steering, `Space`: jump, `E`: grab, `Esc/P`: pause. This is a test mode, not proof of live gesture performance.

## Camera troubleshooting / optional browser fallback

If no image appears, stop Play, check System Settings → Privacy & Security → Camera → Unity, close other camera users, and restart the editor if needed. Reopen the same saved scene. Do not delete project assets or reset the scene to repair camera permissions.

For the browser fallback, start this from the repository root:

```sh
python3 -m http.server 8080 --bind 127.0.0.1
```

Choose **Use browser camera** in setup, or set MammothStateReceiver to **Listen**. Open http://localhost:8080/Web/index.html and start its camera. It sends state and a preview thumbnail to Unity on loopback port 8765. Browser dependencies are MediaPipe Tasks Vision 0.10.14 and Google's pose_landmarker_lite float16 version 1; both are downloaded by the page. No local `.task` file is committed. This older fallback is not equivalent to the latest native gesture thresholds; test it separately before a performance.

## Tests

- Unity menu: `Mammoth > Designed UI > Verify grab then jump feedback`.
- Unity menu: `Mammoth > Designed UI > Run full flow integration check` (synthetic controls; not a live performance).
- Original Python reference tests: `cd Handoff` then `python3 -m unittest -v` (no pip dependencies).
- Core C# tests: `bash Tools/core-tests/run.sh` if Mono's `mcs` and `mono` are installed.
- `python3 Tools/restore_assets.py --verify` checks every omitted asset after restoration.

Review tools may write outputs to `../../work/` relative to the project, as in the original workspace. These are development tools; the game does not need that directory. Do not include generated screenshots/recordings or local player records in the submission.
