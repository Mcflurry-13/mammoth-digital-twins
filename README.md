# The Last Bag of Acorns — Digital Twins

Three teammates control one mammoth across a mountain trail, collecting acorns and reaching camp.

## Open the latest version

**Unity 6000.6.10f1**. Follow [DIGIPHANT_SETUP.md](DIGIPHANT_SETUP.md), restore the pinned assets, then open **Assets/Scenes/Mammoth_UI_Design.unity**. Do not generate a new demo scene: that replaces the designed route/UI with an earlier prototype.

This is the December 6, 2026 MediaPipe revision of the locally revised project, based on [Cora's PR #1](https://github.com/cora-lee/colex/pull/1), commit `43eec9f555b7d80303d2755f3cf67566803736f1`. It includes all current runtime/editor programs, the actual working scene, UI illustrations, audio, mappings, Packages and ProjectSettings. Original large meshes are restored from that pinned commit; the MediaPipe model is restored from its versioned Google URL with a SHA-256 check; their Unity `.meta` files stay in this repository. No recordings, caches, builds, virtual environments or local leaderboard records are included.

## What's implemented

- English menus, three-player setup, tutorial/practice, countdown audio, in-game body mapping, HUD, pause, terrain warnings and results.
- Three-person tracking using **MediaPipe Pose Landmarker Full** in a local Python bridge. Unity retains the tuned C# gesture mapping and camera/skeleton UI. The optional browser path also uses MediaPipe.
- Left player controls speed; center player leans to steer; right player raises both hands to jump and claps to grab.
- Low acorns use grab; elevated acorns use jump then grab. Early empty attempts stay silent; an uncollected acorn reports MISS only after it is passed.
- Ice changes speed/steering; mud slows movement. Results rank by acorns descending, then time ascending.
- Designed UI assets and BGM, jump, acorn and countdown audio.

## Submission links and team information

Team information for the project-files submission:

- Team name: **CoLex**
- Three members' full names: **Cora Lee, Levy Liu, Xiaofan Ma**
- Final three-person performance video: Provided separately by the team; outside this project-files upload
- Process / design document: Provided separately by the team; outside this project-files upload
- Figma: https://www.figma.com/design/m6BN7rNEai3gyDVMUW6MUJ/TDF-Elephant

Each student submits the same team repository URL individually and includes their own name, team name and all three members. If this repository is private, the instructor must be given access before submission.

## Group reflection — draft for team review

**Tested improvement:** We separated an unsuccessful early grab attempt from a genuinely missed acorn. A targeted cave regression using the real route and simulated grab input confirmed that early attempts stay silent, a collected acorn does not immediately trigger MISS, and passing an uncollected acorn emits one MISS. This addresses misleading feedback during collection.

**Remaining limitation:** Real three-person tracking remains sensitive to framing, occlusion, lighting and camera permissions. Keyboard/synthetic regression results do not establish reliable live three-person performance. The browser fallback also uses an older mapping implementation and needs separate calibration/testing; it should not be assumed identical to the latest native path.

## Validation and provenance

Run `python3 Tools/setup_mediapipe.py` with Python 3.12 before opening camera setup. YOLO and Unity Inference Engine have been removed from the current runtime.

See [VALIDATION.md](VALIDATION.md) and [THIRD_PARTY.md](THIRD_PARTY.md). `Handoff/` contains the original Python reference source; `Web/` contains the optional browser implementation. Their historical notes describe older prototype behavior; the setup guide here is authoritative for this snapshot.
