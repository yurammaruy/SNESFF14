"""
Gera o banner animado (orelhas, piscar e cauda) a partir da arte estática.

Uso:
    python tools/make_banner.py <arte.png> <saida.webp> [--debug <pasta>]

Método (o cenário NUNCA se move):
  1. A cauda e as orelhas viram "sprites" (máscara por cor + polígono).
  2. Um "plate" do fundo é montado: a arte original com a região dos sprites
     reconstruída (inpaint) e com a textura de linhas de varredura restaurada.
  3. A cada quadro, só os sprites são deformados/rotacionados e compostos sobre o plate.
     Fora das máscaras o quadro é idêntico ao original.
  4. A piscada desenha uma pálpebra que desce (apaga o cílio superior e redesenha
     um único cílio na borda da pálpebra), usando contornos do olho suavizados.
"""
import math
import os
import sys

import cv2
import numpy as np
from PIL import Image

PANEL = (420, 0, 1536, 430)  # recorte do painel do banner na arte inteira
FRAMES = 72
FPS = 24
OUT_W = 960
X0, Y0, X1, Y1 = 14, 19, 1102, 417  # área útil do painel (sem a moldura ciana)

LASH = np.array([34, 12, 40], np.float32)


def smoothstep(a, b, x):
    t = np.clip((np.asarray(x, np.float32) - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def poly(shape, pts):
    m = np.zeros(shape[:2], np.uint8)
    cv2.fillPoly(m, [np.array(pts, np.int32)], 1)
    return m.astype(bool)


def keep_big(mask, min_area=40):
    n, lab, stats, _ = cv2.connectedComponentsWithStats(mask.astype(np.uint8), connectivity=8)
    out = np.zeros(mask.shape, bool)
    for i in range(1, n):
        if stats[i, cv2.CC_STAT_AREA] >= min_area:
            out |= lab == i
    return out


def close_holes(mask, k=5):
    m = cv2.morphologyEx(mask.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((k, k), np.uint8))
    return m.astype(bool)


# ------------------------------------------------------------------ máscaras dos sprites
def tail_mask(base):
    r, g, b = [base[..., i].astype(np.int32) for i in range(3)]
    dark = (r + g + b < 230) & (b < 125)
    near_dark = cv2.dilate(dark.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0   # inclui o contorno rosa
    bluish = (b - r > 55) & (b > 120)                                               # fundo azul
    skin = (r > 170) & (r - b > 25) & (g > 90)                                      # pele (bumbum)
    navy = (b - r) > 18                                                             # azul-marinho escuro do fundo
    near_skin = cv2.dilate(skin.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0    # contorno do corpo
    region = poly(base.shape, [(526, 40), (728, 40), (728, 284), (560, 284), (526, 240)])
    m = region & near_dark & ~bluish & ~skin & ~navy & ~near_skin
    m = close_holes(keep_big(m, 200), 5)
    # preenche os buracos de pelo muito escuro (contorno externo cheio; o vão do "S" continua aberto)
    cnts, _ = cv2.findContours(m.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    solid = np.zeros(m.shape, np.uint8)
    cv2.drawContours(solid, cnts, -1, 1, -1)
    return solid.astype(bool)


def ear_mask(base, pts):
    r, g, b = [base[..., i].astype(np.int32) for i in range(3)]
    bluish = (b - r > 45) & (b > 115)
    starlike = (r > 200) & (g > 200)
    m = poly(base.shape, pts) & ~bluish & ~starlike
    return close_holes(keep_big(m, 60), 3)


EAR_L_POLY = [(114, 30), (135, 12), (165, 16), (188, 52), (192, 78), (172, 84), (130, 82), (112, 66)]
EAR_R_POLY = [(236, 52), (262, 32), (305, 22), (340, 18), (346, 60), (340, 100), (338, 136), (312, 140), (300, 108), (262, 96), (240, 78)]
EAR_L_PIVOT, EAR_R_PIVOT = (150, 82), (288, 100)


# ------------------------------------------------------------------ plate (fundo reconstruído)
def make_plate(base, union):
    m = (union.astype(np.uint8) * 255)
    plate = cv2.inpaint(base, m, 6, cv2.INPAINT_TELEA)

    # restaura as linhas de varredura: fator por linha medido ao redor da região reconstruída
    ring = (cv2.dilate(m, np.ones((19, 19), np.uint8)) > 0) & ~(cv2.dilate(m, np.ones((5, 5), np.uint8)) > 0)
    luma = base.astype(np.float32).mean(axis=2)
    prof = np.ones(base.shape[0], np.float32)
    for y in range(base.shape[0]):
        row = luma[y][ring[y]]
        if row.size > 6:
            prof[y] = np.median(row)
    smooth = cv2.GaussianBlur(prof.reshape(-1, 1), (0, 0), 3).ravel()
    fac = np.clip(prof / np.maximum(smooth, 1.0), 0.88, 1.12)
    out = plate.astype(np.float32)
    sel = union
    out[sel] *= fac[:, None].repeat(base.shape[1], 1)[sel][:, None]
    return np.clip(out, 0, 255)


# ------------------------------------------------------------------ olhos
def eye_model(base, box):
    ex0, ey0, ex1, ey1 = box
    roi = base[ey0:ey1, ex0:ex1].astype(np.int32)
    r, g, b = roi[..., 0], roi[..., 1], roi[..., 2]
    amber = (r > 170) & (g > 105) & (b < 120) & (r - b > 70)
    white = (r > 205) & (g > 180) & (b > 170)
    o = cv2.morphologyEx((amber | white).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    n, lab, stats, _ = cv2.connectedComponentsWithStats(o, connectivity=8)
    keep = 1 + int(np.argmax(stats[1:, cv2.CC_STAT_AREA]))
    o = (lab == keep).astype(np.uint8)
    cnts, _ = cv2.findContours(o, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    filled = np.zeros_like(o)
    cv2.drawContours(filled, cnts, -1, 1, -1)

    ys, xs = np.nonzero(filled)
    cols = np.arange(xs.min(), xs.max() + 1)
    top = np.array([ys[xs == c].min() for c in cols], np.float32)
    bot = np.array([ys[xs == c].max() for c in cols], np.float32)
    ft = np.poly1d(np.polyfit(cols, top, 2))
    fb = np.poly1d(np.polyfit(cols, bot, 2))

    full = np.zeros(base.shape[:2], np.uint8)
    full[ey0:ey1, ex0:ex1] = filled
    ring = (cv2.dilate(full, np.ones((15, 15), np.uint8)) - cv2.dilate(full, np.ones((5, 5), np.uint8))) > 0
    px = base[ring].astype(np.int32)
    skin = px[(px[:, 0] > 140) & (px[:, 0] - px[:, 2] > 20) & (px[:, 1] > 70) & (px[:, 1] < 175)]
    color = np.median(skin, axis=0).astype(np.float32) if len(skin) > 10 else np.array([190, 110, 110], np.float32)

    return {"x": cols + ex0, "ft": lambda x: ft(x - ex0) + ey0, "fb": lambda x: fb(x - ex0) + ey0, "color": color}


def blink_amount(t, start=0.62, length=0.10):
    """0 = aberto, 1 = fechado. Fecha rápido, segura um instante e reabre mais devagar."""
    if t < start or t > start + length:
        return 0.0
    u = (t - start) / length
    if u < 0.35:
        return float(smoothstep(0.0, 0.35, u))
    if u < 0.5:
        return 1.0
    return float(1.0 - smoothstep(0.5, 1.0, u))


def draw_blink(frame, eye, amt, outer_is_left):
    if amt < 0.03:
        return
    h, w = frame.shape[:2]
    xs = eye["x"].astype(np.float32)
    topc, botc = eye["ft"](xs), eye["fb"](xs)
    bound = topc + amt * (botc - topc + 1.0)

    # pálpebra: pele do início do cílio superior (3px acima) até a borda atual
    fill = np.zeros((h, w), np.float32)
    for x, t, bnd in zip(xs.astype(int), topc, bound):
        y0 = int(math.floor(t)) - 3
        y1 = int(round(bnd))
        fill[max(y0, 0):y1 + 1, x] = 1.0
    # extremidades do olho se fundem suavemente com a pele
    fill = cv2.GaussianBlur(fill, (0, 0), 0.9)
    frame[:] = frame * (1 - fill[..., None]) + eye["color"] * fill[..., None]

    # cílio: um único traço na borda da pálpebra (mais grosso no centro, fino nas pontas)
    n = len(xs)
    pts = np.stack([xs, bound], axis=1)
    layer = np.zeros((h, w), np.float32)
    for i in range(n - 1):
        pos = i / max(n - 1, 1)
        thick = 1.2 + 2.0 * math.sin(math.pi * pos)
        cv2.line(layer, tuple(np.round(pts[i] * 16).astype(int)), tuple(np.round(pts[i + 1] * 16).astype(int)),
                 1.0, max(1, int(round(thick))), cv2.LINE_AA, shift=4)
    # cílios curtos no canto externo quando o olho está quase fechado
    if amt > 0.6:
        ox = pts[0] if outer_is_left else pts[-1]
        d = -1 if outer_is_left else 1
        for k, (dx, dy) in enumerate([(4, 2), (3, 4)]):
            cv2.line(layer, (int(ox[0] * 16), int(ox[1] * 16)),
                     (int((ox[0] + d * dx) * 16), int((ox[1] + dy) * 16)), 1.0, 1, cv2.LINE_AA, shift=4)
    layer = np.clip(layer, 0, 1)
    frame[:] = frame * (1 - layer[..., None]) + LASH * layer[..., None]


# ------------------------------------------------------------------ montagem
def build(src_path, out_path, debug_dir=None):
    full = Image.open(src_path).convert("RGB")
    base = np.array(full.crop(PANEL))
    h, w = base.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)

    m_tail = tail_mask(base)
    m_el = ear_mask(base, EAR_L_POLY)
    m_er = ear_mask(base, EAR_R_POLY)
    plate = make_plate(base, m_tail | m_el | m_er)

    def sprite(mask):
        a = mask.astype(np.float32)
        rgb = base.astype(np.float32) * a[..., None]  # pré-multiplicado
        return np.dstack([rgb, a])

    sp_tail, sp_el, sp_er = sprite(m_tail), sprite(m_el), sprite(m_er)

    hgt = np.clip((268.0 - yy) / (268.0 - 50.0), 0, 1)
    tail_w = (hgt ** 1.35) * smoothstep(40, 75, yy) * (1 - smoothstep(262, 285, yy))
    tail_w *= 1 - 0.7 * smoothstep(690, 728, xx)  # perto do texto a cauda balança menos

    eyes = [eye_model(base, (122, 152, 162, 182)), eye_model(base, (182, 158, 248, 192))]
    outer = [True, False]  # olho esquerdo: canto externo à esquerda; direito: à direita

    if debug_dir:
        os.makedirs(debug_dir, exist_ok=True)
        dbg = base.copy()
        dbg[m_tail] = (dbg[m_tail] * 0.4 + np.array([255, 0, 0]) * 0.6).astype(np.uint8)
        dbg[m_el | m_er] = (dbg[m_el | m_er] * 0.4 + np.array([0, 255, 0]) * 0.6).astype(np.uint8)
        Image.fromarray(dbg).save(os.path.join(debug_dir, "masks.png"))
        Image.fromarray(plate.astype(np.uint8)).save(os.path.join(debug_dir, "plate.png"))

    def over(canvas, layer):
        a = layer[..., 3:4]
        return canvas * (1 - a) + layer[..., :3]

    frames = []
    for i in range(FRAMES):
        t = i / FRAMES
        canvas = plate.copy()

        # cauda: onda que cresce da base até a ponta (só o sprite se deforma)
        wave = np.sin(2 * math.pi * t - 2.4 * hgt) + 0.25 * np.sin(4 * math.pi * t - 3.6 * hgt)
        dx = 12.0 * tail_w * wave
        layer = cv2.remap(sp_tail, xx - dx, yy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)
        canvas = over(canvas, layer)

        # orelhas: rotação rígida do sprite em torno da base
        def bump(a, b):
            if t < a or t > b:
                return 0.0
            return math.sin(math.pi * (t - a) / (b - a)) ** 2

        al = -5.0 * bump(0.30, 0.38) + 1.2 * math.sin(2 * math.pi * t + 0.6)
        ar = 5.0 * bump(0.35, 0.43) + 1.2 * math.sin(2 * math.pi * t + 1.4)
        for sp, piv, ang in ((sp_el, EAR_L_PIVOT, al), (sp_er, EAR_R_PIVOT, ar)):
            M = cv2.getRotationMatrix2D(piv, ang, 1.0)
            layer = cv2.warpAffine(sp, M, (w, h), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)
            canvas = over(canvas, layer)

        frame = np.clip(canvas, 0, 255)

        amt = blink_amount(t)
        for eye, o in zip(eyes, outer):
            draw_blink(frame, eye, amt, o)

        frames.append(frame.astype(np.uint8))

    out = []
    for f in frames:
        f = f[Y0:Y1, X0:X1]
        im = Image.fromarray(f).resize((OUT_W, round(OUT_W * f.shape[0] / f.shape[1])), Image.LANCZOS)
        out.append(im)

    out[0].save(out_path, save_all=True, append_images=out[1:], duration=int(1000 / FPS), loop=0, quality=80, method=4)
    out[0].save(out_path.rsplit(".", 1)[0] + "-still.png")
    print("ok", out_path, len(out), "frames")
    return base, frames, (m_tail | m_el | m_er)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    dbg = sys.argv[sys.argv.index("--debug") + 1] if "--debug" in sys.argv else None
    build(sys.argv[1], sys.argv[2], dbg)
