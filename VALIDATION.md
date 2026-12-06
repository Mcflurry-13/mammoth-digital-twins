# MediaPipe migration checks — December 6, 2026

- MediaPipe 0.10.35 with Pose Landmarker Full loaded and ran inference on an empty image successfully in the normal macOS graphics environment; no camera used in that test.
- Positive-image inference: Google's public pose sample produced one person with all 33 landmarks; this is not a live three-person test.
- Four Python bridge tests passed: all 33 points preserved, confidence handling, incomplete-pose rejection, stale/failing frames cleared.
- Unity compiled the new adapter and passed the landmark tests: correct mirroring, three role zones, missing wrists, ambiguous zones and stale/repeated packets.
- Unity grab/jump regression passed: caught acorn stays collected; early grabs stay silent; passed acorn produces one MISS.
- Removed the active YOLO/ONNX model reference, model restore entry and Unity Inference Engine dependency. Ten unchanged art assets remain recoverable from the pinned source.
- Existing gameplay mapping, UI, route, audio and scoring were retained. Live three-person gesture performance and standalone builds still require validation.

## Previous project-file checks (historical)

December 4, 2026

- Packaging: all current Unity runtime/editor source, scenes, UI/audio and mappings copied from the latest working project; no gameplay edits made for this snapshot.
- External assets: downloaded all 11 omitted assets from the pinned Cora commit, verified sizes and SHA-256 successfully (45.6 MB restored). .meta files retained in Git.
- Core C# behavior: 26 tests passed using the installed Unity Mono toolchain.
- Historical Python reference: 14 tests passed after restoring missing `handoff.py` from the matching local v3 MappingLab. The original `settings.py` and `signals.py` matched that source byte-for-byte. No pip dependencies required.
- Prior cave route regression: early grab silent; collected acorn produces no subsequent MISS; passing an uncollected acorn produces one MISS. Synthetic input, not a three-person performance.
- A fresh Unity import/playthrough on another machine and live three-person performance are not certified by this packaging check. Camera permission and local calibration must be checked at the venue.
- Video and process-document links are intentionally left for the team to supply separately; this upload covers project files only.
