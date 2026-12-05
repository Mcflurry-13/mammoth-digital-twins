# Validation — December 4, 2026

- Packaging: all current Unity runtime/editor source, scenes, UI/audio and mappings copied from the latest working project; no gameplay edits made for this snapshot.
- External assets: downloaded all 11 omitted assets from the pinned Cora commit, verified sizes and SHA-256 successfully (45.6 MB restored). .meta files retained in Git.
- Core C# behavior: 26 tests passed using the installed Unity Mono toolchain.
- Historical Python reference: 14 tests passed after restoring missing `handoff.py` from the matching local v3 MappingLab. The original `settings.py` and `signals.py` matched that source byte-for-byte. No pip dependencies required.
- Prior cave route regression: early grab silent; collected acorn produces no subsequent MISS; passing an uncollected acorn produces one MISS. Synthetic input, not a three-person performance.
- A fresh Unity import/playthrough on another machine and live three-person performance are not certified by this packaging check. Camera permission and local calibration must be checked at the venue.
- Video and process-document links are intentionally left for the team to supply separately; this upload covers project files only.
