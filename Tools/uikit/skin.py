"""Kulit UI gen-2 (vektor, cairo): tombol enamel berbingkai emas, kartu, kapsul HUD, pita judul, medali jurus,
bilah, motif kawung. Badan tombol/kartu digambar abu-abu (diwarnai GUI.color di game), bingkainya emas tetap.
Pakai: python3 skin.py [folder keluaran]"""
import sys, os, math
import cairocffi as cairo

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../Assets/NusantaraTD/Resources/UI")
GOLD = [(0, "#fff0b8"), (.22, "#f3cd6b"), (.5, "#c98f34"), (.72, "#8d5a1f"), (1, "#d9a647")]


def rgb(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (1, 3, 5))


class C:
    def __init__(s, w, h):
        s.w, s.h = w, h; s.sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h); s.c = cairo.Context(s.sf)
    def save(s, n): s.sf.write_to_png(f"{OUT}/{n}.png"); print(n, s.w, s.h)
    def fill(s, col, a=1): s.c.set_source_rgba(*(rgb(col) if isinstance(col, str) else col), a); s.c.fill()
    def grad(s, y0, y1, stops, x0=0, x1=0):
        g = cairo.LinearGradient(x0, y0, x1, y1)
        for st in stops:
            c = rgb(st[1]) if isinstance(st[1], str) else (st[1],) * 3
            g.add_color_stop_rgba(st[0], *c, st[2] if len(st) > 2 else 1)
        s.c.set_source(g)


def notch(c, x, y, w, h, r):
    """Persegi bersudut takik cekung (langgam ukiran Jawa/Bali), bukan sekadar sudut bulat."""
    q = r * .42
    c.new_path()
    c.move_to(x + r, y); c.line_to(x + w - r, y); c.line_to(x + w - r, y + q); c.arc_negative(x + w - r + q * 0, y + r, 0, 0, 0)
    c.new_path()
    c.move_to(x + r, y)
    c.line_to(x + w - r, y); c.curve_to(x + w - r, y + q, x + w - q, y + r - q * .1, x + w, y + r)
    c.line_to(x + w, y + h - r); c.curve_to(x + w - q, y + h - r + q * .1, x + w - r, y + h - q, x + w - r, y + h)
    c.line_to(x + r, y + h); c.curve_to(x + r, y + h - q, x + q, y + h - r + q * .1, x, y + h - r)
    c.line_to(x, y + r); c.curve_to(x + q, y + r - q * .1, x + r, y + q, x + r, y)
    c.close_path()


def rrect(c, x, y, w, h, r):
    c.new_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()


def rim(k, shape, x, y, w, h, r, t):
    """Bingkai emas berbevel: garis luar gelap, badan emas bergradasi, sorot tipis atas, alur gelap dalam."""
    c = k.c; c.set_line_join(cairo.LINE_JOIN_ROUND)
    shape(c, x, y, w, h, r); c.set_source_rgba(.09, .045, .03, 1); c.set_line_width(t * 1.9); c.stroke()
    shape(c, x, y, w, h, r); k.grad(y - t, y + h + t, GOLD); c.set_line_width(t); c.stroke()
    shape(c, x + t * .28, y + t * .28, w - t * .56, h - t * .56, r); k.grad(y, y + h, [(0, "#fffbe0", .9), (.3, "#ffe9a0", .25), (.7, "#5b3412", .5), (1, "#ffe6a0", .55)]); c.set_line_width(t * .22); c.stroke()


def gem(k, x, y, s, col="#38d6d0"):
    c = k.c
    def d(q): c.new_path(); c.move_to(x - q * .72, y); c.line_to(x, y - q); c.line_to(x + q * .72, y); c.line_to(x, y + q); c.close_path()
    d(s * 1.45); k.fill("#1a0d08"); d(s * 1.25); k.grad(y - s, y + s, GOLD); c.fill()
    d(s * .82); k.fill("#0d3b46"); d(s * .7); k.grad(y - s, y + s, [(0, "#c9fff8"), (.4, col), (1, "#0f7f8c")]); c.fill()
    c.new_path(); c.move_to(x - s * .4, y - s * .1); c.line_to(x, y - s * .58); c.line_to(x + s * .1, y - s * .3); c.close_path(); k.fill((1, 1, 1), .75)


def button():
    W, H, r, p = 200, 128, 26, 9
    k = C(W, H); c = k.c                                     # badan: diwarnai di game
    notch(c, p, p, W - 2 * p, H - 2 * p, r); c.clip()
    k.grad(p, H - p, [(0, .98), (.46, .74), (.5, .62), (1, .44)]); c.paint()
    c.save(); c.translate(W / 2, H * .98); c.scale(1.5, .52); g = cairo.RadialGradient(0, 0, 0, 0, 0, W * .5); g.add_color_stop_rgba(0, 1, 1, 1, .42); g.add_color_stop_rgba(1, 1, 1, 1, 0); c.set_source(g); c.paint(); c.restore()
    notch(c, p, p, W - 2 * p, H - 2 * p, r); c.set_source_rgba(0, 0, 0, .5); c.set_line_width(22); c.stroke()
    notch(c, p, p + 5, W - 2 * p, H - 2 * p, r); c.set_source_rgba(0, 0, 0, .28); c.set_line_width(34); c.stroke()
    rrect(c, p + 20, p + 9, W - 2 * p - 40, 30, 13); k.grad(p + 9, p + 39, [(0, 1, .5), (1, 1, .03)]); c.fill()
    k.save("sk_btn_body")
    k = C(W, H); rim(k, notch, p, p, W - 2 * p, H - 2 * p, r, 9)
    gem(k, p + 1, H / 2, 11); gem(k, W - p - 1, H / 2, 11)
    k.save("sk_btn_rim")


def card():
    W = 128; r, p = 16, 6
    k = C(W, W); c = k.c
    notch(c, p, p, W - 2 * p, W - 2 * p, r); c.clip()
    k.grad(p, W - p, [(0, .9), (.55, .6), (1, .3)]); c.paint()
    g = cairo.RadialGradient(W / 2, W * .4, 4, W / 2, W * .42, W * .62); g.add_color_stop_rgba(0, 1, 1, 1, .32); g.add_color_stop_rgba(.6, 1, 1, 1, .04); g.add_color_stop_rgba(1, 0, 0, 0, .32); c.set_source(g); c.paint()
    notch(c, p, p, W - 2 * p, W - 2 * p, r); c.set_source_rgba(0, 0, 0, .55); c.set_line_width(13); c.stroke()
    k.save("sk_card_body")
    k = C(W, W); rim(k, notch, p, p, W - 2 * p, W - 2 * p, r, 5.5); k.save("sk_card_rim")
    k = C(W, W); c = k.c                                     # sorot pilihan: pendar lembut di luar kartu
    for i in range(14):
        rrect(c, 20 - i * 1.3, 20 - i * 1.3, W - 40 + i * 2.6, W - 40 + i * 2.6, 14 + i); c.set_source_rgba(1, 1, 1, .11); c.set_line_width(5); c.stroke()
    k.save("sk_glow")


def pill():
    W, H, p = 160, 72, 6
    k = C(W, H); c = k.c
    rrect(c, p, p, W - 2 * p, H - 2 * p, H / 2 - p); c.clip()
    k.grad(p, H - p, [(0, "#0c0709", .92), (.5, "#1f1418", .86), (1, "#33232a", .82)]); c.paint(); c.reset_clip()
    rim(k, rrect, p, p, W - 2 * p, H - 2 * p, H / 2 - p, 4.2); k.save("sk_pill")


def panel():
    k = C(256, 256); c = k.c                                 # isi panel: malam hangat, terang di atas-tengah
    k.grad(0, 256, [(0, "#4b2f27"), (.35, "#33201f"), (1, "#1c1218")]); c.paint()
    g = cairo.RadialGradient(128, 40, 5, 128, 70, 190); g.add_color_stop_rgba(0, 1, .74, .42, .20); g.add_color_stop_rgba(1, 1, .7, .4, 0); c.set_source(g); c.paint()
    for i in range(16):
        c.rectangle(i, i, 256 - 2 * i, 256 - 2 * i); c.set_source_rgba(.04, .015, .02, .045 * (1 - i / 16) * 3); c.set_line_width(2); c.stroke()
    k.save("sk_panel")
    n = 128; k = C(n, n); c = k.c                            # ubin kawung (garis), ditumpuk samar
    for ox in (0, n):
        for oy in (0, n):
            for a in range(4):
                c.save(); c.translate(ox, oy); c.rotate(math.pi / 4 + a * math.pi / 2); c.translate(n * .354, 0)
                for q, wd in ((1, 3.2), (.62, 2)):
                    c.save(); c.scale(n * .30 * q, n * .135 * q); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore(); c.set_source_rgba(1, .86, .56, 1); c.set_line_width(wd); c.stroke()
                c.restore()
    for x, y in ((0, 0), (n, 0), (0, n), (n, n), (n / 2, n / 2)):
        c.save(); c.translate(x, y); c.rotate(math.pi / 4); c.rectangle(-5, -5, 10, 10); c.restore(); c.set_source_rgba(1, .86, .56, 1); c.fill()
    k.save("sk_kawung")


def header():
    k = C(16, 128); c = k.c                                  # pita atas: gelap -> tembus, garis emas
    k.grad(0, 100, [(0, "#120a10", .96), (.8, "#24141a", .88), (1, "#2c1a1e", .84)]); c.rectangle(0, 0, 16, 100); c.fill()
    c.rectangle(0, 99, 16, 6); k.grad(99, 105, [(0, "#5a3614"), (.35, "#ffe9a8"), (.6, "#d79d3e"), (1, "#5a3614")]); c.fill()
    k.grad(105, 128, [(0, "#000000", .5), (1, "#000000", 0)]); c.rectangle(0, 105, 16, 23); c.fill()
    k.save("sk_header")
    W, H = 512, 72; k = C(W, H); c = k.c                     # ornamen tengah pita: sulur + permata, menggantung di garis emas
    for sg in (-1, 1):
        c.save(); c.translate(W / 2, 14); c.scale(sg, 1)
        for (pts, w) in ((((18, 0), (60, 34, 110, 26, 118, 8), (122, -2, 104, -4, 104, 8)), 6), (((100, 4), (140, 26, 180, 18, 236, 0)), 4.2), (((30, 14), (52, 44, 24, 50, 14, 40)), 5)):
            for wd, src in ((w + 4, None), (w, 1), (w * .3, 2)):
                c.new_path(); c.move_to(*pts[0])
                for q in pts[1:]: c.curve_to(*q)
                c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_width(wd)
                if src is None: c.set_source_rgba(.09, .045, .03, 1)
                elif src == 1: k.grad(-4, 46, GOLD)
                else: c.set_source_rgba(1, .97, .8, .8)
                c.stroke()
        c.restore()
    gem(k, W / 2, 26, 18); k.save("sk_header_orn")
    k = C(256, 12); c = k.c                                  # pemisah: garis emas memudar + intan tengah
    g = cairo.LinearGradient(0, 0, 256, 0)
    for t, a in ((0, 0), (.3, .9), (.7, .9), (1, 0)): g.add_color_stop_rgba(t, .91, .7, .33, a)
    c.rectangle(0, 5, 256, 2); c.set_source(g); c.fill(); c.move_to(121, 6); c.line_to(128, 0); c.line_to(135, 6); c.line_to(128, 12); c.close_path(); k.fill("#f6d27a"); k.save("sk_divider")


def medal():
    n = 192; k = C(n, n); c = k.c; m = n / 2                 # cincin jurus: emas tebal bertitik di 8 arah
    def ring(rr, w, src):
        c.new_path(); c.arc(m, m, rr, 0, 2 * math.pi); c.set_line_width(w)
        if src is None: c.set_source_rgba(.09, .045, .03, 1)
        else: k.grad(m - rr, m + rr, src)
        c.stroke()
    ring(80, 22, None); ring(80, 15, GOLD); ring(86, 1.6, [(0, "#fffbe0"), (1, "#7a4a18")]); ring(73, 2.2, [(0, "#5a3210"), (1, "#ffe9a8")])
    for i in range(8):
        a = i * math.pi / 4
        if i % 2 == 0: gem(k, m + math.cos(a) * 81, m + math.sin(a) * 81, 9.5)
        else:
            x, y = m + math.cos(a) * 80, m + math.sin(a) * 80
            c.arc(x, y, 5.4, 0, 7); k.fill("#4a2a10"); c.arc(x - .8, y - 1, 4, 0, 7); k.fill("#ffe6a0")
    k.save("sk_ring")
    k = C(n, n); c = k.c                                     # isi medali: abu-abu bola, diwarnai
    c.arc(m, m, 76, 0, 7); c.clip(); g = cairo.RadialGradient(m, m * .6, 4, m, m, 84)
    for t, v in ((0, 1), (.55, .66), (1, .26)): g.add_color_stop_rgba(t, v, v, v, 1)
    c.set_source(g); c.paint(); c.save(); c.translate(m, m * .58); c.scale(1, .56); c.arc(0, 0, 54, 0, 7); c.restore(); k.grad(m * .25, m * .95, [(0, 1, .42), (1, 1, .02)]); c.fill(); k.save("sk_orb")


def bars():
    W, H, p = 160, 48, 5
    k = C(W, H); c = k.c; rrect(c, p, p, W - 2 * p, H - 2 * p, 13); k.grad(p, H - p, [(0, "#060305"), (1, "#2a1a1e")]); c.fill(); k.save("sk_bar_bg")
    k = C(W, H); rim(k, rrect, p, p, W - 2 * p, H - 2 * p, 13, 4.4); k.save("sk_bar_rim")
    k = C(16, 48); k.grad(0, 48, [(0, 1), (.42, .84), (.5, .66), (1, .5)]); k.c.paint(); k.save("sk_bar_fill")


for f in (button, card, pill, panel, header, medal, bars): f()


def icons():
    """Glif HUD krem berbayang lembut (128 px): jeda, main, tambah, kurang, kembali, tutup, gir, tombol geser."""
    def one(name, draw):
        n = 128; k = C(n, n); c = k.c; c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
        for dy, wd, col in ((4, 12, (.05, .02, .02, .55)), (0, 11, (.13, .06, .03, 1)), (0, 0, None)):
            c.save(); c.translate(0, dy); draw(c)
            if col: c.set_source_rgba(*col); c.set_line_width(wd); c.stroke_preserve(); c.fill()
            else: k.grad(24, 104, [(0, "#fffdf2"), (.55, "#ffeec4"), (1, "#eec47a")]); c.fill()
            c.restore()
        k.save("sk_ic_" + name)
    def box(c, x, y, w, h, r=6):
        c.new_sub_path(); c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2); c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi); c.close_path()
    def poly(c, pts):
        c.new_sub_path(); c.move_to(*pts[0]); [c.line_to(*q) for q in pts[1:]]; c.close_path()
    one("pause", lambda c: (box(c, 34, 28, 22, 72), box(c, 72, 28, 22, 72)))
    one("play", lambda c: poly(c, [(42, 26), (100, 64), (42, 102)]))
    one("plus", lambda c: poly(c, [(54, 26), (74, 26), (74, 54), (102, 54), (102, 74), (74, 74), (74, 102), (54, 102), (54, 74), (26, 74), (26, 54), (54, 54)]))
    one("minus", lambda c: box(c, 26, 54, 76, 20))
    one("back", lambda c: poly(c, [(22, 64), (62, 26), (62, 50), (104, 50), (104, 78), (62, 78), (62, 102)]))
    def cross(c):
        c.translate(64, 64); c.rotate(math.pi / 4); c.translate(-64, -64); poly(c, [(54, 24), (74, 24), (74, 54), (104, 54), (104, 74), (74, 74), (74, 104), (54, 104), (54, 74), (24, 74), (24, 54), (54, 54)])
    one("close", cross)
    W, H = 112, 60                                           # sakelar: lintasan (diwarnai) & kenop emas
    k = C(W, H); c = k.c; rrect(c, 5, 5, W - 10, H - 10, H / 2 - 5); c.clip(); k.grad(5, H - 5, [(0, .42), (.5, .72), (1, .95)]); c.paint(); c.reset_clip(); rim(k, rrect, 5, 5, W - 10, H - 10, H / 2 - 5, 4); k.save("sk_switch")
    k = C(60, 60); c = k.c; c.arc(30, 32, 22, 0, 7); k.fill("#000000", .45); c.arc(30, 30, 22, 0, 7); k.fill("#3a1d0c"); c.arc(30, 30, 19.5, 0, 7); k.grad(10, 50, [(0, "#fffbe6"), (.5, "#f3cf80"), (1, "#c38a35")]); c.fill(); c.arc(30, 30, 12, 0, 7); k.grad(18, 42, [(0, "#d9a24a"), (1, "#fff0bd")]); c.fill(); k.save("sk_knob")
    k = C(64, 64); c = k.c                                   # pelat nama: gelap memudar ke atas
    k.grad(0, 64, [(0, "#0a0508", 0), (.45, "#0a0508", .72), (1, "#0a0508", .9)]); c.paint(); k.save("sk_plate")


def radial():
    """Atlas 8x4 sapuan cooldown (32 langkah): bagian yang belum pulih gelap, searah jarum jam dari atas."""
    n = 128; k = C(n * 8, n * 4); c = k.c
    for i in range(32):
        x, y = i % 8 * n + n / 2, i // 8 * n + n / 2; f = (i + 1) / 32
        c.move_to(x, y); c.arc(x, y, n * .47, -math.pi / 2 + (1 - f) * 2 * math.pi, 1.5 * math.pi); c.close_path(); c.set_source_rgba(0, 0, 0, 1); c.fill()
    k.save("sk_radial")


def backdrop():
    """Latar menu lembut: gambar layar utama diburamkan & digelapkan, vinyet hangat."""
    import cv2, numpy as np
    src = os.path.join(os.path.dirname(__file__), "../../Assets/NusantaraTD/Resources/UI/bg_main_menu.png")
    a = cv2.resize(cv2.imread(src), (672, 378), interpolation=cv2.INTER_AREA)
    a = cv2.GaussianBlur(a, (0, 0), 6).astype(np.float32) / 255
    y, x = np.mgrid[0:378, 0:672]; d = np.hypot((x / 671 - .5) * 1.1, (y / 377 - .45))
    a = a * (1.0 - .75 * np.clip((d - .25) / .5, 0, 1))[..., None] * .8 + np.array([.045, .03, .05])
    a += (np.random.RandomState(1).rand(378, 672, 1) - .5) / 255 * 2
    cv2.imwrite(f"{OUT}/bg_menu_soft.png", (np.clip(a, 0, 1) * 255).astype(np.uint8)); print("bg_menu_soft")


for f in (icons, radial, backdrop): f()
