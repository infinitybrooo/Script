"""Pone la maqueta aprobada y la captura de la aplicación lado a lado, a escala 1:1.

Uso: python tools/Compare-Mockup.py MAQUETA.png APP.png SALIDA.png [--title-offset 36] [--diff]
"""

import argparse
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

HEADER = 48
GAP = 24
BACKGROUND = (128, 128, 128)
BAR_TEXT = "barra de título de Windows (no incluida en la captura)"
TOLERANCE = 16  # Diferencia por canal a partir de la cual un píxel cuenta como distinto.


def font(size, bold=False):
    try:
        return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), size)
    except OSError:
        return ImageFont.load_default(size)


def centered(draw, box, text, face, fill):
    left, top, right, bottom = draw.textbbox((0, 0), text, font=face)
    x = box[0] + (box[2] - box[0] - (right - left)) / 2 - left
    y = box[1] + (box[3] - box[1] - (bottom - top)) / 2 - top
    draw.text((x, y), text, font=face, fill=fill)


def place(mockup, app, offset):
    """Devuelve la captura tal como se compara y la altura de la barra añadida."""
    # Solo una captura que es exactamente el área cliente de la maqueta se baja bajo la barra de título.
    if offset <= 0 or app.height != mockup.height - offset:
        return app, 0
    framed = Image.new("RGB", (app.width, app.height + offset), (48, 48, 52))
    framed.paste(app, (0, offset))
    centered(ImageDraw.Draw(framed), (0, 0, app.width, offset), BAR_TEXT, font(13), (230, 230, 230))
    return framed, offset


def side_by_side(mockup, app):
    width = mockup.width + GAP + app.width
    canvas = Image.new("RGB", (width, HEADER + max(mockup.height, app.height)), BACKGROUND)
    draw = ImageDraw.Draw(canvas)
    for x, image, label in ((0, mockup, "MAQUETA APROBADA"), (mockup.width + GAP, app, "APLICACIÓN")):
        draw.rectangle((x, 0, x + image.width - 1, HEADER - 1), fill=(20, 20, 24))
        centered(draw, (x, 0, x + image.width, HEADER), label, font(22, True), (255, 255, 255))
        canvas.paste(image, (x, HEADER))
    return canvas


def difference(mockup, app, bar):
    """Mapa de diferencias (en magenta) y porcentaje de píxeles distintos, sin contar la barra añadida."""
    size = (max(mockup.width, app.width), max(mockup.height, app.height) - bar)
    a = mockup.crop((0, bar, size[0], bar + size[1]))
    b = app.crop((0, bar, size[0], bar + size[1]))
    red, green, blue = ImageChops.difference(a, b).split()
    strongest = ImageChops.lighter(ImageChops.lighter(red, green), blue)
    mask = strongest.point(lambda value: 255 if value > TOLERANCE else 0)
    # Lo que solo existe en una de las dos imágenes siempre es distinto.
    shared = (min(mockup.width, app.width), min(mockup.height, app.height) - bar)
    outside = Image.new("L", size, 255)
    outside.paste(0, (0, 0, *shared))
    mask = ImageChops.lighter(mask, outside)
    faded = Image.blend(a.convert("L").convert("RGB"), Image.new("RGB", size, (255, 255, 255)), 0.6)
    faded.paste((230, 0, 150), (0, 0), mask)
    percent = 100 * mask.histogram()[255] / (size[0] * size[1])
    return faded, percent


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Compara la maqueta aprobada con una captura de la aplicación.")
    parser.add_argument("mockup", metavar="MAQUETA.png", type=Path)
    parser.add_argument("app", metavar="APP.png", type=Path)
    parser.add_argument("output", metavar="SALIDA.png", type=Path)
    parser.add_argument("--title-offset", type=int, default=36, help="altura de la barra de título en la maqueta")
    parser.add_argument("--diff", action="store_true", help="genera además SALIDA-diff.png y el porcentaje distinto")
    args = parser.parse_args()
    if args.output.resolve() in (args.mockup.resolve(), args.app.resolve()):
        parser.error("la salida no puede ser una de las imágenes de entrada")

    mockup = Image.open(args.mockup).convert("RGB")
    app, bar = place(mockup, Image.open(args.app).convert("RGB"), args.title_offset)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    side_by_side(mockup, app).save(args.output, "PNG")
    print(f"Comparación: {args.output.resolve()}")
    if app.size != mockup.size:
        print(f"Aviso: tamaños distintos, maqueta {mockup.width}x{mockup.height} y aplicación {app.width}x{app.height}.")
    if args.diff:
        image, percent = difference(mockup, app, bar)
        target = args.output.with_name(args.output.stem + "-diff.png")
        image.save(target, "PNG")
        print(f"Diferencias: {target.resolve()}")
        print(f"Píxeles distintos: {percent:.2f} % (tolerancia {TOLERANCE} por canal)")


if __name__ == "__main__":
    main()
