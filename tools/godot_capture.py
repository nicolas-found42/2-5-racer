"""Draw using Metal without a window on macOS, or Vulkan on a private Linux display."""

import os
import socket
import subprocess
import sys
import tempfile
import threading


def drain(listener):
    with listener.accept()[0] as client:
        while client.recv(65536):
            pass


def main():
    engine, *args = sys.argv[1:]
    with socket.socket() as listener, tempfile.TemporaryDirectory() as saves:
        if sys.platform == "darwin":
            # The 4.8 editor hosts a windowless Metal layer when it has a debugger connection.
            listener.bind(("127.0.0.1", 0))
            listener.listen(1)
            threading.Thread(target=drain, args=(listener,), daemon=True).start()
            address = f"tcp://127.0.0.1:{listener.getsockname()[1]}"
            cmd = [engine, "--embedded", "--remote-debug", address, "--wid", "1", "--editor-pid", str(os.getpid())]
        else:
            cmd = ["xvfb-run", "-a", engine, "--display-driver", "x11", "--rendering-driver", "vulkan"]
        env = dict(os.environ, RACER_SAVE_DIR=saves, RACER_MUTE="1", SDL_VIDEO_DRIVER="dummy", SDL_AUDIO_DRIVER="dummy")
        return subprocess.run([*cmd, "--audio-driver", "Dummy", "--path", "csharp/godot", *args], env=env, timeout=int(os.environ.get("RACER_CAPTURE_TIMEOUT", "180"))).returncode


if __name__ == "__main__":
    sys.exit(main())
