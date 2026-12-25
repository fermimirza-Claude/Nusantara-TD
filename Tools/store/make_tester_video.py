"""Video vertikal ajakan tester (1080x1920, 30 fps) dari rekaman asli game.

    python3 Tools/store/make_tester_video.py <folder_klip> <keluar.mp4> [--foto detik,detik,... folder]"""
import glob
import math
import os
import subprocess
import sys

import cairocffi as cairo
import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_store import RES, fonts

W, H, FPS = 1080, 1920, 30
FAM = fonts()
TITLE, BODY = FAM["NTD_Title"], FAM["NTD_BodyBold"]
GOLD, CREAM, INK = (1, .84, .38), (1, .96, .86), (.10, .03, .04)
SRC = sys.argv[1]


# ---------------------------------------------------------------- gambar dasar
def layer(w, h, fn):
    """Lapisan BGRA premultiplied berukuran w x h."""
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    fn(cairo.Context(s))
    s.flush()
    return np.frombuffer(bytes(s.get_data()), np.uint8).reshape(h, s.get_stride() // 4, 4)[:, :w].copy()


def text_layer(lines, size, color=GOLD, fam=None, maxw=930, gap=1.08, hl=None):
    fam = fam or TITLE
    probe = cairo.Context(cairo.ImageSurface(cairo.FORMAT_ARGB32, 8, 8))
    probe.select_font_face(fam, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
    probe.set_font_size(size)
    wide = max(probe.text_extents(t)[4] for t in lines)
    size = size * min(1, maxw / wide)
    pad = int(size * .3)
    h = int(size * gap * len(lines) + pad * 2)

    def draw(c):
        c.select_font_face(fam, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
        c.set_font_size(size)
        for i, t in enumerate(lines):
            c.move_to((W - c.text_extents(t)[4]) / 2, pad + size * (.82 + gap * i))
            c.text_path(t)
            c.set_line_join(cairo.LINE_JOIN_ROUND)
            c.set_source_rgba(*INK, .96)
            c.set_line_width(size * .2)
            c.stroke_preserve()
            c.set_source_rgb(*(hl if hl and i == len(lines) - 1 else color))
            c.fill()
    return layer(W, h, draw)


def rrect(c, x, y, w, h, r):
    c.new_sub_path()
    for cx, cy, a in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
        c.arc(cx, cy, r, math.radians(a), math.radians(a + 90))
    c.close_path()


def blit(img, lay, cx, cy, scale=1.0, alpha=1.0):
    if alpha <= .004:
        return
    if abs(scale - 1) > .002:
        lay = cv2.resize(lay, None, fx=scale, fy=scale, interpolation=cv2.INTER_LINEAR)
    h, w = lay.shape[:2]
    x, y = int(round(cx - w / 2)), int(round(cy - h / 2))
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0:
        return
    s = lay[y0 - y:y1 - y, x0 - x:x1 - x]
    roi = img[y0:y1, x0:x1]
    a = 255 - cv2.convertScaleAbs(s[:, :, 3], alpha=alpha)
    bg = cv2.multiply(roi, cv2.merge([a, a, a]), scale=1 / 255)
    roi[:] = cv2.add(bg, cv2.convertScaleAbs(s[:, :, :3], alpha=alpha))


def cover(im, w, h, cx=.5, cy=.5, zoom=1.0):
    k = max(w / im.shape[1], h / im.shape[0]) * zoom
    tx = (w - im.shape[1] * k) * cx
    ty = (h - im.shape[0] * k) * cy
    return cv2.warpAffine(im, np.float32([[k, 0, tx], [0, k, ty]]), (w, h), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)


def ease(t, d=.35):
    t = min(1, max(0, t / d))
    return 1 - (1 - t) ** 3


def pop(t, d=.38):
    """0 -> 1 dengan sedikit lonjakan."""
    t = min(1, max(0, t / d))
    return 1 + 2.2 * (t - 1) ** 3 + 1.2 * (t - 1) ** 2


def pop_text(img, lay, cx, cy, t):
    if t > 0:
        blit(img, lay, cx, cy, .7 + .3 * pop(t), ease(t, .16))


# ---------------------------------------------------------------- bahan
def read(p):
    return cv2.imread(os.path.join(RES, p))


MENU = read("UI/bg_main_menu.png")
SOFT = cv2.convertScaleAbs(cover(cv2.GaussianBlur(MENU, (0, 0), 9), W, H, .62), alpha=.62)
CLIP = {k: sorted(glob.glob(os.path.join(SRC, "klip%d_*.jpg" % k))) for k in (1, 3, 4, 5)}
SHADE = layer(W, H, lambda c: None)
g = np.zeros((H, 1), np.float32)
for y in range(H):
    g[y] = max(0, 1 - y / 620) * .80 + max(0, (y - 1250) / 670) * .85
SHADE[:, :, 3] = (np.clip(g, 0, 1) * 255).astype(np.uint8)

FX, FY, FW, FH = 40, 470, 1000, 1040      # bingkai rekaman game


def frame_rim(c):
    rrect(c, FX - 3, FY - 3, FW + 6, FH + 6, 34)
    c.set_source_rgb(.33, .16, .06)
    c.set_line_width(20)
    c.stroke_preserve()
    c.set_source_rgb(.93, .70, .30)
    c.set_line_width(9)
    c.stroke()


RIM = layer(W, H, frame_rim)
MASK = layer(W, H, lambda c: (rrect(c, FX, FY, FW, FH, 32), c.set_source_rgb(1, 1, 1), c.fill()))[:, :, 3]
MASKR = cv2.merge([MASK] * 3)[FY:FY + FH, FX:FX + FW]


def footage(img, k, i, x, zoom=1.0):
    f = cv2.imread(CLIP[k][min(i, len(CLIP[k]) - 1)])
    w = int(736 * FW / FH)
    f = cover(f[:, x:x + w], FW, FH, zoom=zoom)
    f = cv2.addWeighted(f, 1.35, cv2.GaussianBlur(f, (0, 0), 2), -.35, 0)
    roi = img[FY:FY + FH, FX:FX + FW]
    roi[:] = cv2.add(cv2.multiply(f, MASKR, scale=1 / 255), cv2.multiply(roi, 255 - MASKR, scale=1 / 255))
    blit(img, RIM, W / 2, H / 2)


# ---------------------------------------------------------------- adegan (t = detik dalam adegan)
BOSS = [("bab07_in", .415), ("bab05_in", .42), ("bab08_in", .42), ("bab04_in", .41)]   # pusat boss (0..1)
BIMG = [read("Story/%s.jpg" % b) for b, _ in BOSS]
T_HOOK = text_layer(["Berani hadapi", "mereka?"], 150, hl=(1, .42, .30))


def s_hook(img, t):
    d = .7
    i = min(3, int(t / d))
    u = t - i * d
    src = BIMG[i]
    c = BOSS[i][1]
    k = H / src.shape[0] * (1.06 + .06 * u / d)
    tx, ty = W / 2 - c * src.shape[1] * k, (H - src.shape[0] * k) * .5
    img[:] = cv2.warpAffine(src, np.float32([[k, 0, tx], [0, k, ty]]), (W, H), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    img[:] = cv2.convertScaleAbs(img, alpha=1.22, beta=4)
    blit(img, SHADE, W / 2, H / 2)
    if u < .1 and i:
        img[:] = cv2.convertScaleAbs(img, alpha=1, beta=70 * (1 - u / .1))
    pop_text(img, T_HOOK, W / 2, 1400, t + .3)        # sudah terbaca di frame pertama


T_N, T_TD = text_layer(["NUSANTARA"], 190, maxw=960), text_layer(["TOWER DEFENSE"], 96, CREAM)
T_SUB = text_layer(["Lindungi desa dari", "makhluk gaib Nusantara"], 66, CREAM, BODY)


def s_title(img, t):
    img[:] = cover(MENU, W, H, .70, .5, 1.02 + .02 * t)
    blit(img, SHADE, W / 2, H / 2)
    pop_text(img, T_N, W / 2, 430, t)
    pop_text(img, T_TD, W / 2, 575, t - .15)
    pop_text(img, T_SUB, W / 2, 1430, t - .45)


def clip_scene(k, x, head):
    lay = text_layer(head, 104)

    def s(img, t):
        img[:] = SOFT
        footage(img, k, int(round(t * FPS)), x)
        pop_text(img, lay, W / 2, 330, t + .05)
    return s


s_build = clip_scene(1, 470, ["Bangun menaramu"])
s_enemy = clip_scene(4, 400, ["Hadang 29 makhluk"])
s_boss = clip_scene(3, 500, ["Kalahkan boss tiap bab"])

T_C1, T_C2 = text_layer(["Kami cari"], 130, CREAM), text_layer(["TESTER!"], 250, GOLD)
T_C3 = text_layer(["Mainkan duluan,", "sebelum game ini rilis"], 74, CREAM, BODY)


def s_call(img, t):
    img[:] = cover(MENU, W, H, .70, .5, 1.06 + .02 * t)
    img[:] = cv2.convertScaleAbs(img, alpha=.62)
    pop_text(img, T_C1, W / 2, 660, t)
    pop_text(img, T_C2, W / 2, 860, t - .22)
    pop_text(img, T_C3, W / 2, 1110, t - .6)


STEPS = [("Pasang di HP Android", "Android 8 ke atas"), ("Mainkan selama 14 hari", "Jangan dihapus dulu, ya"), ("Kirim masukanmu", "Bug, terlalu sulit, atau yang seru")]
T_STEP = text_layer(["Tugasnya cuma 3"], 108)


def card(n, a, b):
    def draw(c):
        rrect(c, 60, 10, 960, 250, 36)
        c.set_source_rgba(.13, .06, .07, .93)
        c.fill_preserve()
        c.set_source_rgb(.93, .70, .30)
        c.set_line_width(6)
        c.stroke()
        c.arc(175, 135, 66, 0, 7)
        c.set_source_rgb(.93, .70, .30)
        c.fill()
        for s, size, x, y, fam, col in ((str(n), 92, None, 167, TITLE, INK), (a, 66, 275, 125, BODY, (1, .97, .9)), (b, 48, 275, 194, BODY, (.93, .78, .52))):
            c.select_font_face(fam, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
            c.set_font_size(size)
            wd = c.text_extents(s)[4]
            if x and wd > 710:
                c.set_font_size(size * 710 / wd)
            c.move_to(175 - wd / 2 if x is None else x, y)
            c.set_source_rgb(*col)
            c.show_text(s)
    return layer(W, 270, draw)


CARDS = [card(i + 1, a, b) for i, (a, b) in enumerate(STEPS)]
STEP_AT = (.35, 1.75, 3.35)


def s_steps(img, t):
    img[:] = SOFT
    pop_text(img, T_STEP, W / 2, 370, t)
    for i, c in enumerate(CARDS):
        u = t - STEP_AT[i]
        if u > 0:
            blit(img, c, W / 2 + (1 - ease(u, .4)) * 500, 650 + i * 300, 1, ease(u, .2))


ICON = cv2.imread(os.path.join(os.path.dirname(os.path.abspath(sys.argv[2])), "ikon_512.png"))
IK = layer(400, 400, lambda c: (rrect(c, 4, 4, 392, 392, 84), c.set_source_rgb(1, 1, 1), c.fill()))
im = cv2.resize(ICON, (400, 400), interpolation=cv2.INTER_AREA)
IK[:, :, :3] = cv2.multiply(im, cv2.merge([IK[:, :, 3]] * 3), scale=1 / 255)
T_E1 = text_layer(["Mau ikut?"], 130, CREAM)
T_E3 = text_layer(["di kolom komentar"], 84, CREAM, BODY)
T_E4 = text_layer(["Link uji coba dikirim lewat DM", "Gratis dan bisa dimainkan offline"], 58, (.96, .82, .55), BODY, gap=1.25)


def pill(c):
    rrect(c, 110, 15, 860, 200, 100)
    p = cairo.LinearGradient(0, 15, 0, 215)
    p.add_color_stop_rgb(0, .80, .20, .16)
    p.add_color_stop_rgb(1, .55, .08, .09)
    c.set_source(p)
    c.fill_preserve()
    c.set_source_rgb(.96, .76, .36)
    c.set_line_width(9)
    c.stroke()
    c.select_font_face(TITLE, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
    c.set_font_size(100)
    s = "Ketik \u201cTESTER\u201d"
    c.move_to((W - c.text_extents(s)[4]) / 2, 150)
    c.set_source_rgb(1, .97, .9)
    c.show_text(s)


PILL = layer(W, 230, pill)


def s_end(img, t):
    img[:] = cover(MENU, W, H, .70, .5, 1.06 + .012 * t)
    img[:] = cv2.convertScaleAbs(img, alpha=.55)
    pop_text(img, IK, W / 2, 480, t)
    pop_text(img, T_E1, W / 2, 790, t - .15)
    if t > .4:
        blit(img, PILL, W / 2, 990, (.7 + .3 * pop(t - .4)) * (1 + .022 * math.sin(max(0, t - 1) * 5)), ease(t - .4, .16))
    pop_text(img, T_E3, W / 2, 1165, t - .65)
    pop_text(img, T_E4, W / 2, 1340, t - 1.1)


SCENES = [(s_hook, 2.8), (s_title, 2.8), (s_build, 3.2), (s_enemy, 2.8), (s_boss, 3.2), (s_call, 3.0), (s_steps, 6.2), (s_end, 5.5)]
STARTS = [sum(d for _, d in SCENES[:i]) for i in range(len(SCENES))]
TOTAL = sum(d for _, d in SCENES)


def draw(n):
    t = n / FPS
    i = max(j for j, s in enumerate(STARTS) if n >= round(s * FPS))
    img = np.zeros((H, W, 3), np.uint8)
    u = max(0, t - STARTS[i])
    SCENES[i][0](img, u)
    if i and u < .16:                                   # peralihan singkat
        prev = np.zeros((H, W, 3), np.uint8)
        SCENES[i - 1][0](prev, SCENES[i - 1][1] - 1 / FPS)
        a = (u + 1 / FPS) / .2
        img = cv2.addWeighted(img, a, prev, 1 - a, 0)
    if TOTAL - t < .4:
        img = cv2.convertScaleAbs(img, alpha=max(0, (TOTAL - t) / .4))
    return img


def sounds():
    S = dict(zip("hook title build enemy boss call steps end".split(), STARTS))
    ev = [("raung_calon_arang", 0, .8), ("raung_raja_kuyang", 1.4, .55), ("gong", S["title"], .9), ("bangun", S["build"] + .1, .7), ("panah", S["build"] + .9, .5),
          ("meriam", S["build"] + 1.8, .5), ("petir", S["enemy"] + .5, .55), ("ledak", S["enemy"] + 1.7, .5), ("raung_buto_ijo", S["boss"] + .1, .8),
          ("petir", S["boss"] + 1.6, .5), ("gong", S["call"] + .2, .9), ("levelup", S["call"] + .6, .5), ("menang", S["end"] + .1, .6), ("koin", S["end"] + .5, .8)]
    ev += [("koin", S["steps"] + a, .8) for a in STEP_AT]
    return ev


def main(out):
    n = round(TOTAL * FPS)
    tmp = out[:-4] + "_tmp.mp4"
    ev = sounds()
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", "%dx%d" % (W, H), "-r", str(FPS), "-i", "-", "-i", os.path.join(RES, "Audio", "music_boss.ogg")]
    flt = ["[1:a]atrim=0:%.2f,asetpts=PTS-STARTPTS,volume=0.55,aformat=sample_rates=48000:channel_layouts=stereo[m]" % TOTAL]
    for i, (f, at, v) in enumerate(ev):
        cmd += ["-i", os.path.join(RES, "Audio", f + ".ogg")]
        flt.append("[%d:a]aformat=sample_rates=48000:channel_layouts=stereo,volume=%.2f,adelay=%d:all=1[e%d]" % (i + 2, v, at * 1000, i))
    flt.append("[m]" + "".join("[e%d]" % i for i in range(len(ev))) + "amix=inputs=%d:duration=first:normalize=0,afade=out:st=%.2f:d=1,loudnorm=I=-15:TP=-1.5:LRA=11,aresample=48000[a]" % (len(ev) + 1, TOTAL - 1))
    cmd += ["-filter_complex", ";".join(flt), "-map", "0:v", "-map", "[a]", "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p", "-colorspace", "bt709", "-color_primaries", "bt709",
            "-color_trc", "bt709", "-c:v", "libx264", "-crf", "19", "-preset", "veryfast", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", "%.3f" % TOTAL, tmp]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for i in range(n):
        p.stdin.write(draw(i).tobytes())
    p.stdin.close()
    if p.wait():
        sys.exit("ffmpeg gagal")
    os.replace(tmp, out)


if __name__ == "__main__":
    if "--foto" in sys.argv:
        k = sys.argv.index("--foto")
        for s in sys.argv[k + 1].split(","):
            cv2.imwrite(os.path.join(sys.argv[k + 2], "f_%05.2f.jpg" % float(s)), draw(round(float(s) * FPS)))
    else:
        main(sys.argv[2])
