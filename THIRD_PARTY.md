# Sources and asset provenance

- Adapted project: https://github.com/cora-lee/colex/pull/1 ; base commit `43eec9f555b7d80303d2755f3cf67566803736f1`.
- Course starter: https://github.com/kommanderpi/studentstarter . No claim that this snapshot is an unmodified starter.
- `Tools/external-assets.json` lists exact upstream paths, versions and checksums for large unchanged meshes. Existing Unity metadata is retained.
- Unity package versions and transitive dependencies are in Packages/manifest.json and packages-lock.json.
- Browser fallback uses @mediapipe/tasks-vision 0.10.14 and pose_landmarker_lite float16 v1 from their upstream CDNs.
- New DesignedUI illustrations were generated/adapted during the team's UI design workflow. Audio was supplied by the project owner (BGM.mp3, Jump.mp3, Acorn.mp3), with generated countdown tones.
- This repository does not grant a new license for third-party models, artwork, audio or dependencies. Preserve their upstream terms; confirm redistribution rights before public release.

- Default recognition: Google MediaPipe 0.10.35, Pose Landmarker Full float16 v1; versioned URL and SHA-256 in `Tracking/model.json`. Python 3.12 and OpenCV capture the local camera.
- The earlier upstream YOLO path was removed on December 6 to align recognition with the course MediaPipe requirement.
- API reference: https://developers.google.com/edge/api/mediapipe/python/mp/tasks/vision/PoseLandmarker
