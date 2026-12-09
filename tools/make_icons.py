"""
Gera os ícones a partir das artes de origem.

Uso:
    python tools/make_icons.py <painel_icone_da_arte.png> <controle_pequeno.png> <saida_dir>

 - icon.png     512x512, cantos arredondados transparentes (ícone do plugin no Dalamud)
 - gamepad.png  256 px de largura, fundo transparente (ícone do emulador minimizado)
"""
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw


def enhance(rgb, scale, h=4):
    """Remove ruído de compressão, amplia com Lanczos e realça bordas de forma moderada."""
    bgr = cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR)
    bgr = cv2.fastNlMeansDenoisingColored(bgr, None, h, h, 5, 15)
    big = cv2.resize(bgr, None, fx=scale, fy=scale, interpolation=cv2.INTER_LANCZOS4)
    blur = cv2.GaussianBlur(big, (0, 0), 1.6 * scale / 2)
    sharp = cv2.addWeighted(big, 1.6, blur, -0.6, 0)
    return cv2.cvtColor(sharp, cv2.COLOR_BGR2RGB)


def make_icon(src, out):
    full = Image.open(src).convert("RGB")
    # painel do ícone dentro da "brand sheet" (cantos fora do tile ficam fora do recorte arredondado)
    tile = np.array(full.crop((47, 52, 375, 380)))
    big = enhance(tile, 4)  # 1312 px
    im = Image.fromarray(big).resize((512, 512), Image.LANCZOS).convert("RGBA")
    m = Image.new("L", (2048, 2048), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, 2047, 2047), radius=372, fill=255)
    im.putalpha(m.resize((512, 512), Image.LANCZOS))
    im.save(out + "/icon.png")
    return im


def make_gamepad(src, out):
    a = np.array(Image.open(src).convert("RGB"))
    h, w = a.shape[:2]
    pad = 6
    a = cv2.copyMakeBorder(a, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=(255, 255, 255))
    ff = np.zeros((a.shape[0] + 2, a.shape[1] + 2), np.uint8)
    work = a.copy()
    cv2.floodFill(work, ff, (0, 0), (255, 0, 255), (55, 55, 55), (55, 55, 55), cv2.FLOODFILL_FIXED_RANGE)
    bg = (ff[1:-1, 1:-1] > 0)
    fg = (~bg).astype(np.uint8) * 255
    fg = cv2.erode(fg, np.ones((3, 3), np.uint8))
    fg = cv2.morphologyEx(fg, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))

    scale = 5
    big = enhance(a, scale, h=5)
    alpha = cv2.resize(fg, None, fx=scale, fy=scale, interpolation=cv2.INTER_CUBIC)
    alpha = cv2.GaussianBlur(alpha, (0, 0), scale * 0.5)
    rgba = np.dstack([big, alpha])
    im = Image.fromarray(rgba, "RGBA")
    bbox = im.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox()
    im = im.crop(bbox)
    # cor das bordas transparentes = cor do contorno (evita halo branco)
    arr = np.array(im).astype(np.float32)
    dark = np.array([34, 24, 58], np.float32)
    t = np.clip(1 - arr[..., 3:4] / 255.0, 0, 1) ** 1.5
    arr[..., :3] = arr[..., :3] * (1 - t) + dark * t
    im = Image.fromarray(arr.astype(np.uint8), "RGBA")
    ratio = 256 / im.width
    im = im.resize((256, round(im.height * ratio)), Image.LANCZOS)
    im.save(out + "/gamepad.png")
    return im


if __name__ == "__main__":
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    make_icon(sys.argv[1], sys.argv[3])
    make_gamepad(sys.argv[2], sys.argv[3])
    print("ok")
