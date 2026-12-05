"""Gera o icone do Pegasus Cursor a partir da arte original do EasyWork.

Uso: python tools/make_icon.py
Saida: src/PegasusCursor/Resources/pegasus.ico e assets/icon.png
"""

from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "assets" / "pegasus.png"
ICO = ROOT / "src" / "PegasusCursor" / "Resources" / "pegasus.ico"
PNG = ROOT / "assets" / "icon.png"
SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)
SCALE = 4


def compose(size: int) -> Image.Image:
    canvas = Image.new("RGBA", (size * SCALE, size * SCALE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(canvas)
    pad = round(size * SCALE * 0.02)
    draw.ellipse(
        (pad, pad, size * SCALE - pad - 1, size * SCALE - pad - 1),
        fill=(13, 17, 23, 255),
        outline=(48, 54, 61, 255),
        width=max(1, round(size * SCALE / 22)),
    )

    art = Image.open(ART).convert("RGBA")
    inner = round(size * SCALE * 0.62)
    art = art.resize((inner, inner), Image.LANCZOS)
    offset = ((size * SCALE - inner) // 2, (size * SCALE - inner) // 2)
    canvas.alpha_composite(art, offset)
    return canvas.resize((size, size), Image.LANCZOS)


def main() -> None:
    frames = [compose(size) for size in SIZES]
    frames[-1].save(
        ICO,
        format="ICO",
        sizes=[(size, size) for size in SIZES],
        append_images=frames[:-1],
    )
    compose(256).save(PNG)
    print(f"icone: {ICO}")
    print(f"png:   {PNG}")


if __name__ == "__main__":
    main()
