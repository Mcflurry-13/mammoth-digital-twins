import unittest
from types import SimpleNamespace
from pose_bridge import LatestFrame, serialize_poses, parent_is_running
from unittest.mock import patch

class BridgeTests(unittest.TestCase):
    def test_windows_parent_check_never_sends_a_termination_signal(self):
        with patch('pose_bridge.os.name', 'nt'), patch('pose_bridge.os.kill') as kill:
            self.assertTrue(parent_is_running(123))
            kill.assert_not_called()

    def test_missing_unix_parent_stops_bridge(self):
        with patch('pose_bridge.os.name', 'posix'), patch('pose_bridge.os.kill', side_effect=ProcessLookupError):
            self.assertFalse(parent_is_running(123))

    def test_keeps_all_33_points_unmirrored_and_uses_both_confidences(self):
        point = SimpleNamespace(x=.2, y=.6, visibility=.9, presence=.7)
        person = serialize_poses([[point] * 33])[0]
        self.assertEqual(person['x'], [.2]*33)
        self.assertEqual(person['confidence'], [.7]*33)

    def test_rejects_incomplete_pose(self):
        self.assertEqual(serialize_poses([[]]), [])

    def test_stale_frames_do_not_leave_a_player_tracked(self):
        frames = LatestFrame()
        frames.publish([{'x': [.1]*33}], b'jpeg')
        self.assertTrue(frames.packet(now=frames.updated+.1)['running'])
        stale = frames.packet(now=frames.updated+.6)
        self.assertFalse(stale['running'])
        self.assertEqual(stale['people'], [])
        self.assertEqual(stale['jpegBase64'], '')

    def test_camera_failure_clears_frame_and_tracking(self):
        frames = LatestFrame()
        frames.publish([{}], b'jpeg')
        frames.fail('denied')
        self.assertEqual(frames.packet()['status'], 'denied')
        self.assertFalse(frames.packet()['running'])
        self.assertEqual(frames.packet()['people'], [])

if __name__ == '__main__': unittest.main()
