"""Run PS hand tracking without changing the source project or its wire protocol."""

import argparse
import fcntl
import os
from pathlib import Path
import runpy
import sys


def load_ps(project):
    tracking = project / "HandTracking"
    script = tracking / "hand_tracking.py"
    model = tracking / "hand_landmarker.task"
    if not script.is_file() or not model.is_file():
        raise RuntimeError(f"PS hand_tracking.py or local hand_landmarker.task missing in {tracking}")
    return runpy.run_path(str(script))["main"].__globals__


def check(ps):
    import numpy

    mediapipe = ps["mp"]
    model = ps["MODEL_PATH"]
    vision = mediapipe.tasks.vision
    options = vision.HandLandmarkerOptions(
        base_options=mediapipe.tasks.BaseOptions(model_asset_path=str(model)),
        running_mode=vision.RunningMode.VIDEO, num_hands=1,
        min_hand_detection_confidence=.5, min_hand_presence_confidence=.5,
        min_tracking_confidence=.5,
    )
    with vision.HandLandmarker.create_from_options(options):
        print(f"Local model loads: {model}")
    print(f"Python {sys.version.split()[0]} ({sys.executable})")
    print(f"OpenCV {ps['cv2'].__version__}; MediaPipe {mediapipe.__version__}; NumPy {numpy.__version__}")
    print(f"PS entry point and TCP configuration verified: {ps['UNITY_HOST']}:{ps['UNITY_PORT']}. Camera untouched.")


def run(ps):
    lock_path = Path(f"/tmp/shadowarena-camera-{os.getuid()}.lock")
    with lock_path.open("a+") as lease:
        try:
            fcntl.flock(lease, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError as error:
            raise RuntimeError("Camera reserved by Unity or another PS launcher. Turn off Unity Webcam (C) or close the other Terminal process.") from error

        original_send = ps["send_to_unity"]

        def send(*packet):
            if not original_send(*packet):
                raise RuntimeError("Unity disconnected. Webcam released. Enable PS Webcam and run this command again.")
            return True

        if not ps["connect_unity"]():
            raise RuntimeError("Unity PS input is unavailable. Enter one of the two supported scenes in Play Mode and enable PS Webcam (F6) first.")
        try:
            ps["unity_socket"].settimeout(.65)
            ps["send_to_unity"] = send
            ps["main"]()
        finally:
            ps["send_to_unity"] = original_send
            ps["close_unity"]()


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--check", action="store_true", help="Validate the Python imports and local model without opening a camera")
    args.add_argument("--source", type=Path, default=Path.home() / "Downloads" / "PS")
    options = args.parse_args()
    try:
        ps = load_ps(options.source)
        if options.check:
            check(ps)
        else:
            run(ps)
    except KeyboardInterrupt:
        return 130
    except (ImportError, OSError, RuntimeError, ValueError) as error:
        print(f"PS Hand Tracking: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
