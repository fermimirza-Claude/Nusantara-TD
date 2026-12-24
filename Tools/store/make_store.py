"""Merakit materi Google Play dari foto & klip asli game (ShotRunner -ntdonly toko / klip1..6).

    python3 Tools/store/make_store.py <folder_foto> <folder_keluar>

Hasil: 8 screenshot 1920x1080 per bahasa, grafis fitur 1024x500, ikon 512, video 1920x1080 ±30 detik per bahasa."""
import glob
import os
import subprocess
import sys

import cairocffi as cairo
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(ROOT, "Assets", "NusantaraTD", "Resources")
W, H = 1920, 1080
SHOTS = [  # berkas foto, teks Indonesia, teks Inggris
    ("1_battle0", "Pertahankan desa dari makhluk gaib", "Defend the village from the spirit world"),
    ("4_boss", "Taklukkan boss legenda tiap wilayah", "Take down a legendary boss in every region"),
    ("5_menara", "Pilih cabang dan gabungkan elemen menara", "Branch your towers and fuse their elements"),
    ("2_battle34", "100 stage dari Aceh sampai Papua", "100 stages from Aceh to Papua"),
    ("6_Hero", "20 pahlawan dengan jurus sendiri", "20 heroes, each with a signature skill"),
    ("7_Bestiari", "29 makhluk dari cerita rakyat Nusantara", "29 creatures from Indonesian folklore"),
    ("3_battle64", "Tiap makhluk menuntut siasat berbeda", "Every creature calls for a new tactic"),
    ("8_Pusaka", "Perkuat pusaka leluhurmu", "Grow the power of your ancestors"),
]
CLIPS = [(1, "Gerbang alam gaib terbuka", "The gate to the spirit world is open"), (2, "Bangun dan tingkatkan menaramu", "Build and upgrade your towers"),
         (3, "Hadapi boss legenda", "Face legendary bosses"), (4, "29 makhluk cerita rakyat", "29 creatures of folklore"),
         (5, "20 pahlawan Nusantara", "20 heroes of the archipelago"), (6, "100 stage, dari Aceh sampai Papua", "100 stages, from Aceh to Papua")]


def fonts():
    os.makedirs(os.path.expanduser("~/.fonts"), exist_ok=True)
    for f in glob.glob(os.path.join(RES, "Fonts", "NTD_*.ttf")):
        dst = os.path.expanduser("~/.fonts/" + os.path.basename(f))
        open(dst, "wb").write(open(f, "rb").read())
    subprocess.run(["fc-cache", "-f"], check=False)
    out = {}
    for k in ("NTD_Title", "NTD_BodyBold"):
        out[k] = subprocess.run(["fc-scan", "-f", "%{family[0]}", os.path.join(RES, "Fonts", k + ".ttf")], capture_output=True, text=True).stdout
    return out


def surf(im):
    im = im.convert("RGBA")
    r, g, b, a = im.split()
    return cairo.ImageSurface.create_for_data(bytearray(Image.merge("RGBA", (b, g, r, a)).tobytes()), cairo.FORMAT_ARGB32, im.width, im.height)


def text(c, s, x, y, size, family, color=(1, 0.86, 0.42), maxw=None, stroke=0.1):
    c.select_font_face(family, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD)
    c.set_font_size(size)
    w = c.text_extents(s)[4]
    if maxw and w > maxw:
        size *= maxw / w
        c.set_font_size(size)
        w = maxw
    c.move_to(x - w / 2, y)
    c.text_path(s)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_source_rgba(0.1, 0.03, 0.03, 0.95)
    c.set_line_width(size * stroke * 2)
    c.stroke_preserve()
    c.set_source_rgb(*color)
    c.fill()


def cover(im, w, h, cx=0.5, cy=0.5):
    k = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = int((im.width - w) * cx), int((im.height - h) * cy)
    return im.crop((x, y, x + w, y + h))


def screenshot(photo, caption, dst, fam):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    c = cairo.Context(s)
    c.set_source_surface(surf(cover(Image.open(os.path.join(RES, "UI", "bg_menu_soft.png")).convert("RGB"), W, H)))
    c.paint()
    im = Image.open(photo).convert("RGB")
    w = 1840
    h = round(im.height * w / im.width)
    x, y = (W - w) // 2, H - h - 36
    c.set_source_rgb(0.86, 0.66, 0.3)
    c.rectangle(x - 5, y - 5, w + 10, h + 10)
    c.fill()
    c.set_source_surface(surf(im.resize((w, h), Image.LANCZOS)), x, y)
    c.paint()
    text(c, caption, W / 2, y - 62, 82, fam, maxw=W - 160)
    s.write_to_png("/tmp/_s.png")
    Image.open("/tmp/_s.png").convert("RGB").save(dst)


def feature(photo, dst, fam):
    s = surf(cover(Image.open(photo).convert("RGB"), 1024, 500, cy=0.45))
    c = cairo.Context(s)
    g = cairo.LinearGradient(0, 0, 0, 500)
    g.add_color_stop_rgba(0, 0.06, 0.02, 0.05, 0.15)
    g.add_color_stop_rgba(0.45, 0.06, 0.02, 0.05, 0.55)
    g.add_color_stop_rgba(1, 0.06, 0.02, 0.05, 0.2)
    c.set_source(g)
    c.paint()
    text(c, "NUSANTARA", 512, 245, 124, fam)
    text(c, "TOWER DEFENSE", 512, 325, 58, fam, color=(1, 0.96, 0.86))
    s.write_to_png("/tmp/_f.png")
    Image.open("/tmp/_f.png").convert("RGB").save(dst)


def caption_png(s_, dst, fam, end=False):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    c = cairo.Context(s)
    if end:
        text(c, "NUSANTARA", W / 2, 520, 220, fam)
        text(c, "TOWER DEFENSE", W / 2, 660, 104, fam, color=(1, 0.96, 0.86))
        text(c, s_, W / 2, 820, 60, fam, color=(1, 0.96, 0.86))
    else:
        text(c, s_, W / 2, 975, 84, fam, maxw=W - 160)
    s.write_to_png(dst)


def video(src, dst, lang, fam):
    music = os.path.join(RES, "Audio", "music_boss.ogg")
    cmd, flt, n, total = ["ffmpeg", "-y", "-loglevel", "error"], [], 0, 5.0
    for k, idt, ent in CLIPS:
        cap = "/tmp/_cap%d_%s.png" % (k, lang)
        dur = len(glob.glob(os.path.join(src, "klip%d_*.jpg" % k))) / 24.0   # perekaman bisa berhenti sebelum frame ke-96
        total += dur
        caption_png(idt if lang == "id" else ent, cap, fam)
        cmd += ["-framerate", "24", "-i", os.path.join(src, "klip%d_%%03d.jpg" % k), "-loop", "1", "-t", "4", "-framerate", "24", "-i", cap]
        flt.append("[%d:v]scale=%d:%d:force_original_aspect_ratio=increase,crop=%d:%d,setsar=1[v%d];[%d:v]format=rgba,fade=in:st=0.25:d=0.3:alpha=1,fade=out:st=%.2f:d=0.35:alpha=1[c%d];"
                   "[v%d][c%d]overlay=shortest=1,fade=in:st=0:d=0.2,fade=out:st=%.2f:d=0.2,format=yuv420p[o%d]" % (n, W, H, W, H, k, n + 1, dur - 0.5, k, k, k, dur - 0.2, k))
        n += 2
    end = "/tmp/_end_%s.png" % lang
    caption_png("Tanpa iklan. Bisa dimainkan offline." if lang == "id" else "No ads. Play offline.", end, fam, end=True)
    bg = "/tmp/_bg.png"
    cover(Image.open(os.path.join(RES, "UI", "bg_main_menu.png")).convert("RGB"), W, H).save(bg)
    cmd += ["-loop", "1", "-t", "5", "-framerate", "24", "-i", bg, "-loop", "1", "-t", "5", "-framerate", "24", "-i", end, "-i", music]
    flt.append("[%d:v][%d:v]overlay,setsar=1,fade=in:st=0:d=0.4,fade=out:st=4.4:d=0.6,format=yuv420p[oe]" % (n, n + 1))
    flt.append("".join("[o%d]" % k for k, _, _ in CLIPS) + "[oe]concat=n=7:v=1:a=0[v]")
    flt.append("[%d:a]atrim=0:%.2f,afade=in:d=0.5,afade=out:st=%.2f:d=2,loudnorm=I=-16:TP=-1.5[a]" % (n + 2, total, total - 2))
    cmd += ["-filter_complex", ";".join(flt), "-map", "[v]", "-map", "[a]", "-r", "24", "-c:v", "libx264", "-crf", "24", "-maxrate", "16M", "-bufsize", "32M", "-preset", "medium", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", dst]
    subprocess.run(cmd, check=True)


if __name__ == "__main__":
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    fam = fonts()["NTD_Title"]
    for lang in ("id", "en"):
        for i, (f, a, b) in enumerate(SHOTS):
            p = os.path.join(src, "toko_%s_%s.jpg" % (lang, f))
            if os.path.exists(p):
                screenshot(p, a if lang == "id" else b, os.path.join(out, "screenshot_%s_%d.png" % (lang, i + 1)), fam)
        if os.path.exists(os.path.join(src, "klip6_000.jpg")):
            video(src, os.path.join(out, "video_%s.mp4" % lang), lang, fam)
    art = os.path.join(ROOT, "Assets", "NusantaraTD", "Art")
    bg = Image.open(os.path.join(art, "icon_bg.png")).convert("RGBA")
    fg = Image.open(os.path.join(art, "icon_fg.png")).convert("RGBA").resize(bg.size, Image.LANCZOS)
    ic = Image.alpha_composite(bg, fg)
    m = round(ic.width / 6)                    # ikon adaptif: 2/3 tengah yang terlihat di HP
    ic = ic.crop((m, m, ic.width - m, ic.height - m)).convert("RGB")
    # Sudut di luar bingkai membulat berwarna putih/bergerigi: Google Play membulatkan sendiri, jadi isi dengan warna gelap.
    mask = Image.new("L", (ic.width * 4, ic.height * 4), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, mask.width - 1, mask.height - 1), radius=int(mask.width * 0.2), fill=255)
    ic = Image.composite(ic, Image.new("RGB", ic.size, (38, 24, 20)), mask.resize(ic.size, Image.LANCZOS))
    ic.resize((512, 512), Image.LANCZOS).save(os.path.join(out, "ikon_512.png"))
    feature(os.path.join(RES, "UI", "bg_main_menu.png"), os.path.join(out, "grafis_fitur.png"), fam)
