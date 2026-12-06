"""SpriteData.cs icindeki piksel haritalarini PNG olarak onizler ve uygulama simgesini (.ico) uretir.

Kullanim:  python tools/sprite_preview.py
"""
import re
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "src" / "FlappyBird" / "Core" / "SpriteData.cs"

PALETTE = {
    "K": (84, 56, 71, 255),
    "W": (250, 250, 250, 255),
    "L": (253, 233, 106, 255),
    "Y": (247, 184, 41, 255),
    "O": (241, 129, 26, 255),
    "R": (250, 100, 40, 255),
}


def parse_arrays(text):
    arrays = {}
    for m in re.finditer(r"string\[\]\s+(\w+)\s*=\s*\{(.*?)\};", text, re.S):
        rows = re.findall(r'"([^"]*)"', m.group(2))
        arrays[m.group(1)] = rows
    return arrays


def to_image(rows, scale=1):
    w = max(len(r) for r in rows)
    img = Image.new("RGBA", (w, len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in PALETTE:
                img.putpixel((x, y), PALETTE[c])
    if scale != 1:
        img = img.resize((w * scale, len(rows) * scale), Image.NEAREST)
    return img


def main():
    arrays = parse_arrays(SRC.read_text(encoding="utf-8"))
    out = ROOT / "tools" / "preview"
    out.mkdir(exist_ok=True)
    for name, rows in arrays.items():
        widths = {len(r) for r in rows}
        if len(widths) != 1:
            print(f"UYARI: {name} satir genislikleri esit degil: {widths}")
        to_image(rows, 8).save(out / f"{name}.png")

    # Uygulama simgesi: kus orta karesi, kare tuvale ortalanmis.
    bird = to_image(arrays["BirdMid"])
    canvas = Image.new("RGBA", (20, 20), (0, 0, 0, 0))
    canvas.paste(bird, (1, 4))
    sizes = [16, 24, 32, 48, 64, 128, 256]
    big = canvas.resize((256, 256), Image.NEAREST)
    ico = ROOT / "src" / "FlappyBird" / "FlappyBird.ico"
    big.save(ico, sizes=[(s, s) for s in sizes])
    print("tamam:", ", ".join(sorted(arrays)), "->", ico)


if __name__ == "__main__":
    sys.exit(main())
