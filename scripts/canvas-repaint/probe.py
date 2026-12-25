"""The parts of run.sh that need more than shell: making the test image, painting while capturing
the screen, and comparing the captures. Run through run.sh, which sets the environment."""

import math
import os
import random
import subprocess
import sys
import threading
import time
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

POINTER_HZ = 250
STROKE_SPEED = 1200  # logical pixels per second
AUTOSCROLL_MARGIN = 60  # strokes stay this far inside the viewport, or the view scrolls
TOLERANCE = 24  # above the soft blend between two checkerboard squares, below a visible line
MIN_LINE = 24  # consecutive pixels that count as a line


def make_image(path):
    """Thin lines and one-pixel noise on white, where a shift by a single pixel shows."""
    width, height = 3000, 2200
    rng = np.random.default_rng(1)
    image = Image.new("RGB", (width, height), (250, 250, 250))
    draw = ImageDraw.Draw(image)
    for _ in range(1200):
        x, y = rng.integers(0, width), rng.integers(0, height)
        dx, dy = rng.integers(-400, 400, 2)
        color = tuple(int(c) for c in rng.integers(0, 120, 3))
        draw.line([x, y, x + dx, y + dy], fill=color, width=int(rng.integers(1, 6)))
    pixels = np.asarray(image).copy()
    pixels[700:1300, 1000:2000] = np.where(rng.random((600, 1000, 1)) < 0.5, 10, 245)
    Image.fromarray(pixels).save(path, compress_level=1)


def capture(path):
    """Saves the outer session's screen, which shows the inner session's real output."""
    from gi.repository import Gio, GLib

    flags = Gio.DBusConnectionFlags.AUTHENTICATION_CLIENT | Gio.DBusConnectionFlags.MESSAGE_BUS_CONNECTION
    bus = Gio.DBusConnection.new_for_address_sync(os.environ["CAPTURE_BUS"], flags, None, None)
    read_end, write_end = os.pipe()
    fds = Gio.UnixFDList.new()
    handle = fds.append(write_end)
    os.close(write_end)

    chunks = []

    def read():
        while chunk := os.read(read_end, 1 << 20):
            chunks.append(chunk)

    reader = threading.Thread(target=read, daemon=True)
    reader.start()
    options = {"native-resolution": GLib.Variant("b", True), "include-cursor": GLib.Variant("b", False)}
    reply, _ = bus.call_with_unix_fd_list_sync(
        "org.kde.KWin", "/org/kde/KWin/ScreenShot2", "org.kde.KWin.ScreenShot2", "CaptureWorkspace",
        GLib.Variant("(a{sv}h)", (options, handle)), None, Gio.DBusCallFlags.NONE, 20000, fds, None)
    info = reply.unpack()[0]

    deadline = time.monotonic() + 10
    while sum(map(len, chunks)) < info["stride"] * info["height"] and time.monotonic() < deadline:
        time.sleep(0.005)
    size = (info["width"], info["height"])
    image = Image.frombuffer("RGBA", size, b"".join(chunks), "raw", "BGRA", info["stride"], 1)
    image.convert("RGB").save(path, compress_level=1)
    sys.stdout.flush()
    os._exit(0)  # our copy of the pipe's write end keeps the reader waiting


def paint():
    out = Path(os.environ["OUT"])
    pointer = subprocess.Popen([os.environ["WORK"] + "/pointer"], stdin=subprocess.PIPE, text=True)

    def send(command):
        pointer.stdin.write(command + "\n")
        pointer.stdin.flush()

    def shoot(name):
        subprocess.run([sys.executable, __file__, "capture", str(out / f"{name}.png")], check=True)

    def repaint_all():
        request = out / "full-repaint"
        request.touch()
        while request.exists():
            time.sleep(0.02)
        time.sleep(0.5)

    while not (out / "ready").exists():
        time.sleep(0.05)
    time.sleep(0.2)
    left, top, width, height, _ = map(float, (out / "ready").read_text().split())
    random.seed(int(os.environ["SEED"]))

    def random_point():
        return (random.uniform(left + AUTOSCROLL_MARGIN, left + width - AUTOSCROLL_MARGIN),
                random.uniform(top + AUTOSCROLL_MARGIN, top + height - AUTOSCROLL_MARGIN))

    def drag(start, end):
        steps = max(2, int(math.dist(start, end) / STROKE_SPEED * POINTER_HZ))
        began = time.monotonic()
        for step in range(1, steps + 1):
            x, y = (a + (b - a) * step / steps for a, b in zip(start, end))
            send(f"m {x:.3f} {y:.3f}")
            time.sleep(max(0, began + step / POINTER_HZ - time.monotonic()))

    position = random_point()
    send("m {:.3f} {:.3f}".format(*position))
    time.sleep(0.5)
    repaint_all()
    shoot("0-before")

    for stroke in range(1, int(os.environ["ROUNDS"]) + 1):
        painting = threading.Event()
        painting.set()

        def shoot_while_painting():
            frame = 0
            while painting.is_set():
                shoot(f"{stroke}-during-{frame:03}")
                frame += 1

        shooter = threading.Thread(target=shoot_while_painting)
        shooter.start()
        send("d")
        for _ in range(3):
            target = random_point()
            drag(position, target)
            position = target
        send("u")
        painting.clear()
        shooter.join()
        time.sleep(0.5)
        shoot(f"{stroke}-settled")
        repaint_all()
        shoot(f"{stroke}-full")

    (out / "quit").touch()


def longest_runs(mask):
    """(row, start, length) of the longest run of set pixels, for each row where it makes a line."""
    for row in np.flatnonzero(mask.sum(1) >= MIN_LINE):
        edges = np.flatnonzero(np.diff(np.r_[0, mask[row].astype(np.int8), 0]))
        lengths = edges[1::2] - edges[::2]
        longest = lengths.argmax()
        if lengths[longest] >= MIN_LINE:
            yield int(row), int(edges[2 * longest]), int(lengths[longest])


def compare():
    out = Path(os.environ["OUT"])
    scale = float(os.environ["SCALE"])
    rounds = int(os.environ["ROUNDS"])
    if not (out / f"{rounds}-full.png").exists():
        print("The capture did not finish; see the logs.")
        return 2

    *viewport, app_scale = map(float, (out / "ready").read_text().split())
    if abs(app_scale - scale) > 0.01:
        print(f"The app ran at display scale {app_scale:g} instead of {scale:g}.")
        return 2

    # Stay off the viewport's own edge and the scrollbars that fade in along it.
    left, top, width, height = (v * scale for v in viewport)
    inset = 20 * scale
    area = (slice(int(top + inset), int(top + height - inset)), slice(int(left + inset), int(left + width - inset)))

    def load(name):
        return np.asarray(Image.open(out / f"{name}.png")).astype(np.int16)[area]

    frames = 0
    flagged = []
    before = load("0-before")
    for stroke in range(1, rounds + 1):
        after = load(f"{stroke}-full")
        darkest, lightest = np.minimum(before, after) - TOLERANCE, np.maximum(before, after) + TOLERANCE
        names = sorted(p.stem for p in out.glob(f"{stroke}-during-???.png")) + [f"{stroke}-settled"]
        for name in names:
            frame = load(name)
            wrong = ((frame < darkest) | (frame > lightest)).any(2)
            horizontal, vertical = list(longest_runs(wrong)), list(longest_runs(wrong.T))
            frames += 1
            if not horizontal and not vertical:
                continue
            flagged.append(name)
            Image.fromarray((wrong * 255).astype(np.uint8)).save(out / f"{name}.lines.png")
            for kind, lines in (("horizontal", horizontal), ("vertical", vertical)):
                if lines:
                    at, start, length = max(lines, key=lambda line: line[2])
                    x, y = (start, at) if kind == "horizontal" else (at, start)
                    print(f"{name}: {len(lines)} {kind}, longest {length} px at "
                          f"{x + area[1].start},{y + area[0].start}")
        before = after

    print(f"scale {scale:g}: {frames} frames, {len(flagged)} with lines")
    return 1 if flagged else 0


if __name__ == "__main__":
    command = sys.argv[1]
    if command == "image":
        make_image(sys.argv[2])
    elif command == "capture":
        capture(sys.argv[2])
    elif command == "paint":
        paint()
    elif command == "compare":
        sys.exit(compare())
    else:
        sys.exit(f"unknown command {command}")
