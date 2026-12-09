#!/usr/bin/env python3
"""Gera a arte da mao alada usada no cursor de link (pointer/hand).

Uso:
    python tools/make_hand.py [origem.png] [--preview /tmp/opencode/hand-preview.png]

Origem padrao:
    assets/pegasus-hand-source.png

Saida:
    assets/pegasus-hand.png  (64x64, RGBA, arte branca, fundo transparente)

Como a origem e um upscale suave de pixel-art (blocos de ~12-13 px), o alpha
nao pode ser salvo como a luminosidade crua: isso manteria o halo borrado.
O caminho usado aqui e:

1. alpha = max(r, g, b), zerando ruido < 8;
2. a forma e quantizada no meio-cinza (128) antes do downscale. Assim o filtro
   de area (BOX) integra os blocos de pixel-art, e nao a rampa de blur;
3. recorta o conteudo inteiro (mao + os dois tracinhos de movimento), reduz
   por area para 60x46 preservando a proporcao e centraliza em 64x64 com
   2 px de margem (a largura e o lado limitante);
4. uma curva de contraste no alpha (64..192) deixa as bordas nitidas sem
   serrilhar;
5. os dois tracinhos, por serem finos, recebem um piso de alpha para nao
   sumirem quando o app reduz o cursor para 32 px.

Hotspot: ponta do dedo indicador estendido = topo do componente principal da
mao (ignorando os dois tracinhos). No canvas 64x64 ele fica em (43.43, 9.00),
ou seja, fracoes (0.6785, 0.1406). O valor e recalculado a cada execucao e
impresso no final.
"""

from __future__ import annotations

import argparse
from collections import deque
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
DEFAULT_SOURCE = ROOT / "assets" / "pegasus-hand-source.png"
OUTPUT = ROOT / "assets" / "pegasus-hand.png"

CANVAS = 64
MARGIN = 2
CONTENT = CANVAS - 2 * MARGIN  # 60 px no lado limitante

NOISE_FLOOR = 8
SHAPE_LEVEL = 128
ALPHA_BLACK = 64
ALPHA_WHITE = 192

# Os tracinhos tem ~17-18 px no canvas 64; qualquer componente bem menor que
# o corpo principal e um deles.
STROKE_MAX_PIXELS = 64
STROKE_MIN_ALPHA = 200


def luminance(image: Image.Image) -> Image.Image:
    """max(r, g, b), em escala de cinza."""
    red, green, blue = image.convert("RGB").split()
    return ImageChops.lighter(ImageChops.lighter(red, green), blue)


def alpha_from_luminance(image: Image.Image) -> Image.Image:
    """Luminosidade com piso de ruido; a arte e branca, entao alpha = brilho."""
    return luminance(image).point(lambda value: 0 if value < NOISE_FLOOR else value)


def shape_mask(alpha: Image.Image) -> Image.Image:
    """Borda visivel da arte (meio-cinza) usada para recorte e geometria."""
    return alpha.point(lambda value: 255 if value >= SHAPE_LEVEL else 0)


def top_run(mask: Image.Image, bbox: tuple[int, int, int, int]) -> tuple[int, int]:
    """Corrida horizontal mais larga na linha mais alta do componente principal.

    Os dois tracinhos comecam bem abaixo da ponta, entao a linha superior do
    bbox pertence sempre a mao. A corrida mais larga dessa linha e a ponta.
    """
    y = bbox[1]
    pixels = mask.load()
    runs: list[tuple[int, int]] = []
    start: int | None = None
    for x in range(bbox[0], bbox[2]):
        if pixels[x, y] and start is None:
            start = x
        elif not pixels[x, y] and start is not None:
            runs.append((start, x - 1))
            start = None
    if start is not None:
        runs.append((start, bbox[2] - 1))
    if not runs:
        raise RuntimeError("nao encontrei a ponta da mao")
    return max(runs, key=lambda run: run[1] - run[0])


def components(alpha: Image.Image) -> list[list[tuple[int, int]]]:
    """Componentes conexos (8-vizinhos) de alpha > 0."""
    width, height = alpha.size
    pixels = alpha.load()
    seen = [[False] * width for _ in range(height)]
    found: list[list[tuple[int, int]]] = []

    for y in range(height):
        for x in range(width):
            if pixels[x, y] == 0 or seen[y][x]:
                continue
            queue = deque([(x, y)])
            seen[y][x] = True
            points: list[tuple[int, int]] = []
            while queue:
                cx, cy = queue.popleft()
                points.append((cx, cy))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if dx == 0 and dy == 0:
                            continue
                        if not (0 <= nx < width and 0 <= ny < height):
                            continue
                        if pixels[nx, ny] and not seen[ny][nx]:
                            seen[ny][nx] = True
                            queue.append((nx, ny))
            found.append(points)

    found.sort(key=len, reverse=True)
    return found


def build_asset(source_path: Path) -> tuple[Image.Image, dict[str, object]]:
    source = Image.open(source_path)
    alpha = alpha_from_luminance(source)
    mask = shape_mask(alpha)
    bbox = mask.getbbox()
    if bbox is None:
        raise RuntimeError("a imagem de origem nao tem conteudo visivel")

    cropped_mask = mask.crop(bbox)
    source_width = bbox[2] - bbox[0]
    source_height = bbox[3] - bbox[1]

    # Lado limitante: largura. Mantem a proporcao (o arredondamento da altura
    # custa menos de 0.3%) e deixa 2 px de margem em cada lado.
    scale = CONTENT / source_width
    target_width = CONTENT
    target_height = max(1, round(source_height * scale))
    offset_x = (CANVAS - target_width) // 2
    offset_y = (CANVAS - target_height) // 2

    # Downscale por area dos blocos ja quantizados; depois nitidez no alpha.
    small = cropped_mask.resize(
        (target_width, target_height), Image.Resampling.BOX
    )
    small = small.point(
        lambda value: 0
        if value < ALPHA_BLACK
        else 255
        if value > ALPHA_WHITE
        else round((value - ALPHA_BLACK) * 255 / (ALPHA_WHITE - ALPHA_BLACK))
    )

    canvas = Image.new("L", (CANVAS, CANVAS), 0)
    canvas.paste(small, (offset_x, offset_y))

    # Reforca apenas os tracinhos (componentes pequenos e separados da mao).
    groups = components(canvas)
    if len(groups) < 3:
        raise RuntimeError("os dois tracinhos nao sobreviveram ao downscale")
    stroke_groups = [group for group in groups[1:] if len(group) <= STROKE_MAX_PIXELS]
    if len(stroke_groups) < 2:
        raise RuntimeError("esperava dois tracinhos separados da mao")
    pixels = canvas.load()
    for group in stroke_groups:
        for x, y in group:
            pixels[x, y] = max(pixels[x, y], STROKE_MIN_ALPHA)

    # Piso de ruido tambem no alpha final: nada de pontinhos < 8.
    canvas = canvas.point(lambda value: 0 if value < NOISE_FLOOR else value)

    rgba = Image.new("RGBA", (CANVAS, CANVAS), (255, 255, 255, 0))
    rgba.putalpha(canvas)

    # Hotspot: centro da ponta do dedo no canvas final. Usa a geometria real
    # do resize (largura e altura separadas, como o PIL fez).
    tip_start, tip_end = top_run(mask, bbox)
    tip_source_x = (tip_start + tip_end + 1) / 2
    tip_source_y = bbox[1]
    hotspot_x = offset_x + (tip_source_x - bbox[0]) * target_width / source_width
    hotspot_y = offset_y + (tip_source_y - bbox[1]) * target_height / source_height

    info = {
        "source_bbox": bbox,
        "content_bbox": canvas.getbbox(),
        "target": (target_width, target_height),
        "offset": (offset_x, offset_y),
        "hotspot": (hotspot_x, hotspot_y),
        "stroke_sizes": [len(group) for group in stroke_groups],
    }
    return rgba, info


def draw_checker(width: int, height: int, cell: int = 32) -> Image.Image:
    """Xadrez escuro/claro para provar transparencia."""
    image = Image.new("RGB", (width, height), (34, 37, 43))
    draw = ImageDraw.Draw(image)
    light = (88, 94, 105)
    dark = (34, 37, 43)
    for y in range(0, height, cell):
        for x in range(0, width, cell):
            if (x // cell + y // cell) % 2 == 0:
                draw.rectangle((x, y, x + cell - 1, y + cell - 1), fill=light)
            else:
                draw.rectangle((x, y, x + cell - 1, y + cell - 1), fill=dark)
    return image


def font(size: int) -> ImageFont.ImageFont:
    try:
        return ImageFont.truetype("DejaVuSans.ttf", size)
    except OSError:
        return ImageFont.load_default(size=size)


def make_preview(asset: Image.Image, hotspot: tuple[float, float], path: Path) -> None:
    panel = 512
    gap = 16

    def panel_with_art(image: Image.Image) -> Image.Image:
        background = draw_checker(panel, panel)
        enlarged = image.resize((panel, panel), Image.Resampling.NEAREST)
        background.paste(enlarged, (0, 0), enlarged)
        return background

    left = panel_with_art(asset)  # 64 -> 512 (8x)
    small = asset.resize((32, 32), Image.Resampling.BOX)
    right = panel_with_art(small)  # 32 -> 512 (16x, nearest)

    # Marca o hotspot na arte 64x64 (o preview esta em 8x).
    draw = ImageDraw.Draw(left)
    hx = round(hotspot[0] * 8)
    hy = round(hotspot[1] * 8)
    draw.line((hx - 10, hy, hx + 10, hy), fill=(255, 64, 64), width=2)
    draw.line((hx, hy - 10, hx, hy + 10), fill=(255, 64, 64), width=2)
    draw.ellipse((hx - 14, hy - 14, hx + 14, hy + 14), outline=(255, 64, 64), width=1)

    title_font = font(18)
    small_font = font(15)
    canvas = Image.new(
        "RGB", (panel * 2 + gap, 44 + panel + 34), (16, 18, 22)
    )
    draw = ImageDraw.Draw(canvas)
    draw.text(
        (12, 10),
        "assets/pegasus-hand.png - 64x64 @ 8x nearest",
        font=title_font,
        fill=(230, 236, 243),
    )
    draw.text(
        (panel + gap + 12, 10),
        "como fica no cursor - 32x32 @ 16x nearest",
        font=title_font,
        fill=(230, 236, 243),
    )
    canvas.paste(left, (0, 40))
    canvas.paste(right, (panel + gap, 40))
    draw.text(
        (12, 40 + panel + 8),
        f"xadrez = transparente | hotspot ({hotspot[0]:.1f}, {hotspot[1]:.1f})",
        font=small_font,
        fill=(160, 170, 184),
    )
    draw.text(
        (panel + gap + 12, 40 + panel + 8),
        "32 px: menor versao do tema Xcursor",
        font=small_font,
        fill=(160, 170, 184),
    )

    path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(path, optimize=True)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "source",
        nargs="?",
        default=str(DEFAULT_SOURCE),
        help="PNG de origem (padrao: %(default)s)",
    )
    parser.add_argument(
        "--preview",
        default=None,
        help="tambem grava um preview de conferencia nesse caminho",
    )
    args = parser.parse_args()

    source_path = Path(args.source)
    if not source_path.exists():
        raise SystemExit(
            f"origem nao encontrada: {source_path}\n"
            "passe o caminho da arte como argumento"
        )

    asset, info = build_asset(source_path)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    asset.save(OUTPUT, optimize=True)

    hotspot_x, hotspot_y = info["hotspot"]
    print(f"asset:   {OUTPUT} ({asset.width}x{asset.height}, {asset.mode})")
    print(f"origem:  {source_path}")
    print(f"bbox:    {info['source_bbox']} -> conteudo {info['content_bbox']}")
    print(f"escala:  {info['target'][0]}x{info['target'][1]} em offset {info['offset']}")
    print(f"hotspot: ({hotspot_x:.3f}, {hotspot_y:.3f})")
    print(f"fracoes: ({hotspot_x / CANVAS:.4f}, {hotspot_y / CANVAS:.4f})")
    print(f"tracinhos: {info['stroke_sizes']} px")

    if args.preview:
        preview_path = Path(args.preview)
        make_preview(asset, (hotspot_x, hotspot_y), preview_path)
        print(f"preview: {preview_path}")


if __name__ == "__main__":
    main()
