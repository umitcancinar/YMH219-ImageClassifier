"""İki sınıflı sentetik görüntü setini üretir: daire ve kare.

Çalıştırmak için: python3 dataset/generate_shapes.py
Çıktı, bu dosyanın yanındaki daire/ ve kare/ klasörlerine yazılır.
"""

import random
import struct
import zlib
from pathlib import Path

WIDTH = 224
HEIGHT = 224
PER_CLASS = 20
SEED = 219


def write_png(path: Path, pixels: bytearray) -> None:
    if len(pixels) != WIDTH * HEIGHT * 3:
        raise ValueError("piksel tamponu 224x224 RGB olmalı")

    def chunk(tag: bytes, data: bytes) -> bytes:
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
        )

    raw = bytearray()
    stride = WIDTH * 3
    for y in range(HEIGHT):
        raw.append(0)
        raw.extend(pixels[y * stride : (y + 1) * stride])

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", WIDTH, HEIGHT, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    png += chunk(b"IEND", b"")
    path.write_bytes(png)


def blank(color: tuple[int, int, int]) -> bytearray:
    pixel = bytes(color)
    return bytearray(pixel * (WIDTH * HEIGHT))


def put(pixels: bytearray, x: int, y: int, color: tuple[int, int, int]) -> None:
    if x < 0 or y < 0 or x >= WIDTH or y >= HEIGHT:
        return
    index = (y * WIDTH + x) * 3
    pixels[index : index + 3] = bytes(color)


def paint_circle(pixels: bytearray, cx: int, cy: int, radius: int, color: tuple[int, int, int]) -> None:
    r2 = radius * radius
    for y in range(cy - radius, cy + radius + 1):
        for x in range(cx - radius, cx + radius + 1):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r2:
                put(pixels, x, y, color)


def paint_square(pixels: bytearray, left: int, top: int, side: int, color: tuple[int, int, int]) -> None:
    for y in range(top, top + side):
        for x in range(left, left + side):
            put(pixels, x, y, color)


def color(rng: random.Random, light: bool) -> tuple[int, int, int]:
    if light:
        return tuple(rng.randint(210, 255) for _ in range(3))
    return tuple(rng.randint(20, 180) for _ in range(3))


def generate(folder: Path, kind: str, rng: random.Random) -> None:
    folder.mkdir(parents=True, exist_ok=True)
    for index in range(1, PER_CLASS + 1):
        background = color(rng, light=True)
        foreground = color(rng, light=False)
        pixels = blank(background)
        if kind == "daire":
            radius = rng.randint(36, 84)
            cx = rng.randint(radius + 4, WIDTH - radius - 4)
            cy = rng.randint(radius + 4, HEIGHT - radius - 4)
            paint_circle(pixels, cx, cy, radius, foreground)
        else:
            side = rng.randint(64, 150)
            left = rng.randint(4, WIDTH - side - 4)
            top = rng.randint(4, HEIGHT - side - 4)
            paint_square(pixels, left, top, side, foreground)
        write_png(folder / f"{kind}_{index:02d}.png", pixels)


def main() -> None:
    root = Path(__file__).resolve().parent
    rng = random.Random(SEED)
    generate(root / "daire", "daire", rng)
    generate(root / "kare", "kare", rng)


if __name__ == "__main__":
    main()
