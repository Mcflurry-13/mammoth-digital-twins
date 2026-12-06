# MediaPipe migration checks — December 6, 2026

- MediaPipe 0.10.35 with Pose Landmarker Full loaded and ran inference on an empty image successfully in the normal macOS graphics environment; no camera used in that test.
- Positive-image inference: Google's public pose sample produced one person with all 33 landmarks; this is not a live three-person test.
- Six Python bridge tests passed (including platform-safe parent checks): all 33 points preserved, confidence handling, incomplete-pose rejection, stale/failing frames cleared.
- Unity compiled the new adapter and passed the landmark tests: correct mirroring, three role zones, missing wrists, ambiguous zones and stale/repeated packets.
- Unity grab/jump regression passed: caught acorn stays collected; early grabs stay silent; passed acorn produces one MISS.
- Removed the active YOLO/ONNX model reference, model restore entry and Unity Inference Engine dependency. Ten unchanged art assets remain recoverable from the pinned source.
- Existing gameplay mapping, UI, route, audio and scoring were retained. Live three-person gesture performance and standalone builds still require validation.

## Fresh public GitHub ZIP check

- Downloaded the public repository ZIP without Git credentials into a separate folder. Restored all ten art assets and created a new project-local Python 3.12 environment with the documented setup commands.
- Unity 6000.6.10f1 imported and compiled the downloaded project on Apple Silicon macOS.
- The actual game setup automatically launched the Python bridge. Google's public pose sample passed through real MediaPipe inference, authenticated HTTP, Unity mapping and a 640×427 preview. Returning Home stopped the child process. No live camera was used for this reproducible transport check.
- Full-run editor regression passed: intro, four tutorial actions, countdown, pause/resume, normal/mud/ice movement, collection/jump events, finish, results and replay reset (`FULL_RUN_OK`). This harness prepares/bakes its test scene and uses deterministic input; it does not certify live three-person performance.
- Fixed Home unnecessarily starting capture and made editor diagnostic output project-relative (`Library/MammothDiagnostics`). Added a Windows-safe parent check; Windows execution and standalone builds remain unverified.
- Full run used suppressed score persistence; no test leaderboard records are shipped.

## Previous project-file checks (historical)

December 4, 2026

- Packaging: all current Unity runtime/editor source, scenes, UI/audio and mappings copied from the latest working project; no gameplay edits made for this snapshot.
- External assets: downloaded all 11 omitted assets from the pinned Cora commit, verified sizes and SHA-256 successfully (45.6 MB restored). .meta files retained in Git.
- Core C# behavior: 26 tests passed using the installed Unity Mono toolchain.
- Historical Python reference: 14 tests passed after restoring missing `handoff.py` from the matching local v3 MappingLab. The original `settings.py` and `signals.py` matched that source byte-for-byte. No pip dependencies required.
- Prior cave route regression: early grab silent; collected acorn produces no subsequent MISS; passing an uncollected acorn produces one MISS. Synthetic input, not a three-person performance.
- A fresh Unity import/playthrough on another machine and live three-person performance are not certified by this packaging check. Camera permission and local calibration must be checked at the venue.
- Video and process-document links are intentionally left for the team to supply separately; this upload covers project files only.
