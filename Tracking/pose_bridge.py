"""Local MediaPipe Pose Landmarker bridge. No frames are saved or sent off-device."""
import argparse
import base64
import json
import os
from pathlib import Path
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlsplit

ROOT = Path(__file__).resolve().parent
SERVICE = 'colex-mediapipe-pose-v1'
os.environ.setdefault('MPLCONFIGDIR', str(ROOT / '.cache' / 'matplotlib'))
os.environ.setdefault('XDG_CACHE_HOME', str(ROOT / '.cache'))


def serialize_poses(poses):
    # Raw normalized MediaPipe 33-point layout. Unity mirrors x exactly once.
    return [dict(x=[float(p.x) for p in pose], y=[float(p.y) for p in pose],
                 confidence=[min(float(p.visibility), float(p.presence)) for p in pose])
            for pose in poses if len(pose) == 33]


class LatestFrame:
    def __init__(self):
        self.lock = threading.Lock()
        self.frame_id = 0
        self.updated = 0.0
        self.running = False
        self.status = 'Starting MediaPipe camera...'
        self.people = []
        self.jpeg = ''

    def publish(self, people, jpeg, status='MediaPipe camera connected'):
        with self.lock:
            self.frame_id += 1
            self.updated = time.monotonic()
            self.running = True
            self.status = status
            self.people = people
            self.jpeg = base64.b64encode(jpeg).decode('ascii')

    def fail(self, message):
        with self.lock:
            self.running = False
            self.status = message
            self.people = []
            self.jpeg = ''

    def packet(self, now=None):
        with self.lock:
            age = max(0, (time.monotonic() if now is None else now) - self.updated)
            fresh = self.running and age < .5
            return dict(service=SERVICE, frameId=self.frame_id, running=fresh,
                        ageSeconds=age, status=self.status if fresh or not self.running else 'Camera frame is stale',
                        people=self.people if fresh else [], jpegBase64=self.jpeg if fresh else '')


def detector():
    import mediapipe as mp
    from mediapipe.tasks import python
    from mediapipe.tasks.python import vision
    path = ROOT / 'pose_landmarker_full.task'
    if not path.is_file():
        raise RuntimeError('Missing MediaPipe model. Run python3 Tools/setup_mediapipe.py first.')
    return vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
        base_options=python.BaseOptions(model_asset_path=str(path)),
        running_mode=vision.RunningMode.VIDEO,
        # Four permits detecting ambiguous zones (two people in one zone).
        num_poses=4, min_pose_detection_confidence=.5,
        min_pose_presence_confidence=.5, min_tracking_confidence=.5))


def capture(latest, stop, camera):
    cap = None
    try:
        import cv2
        import mediapipe as mp
        with detector() as pose:
            test_image = os.environ.get('COLEX_MEDIAPIPE_TEST_IMAGE', '')
            diagnostic = cv2.imread(test_image) if test_image else None
            if test_image and diagnostic is None:
                raise RuntimeError('Diagnostic image could not be read: ' + test_image)
            if diagnostic is None:
                cap = cv2.VideoCapture(max(0, camera))
                cap.set(cv2.CAP_PROP_FRAME_WIDTH, 960)
                cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 540)
                cap.set(cv2.CAP_PROP_FPS, 30)
                if not cap.isOpened():
                    raise RuntimeError('Camera unavailable. Allow Python camera access, close other camera apps, then retry.')
            previous = 0
            while not stop.is_set():
                ok, frame = (True, diagnostic) if diagnostic is not None else cap.read()
                if not ok:
                    raise RuntimeError('Camera disconnected. Return Home, then start camera setup again.')
                rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
                stamp = max(previous + 1, time.monotonic_ns() // 1_000_000)
                previous = stamp
                result = pose.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb), stamp)
                # Unmirrored JPEG and landmarks; the Unity adapter mirrors both for display.
                preview = cv2.resize(frame, (640, round(640 * frame.shape[0] / frame.shape[1])))
                ok, encoded = cv2.imencode('.jpg', preview, [cv2.IMWRITE_JPEG_QUALITY, 70])
                if ok:
                    latest.publish(serialize_poses(result.pose_landmarks), encoded.tobytes(),
                                   'MediaPipe diagnostic image (no live camera)' if diagnostic is not None
                                   else 'MediaPipe camera connected')
                if diagnostic is not None:
                    stop.wait(.03)
    except Exception as error:
        latest.fail(str(error))
    finally:
        if cap is not None:
            cap.release()


def self_test():
    import numpy as np
    import mediapipe as mp
    with detector() as pose:
        result = pose.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB,
                                               data=np.zeros((480, 640, 3), dtype=np.uint8)), 1)
        print(json.dumps(dict(service=SERVICE, model='pose_landmarker_full',
                              mediapipe=mp.__version__, blankFramePeople=len(result.pose_landmarks),
                              inference='passed', liveCameraTest=False)))


def parent_is_running(pid):
    # Windows os.kill(pid, 0) terminates the process; rely on the idle lease there.
    if not pid or os.name == 'nt':
        return True
    try:
        os.kill(pid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--port', type=int, default=8766)
    ap.add_argument('--camera', type=int, default=0)
    ap.add_argument('--parent', type=int, default=0)
    ap.add_argument('--token', default='')
    ap.add_argument('--self-test', action='store_true')
    args = ap.parse_args()
    if args.self_test:
        self_test()
        return
    if not args.token:
        ap.error('--token is required for local Unity access')
    latest, stop = LatestFrame(), threading.Event()
    last_request = [time.monotonic()]

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *unused):
            pass

        def do_GET(self):
            if self.headers.get('X-CoLex-Token') != args.token:
                self.send_error(403)
                return
            if urlsplit(self.path).path != '/pose':
                self.send_error(404)
                return
            last_request[0] = time.monotonic()
            body = json.dumps(latest.packet(), allow_nan=False).encode()
            self.send_response(200)
            self.send_header('Content-Type', 'application/json')
            self.send_header('Cache-Control', 'no-store')
            self.send_header('Content-Length', str(len(body)))
            self.end_headers()
            try:
                self.wfile.write(body)
            except (BrokenPipeError, ConnectionResetError):
                pass

    server = ThreadingHTTPServer(('127.0.0.1', args.port), Handler)
    server.timeout = .25
    worker = threading.Thread(target=capture, args=(latest, stop, args.camera), daemon=True)
    worker.start()
    try:
        while time.monotonic() - last_request[0] < 30:
            if not parent_is_running(args.parent):
                break
            server.handle_request()
    finally:
        stop.set()
        server.server_close()
        worker.join(timeout=2)


if __name__ == '__main__':
    main()
