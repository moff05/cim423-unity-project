"""Day 181 UI art generator.

Draws every sprite the menus and HUD use, so none of the UI is stock Unity
art. Everything is drawn at 4x and downsampled for clean edges.

    python3 Tools/gen_ui.py <fonts dir>

Writes PNGs to Assets/Art/UI/Sprites. The look is a salvage pilot's HUD:
dark navy glass, chamfered corners, cyan for information, amber for things
you can press (amber matches the gold glow on in-world interactables).
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

SS = 4
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Art", "UI", "Sprites")
FONTS = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "Assets", "Art", "UI", "Fonts")

NAVY = (8, 18, 30)
NAVY2 = (14, 32, 50)
CYAN = (89, 217, 255)
AMBER = (255, 184, 64)
RED = (255, 92, 78)
GREY = (120, 135, 150)
WHITE = (235, 247, 255)


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size * SS)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def save(img, name):
    w, h = img.size
    img = img.resize((w // SS, h // SS), Image.LANCZOS)
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, img.size)


def chamfer(x0, y0, x1, y1, c, corners="tl,br"):
    """Polygon for a rectangle with the named corners cut at 45 degrees."""
    cs = corners.split(",")
    pts = []
    pts += [(x0, y0 + c), (x0 + c, y0)] if "tl" in cs else [(x0, y0)]
    pts += [(x1 - c, y0), (x1, y0 + c)] if "tr" in cs else [(x1, y0)]
    pts += [(x1, y1 - c), (x1 - c, y1)] if "br" in cs else [(x1, y1)]
    pts += [(x0 + c, y1), (x0, y1 - c)] if "bl" in cs else [(x0, y1)]
    return pts


def glow(img, radius):
    """Soft outer glow from the image's own alpha."""
    g = img.filter(ImageFilter.GaussianBlur(radius * SS))
    out = Image.alpha_composite(g, img)
    return out


def rgba(c, a):
    return (c[0], c[1], c[2], int(a))


# ------------------------------------------------------------------ panels

def panel(name, size=256, cut=34, accent=CYAN, fill_a=245, brackets=True):
    """9-slice panel: navy glass, chamfered TL/BR, thin outline, corner brackets."""
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    s = size * SS
    m = 6 * SS
    c = cut * SS
    poly = chamfer(m, m, s - m, s - m, c)
    # Vertical gradient fill.
    grad = Image.new("RGBA", img.size)
    gd = ImageDraw.Draw(grad)
    for y in range(s):
        t = y / s
        col = tuple(int(NAVY2[i] * (1 - t) + NAVY[i] * t) for i in range(3))
        gd.line([(0, y), (s, y)], fill=rgba(col, fill_a))
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    img.paste(grad, (0, 0), mask)
    d = ImageDraw.Draw(img)
    d.line(poly + [poly[0]], fill=rgba(accent, 150), width=2 * SS, joint="curve")
    if brackets:
        L = 30 * SS
        w = 4 * SS
        # Bright brackets on the two square corners.
        d.line([(m, s - m - L), (m, s - m), (m + L, s - m)], fill=rgba(accent, 255), width=w, joint="curve")
        d.line([(s - m - L, m), (s - m, m), (s - m, m + L)], fill=rgba(accent, 255), width=w, joint="curve")
        # Bright edge on the chamfers.
        d.line([poly[0], poly[1]], fill=rgba(accent, 255), width=w)
        d.line([poly[4], poly[5]], fill=rgba(accent, 255), width=w)
    save(img, name)


def tab(name, w=320, h=64, col=CYAN):
    """Speaker name tag: slanted parallelogram."""
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    W, H = w * SS, h * SS
    k = 22 * SS
    d.polygon([(0, H), (k, 0), (W, 0), (W - k, H)], fill=rgba(col, 255))
    save(img, name)


def button(name, state, col=AMBER, w=320, h=96, cut=22):
    m = 8
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    W, H = w * SS, h * SS
    M = m * SS
    poly = chamfer(M, M, W - M, H - M, cut * SS, "tl,br")
    if state == "normal":
        d.polygon(poly, fill=rgba(NAVY, 230))
        d.line(poly + [poly[0]], fill=rgba(col, 220), width=3 * SS)
        # Leading tick on the left edge.
        d.rectangle([M + 10 * SS, H / 2 - 12 * SS, M + 14 * SS, H / 2 + 12 * SS], fill=rgba(col, 255))
    elif state == "hover":
        layer = canvas(w, h)
        ImageDraw.Draw(layer).line(poly + [poly[0]], fill=rgba(col, 255), width=6 * SS)
        img = glow(layer, 5)
        d = ImageDraw.Draw(img)
        d.polygon(poly, fill=rgba(col, 80))
        d.line(poly + [poly[0]], fill=rgba(col, 255), width=4 * SS)
        # Two chevrons point at the label.
        for i, x in enumerate([M + 10 * SS, M + 24 * SS]):
            d.line([(x, H / 2 - 14 * SS), (x + 10 * SS, H / 2), (x, H / 2 + 14 * SS)], fill=rgba(col, 255), width=4 * SS)
    elif state == "pressed":
        d.polygon(poly, fill=rgba(col, 255))
        d.line(poly + [poly[0]], fill=rgba(WHITE, 255), width=3 * SS)
    elif state == "disabled":
        d.polygon(poly, fill=rgba(NAVY, 180))
        d.line(poly + [poly[0]], fill=rgba(GREY, 140), width=2 * SS)
    save(img, name)


def key(name, state, w=96, h=96):
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    W, H = w * SS, h * SS
    M = 5 * SS
    poly = chamfer(M, M, W - M, H - M, 14 * SS, "tl,br")
    if state == "normal":
        d.polygon(poly, fill=rgba(NAVY2, 235))
        d.line(poly + [poly[0]], fill=rgba(CYAN, 120), width=2 * SS)
    elif state == "hover":
        d.polygon(poly, fill=rgba(CYAN, 90))
        d.line(poly + [poly[0]], fill=rgba(CYAN, 255), width=4 * SS)
    else:
        d.polygon(poly, fill=rgba(CYAN, 255))
    save(img, name)


def toggle(name, on):
    """Small switch shown inside the comfort buttons."""
    w, h = 112, 56
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    W, H = w * SS, h * SS
    r = H // 2 - 4 * SS
    d.rounded_rectangle([4 * SS, 4 * SS, W - 4 * SS, H - 4 * SS], radius=r, fill=rgba(CYAN if on else NAVY2, 200 if on else 255), outline=rgba(CYAN, 255), width=3 * SS)
    cx = W - 4 * SS - r if on else 4 * SS + r
    d.ellipse([cx - r + 6 * SS, H / 2 - r + 6 * SS, cx + r - 6 * SS, H / 2 + r - 6 * SS], fill=rgba(WHITE, 255))
    save(img, name)


# ------------------------------------------------------------------- icons
# White on transparent, tinted in Unity.

def icon(fn, name, size=128):
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    fn(d, size * SS)
    save(img, name)


def W_(s, k=1.0):
    return int(s * 0.045 * k)


def ic_trigger(d, s):
    # Quest controller from the side: grip + ring, trigger highlighted.
    w = W_(s)
    d.rounded_rectangle([s * .38, s * .30, s * .62, s * .90], radius=s * .1, outline="white", width=w)
    d.ellipse([s * .22, s * .08, s * .78, s * .42], outline="white", width=w)
    d.polygon([(s * .38, s * .46), (s * .22, s * .52), (s * .24, s * .66), (s * .38, s * .62)], fill="white")
    d.line([(s * .08, s * .58), (s * .16, s * .58)], fill="white", width=w)
    d.line([(s * .10, s * .46), (s * .17, s * .51)], fill="white", width=w)
    d.line([(s * .10, s * .70), (s * .17, s * .65)], fill="white", width=w)


def ic_stick(d, s, arrows="move"):
    w = W_(s)
    c = s / 2
    d.ellipse([c - s * .14, c - s * .14, c + s * .14, c + s * .14], fill="white")
    d.ellipse([c - s * .30, c - s * .30, c + s * .30, c + s * .30], outline="white", width=w)
    a = s * .08
    if arrows == "move":
        for ang in range(0, 360, 90):
            r = math.radians(ang)
            px, py = c + math.cos(r) * s * .42, c + math.sin(r) * s * .42
            nx, ny = math.cos(r), math.sin(r)
            d.polygon([(px + nx * a, py + ny * a), (px - ny * a, py + nx * a), (px + ny * a, py - nx * a)], fill="white")
    else:
        for sgn in (-1, 1):
            px = c + sgn * s * .42
            d.polygon([(px + sgn * a, c), (px, c - a), (px, c + a)], fill="white")
        d.arc([c - s * .44, c - s * .44, c + s * .44, c + s * .44], 200, 340, fill="white", width=w)


def ic_diamond(d, s):
    c = s / 2
    r = s * .40
    d.polygon([(c, c - r), (c + r, c), (c, c + r), (c - r, c)], outline="white", width=W_(s, 1.2))
    r2 = s * .2
    d.polygon([(c, c - r2), (c + r2, c), (c, c + r2), (c - r2, c)], fill="white")


def ic_log(d, s):
    w = W_(s)
    d.rounded_rectangle([s * .22, s * .10, s * .78, s * .90], radius=s * .06, outline="white", width=w)
    for i, y in enumerate([.28, .40, .52, .64]):
        d.line([(s * .32, s * y), (s * (.68 if i % 2 == 0 else .56), s * y)], fill="white", width=w)
    d.ellipse([s * .46, s * .74, s * .54, s * .82], fill="white")


def ic_echo(d, s):
    # ECHO: concentric rings around a pupil, like a camera iris.
    c = s / 2
    w = W_(s)
    d.ellipse([c - s * .44, c - s * .44, c + s * .44, c + s * .44], outline="white", width=w)
    d.arc([c - s * .32, c - s * .32, c + s * .32, c + s * .32], 20, 160, fill="white", width=w)
    d.arc([c - s * .32, c - s * .32, c + s * .32, c + s * .32], 200, 340, fill="white", width=w)
    d.ellipse([c - s * .14, c - s * .14, c + s * .14, c + s * .14], fill="white")


def ic_crew(d, s):
    w = W_(s)
    c = s / 2
    d.ellipse([c - s * .17, s * .14, c + s * .17, s * .48], outline="white", width=w)
    d.arc([c - s * .34, s * .58, c + s * .34, s * 1.22], 180, 360, fill="white", width=w)
    # Headset: ear cups and a boom mic.
    d.rounded_rectangle([c - s * .25, s * .26, c - s * .17, s * .38], radius=s * .02, fill="white")
    d.rounded_rectangle([c + s * .17, s * .26, c + s * .25, s * .38], radius=s * .02, fill="white")
    d.line([(c + s * .21, s * .38), (c + s * .21, s * .46), (c + s * .06, s * .46)], fill="white", width=w // 2 + 1)


def ic_radio(d, s):
    w = W_(s)
    c = s / 2
    d.ellipse([c - s * .07, c - s * .07, c + s * .07, c + s * .07], fill="white")
    for r in (.2, .33, .46):
        d.arc([c - s * r, c - s * r, c + s * r, c + s * r], -50, 50, fill="white", width=w)
        d.arc([c - s * r, c - s * r, c + s * r, c + s * r], 130, 230, fill="white", width=w)


def ic_chevron(d, s):
    w = W_(s, 1.6)
    d.line([(s * .3, s * .2), (s * .62, s * .5), (s * .3, s * .8)], fill="white", width=w, joint="curve")


def ic_seal(d, s):
    w = W_(s)
    d.rounded_rectangle([s * .2, s * .44, s * .8, s * .88], radius=s * .05, outline="white", width=w)
    d.arc([s * .32, s * .16, s * .68, s * .62], 180, 360, fill="white", width=w)
    d.line([(s * .32, s * .39), (s * .32, s * .46)], fill="white", width=w)
    d.line([(s * .68, s * .39), (s * .68, s * .46)], fill="white", width=w)
    d.ellipse([s * .45, s * .58, s * .55, s * .68], fill="white")
    d.line([(s * .5, s * .66), (s * .5, s * .78)], fill="white", width=w)


def ic_artifact(d, s):
    w = W_(s)
    c = s / 2
    d.polygon([(c, s * .08), (s * .68, c), (c, s * .92), (s * .32, c)], outline="white", width=w)
    d.line([(c, s * .08), (c, s * .92)], fill="white", width=w // 2)
    d.ellipse([s * .06, s * .40, s * .94, s * .60], outline="white", width=w)


def ic_beacon(d, s):
    w = W_(s)
    c = s / 2
    d.polygon([(c, s * .34), (s * .62, s * .9), (s * .38, s * .9)], outline="white", width=w)
    d.ellipse([c - s * .06, s * .24, c + s * .06, s * .36], fill="white")
    for r in (.18, .3):
        d.arc([c - s * r, s * .3 - s * r, c + s * r, s * .3 + s * r], 200, 340, fill="white", width=w)


def ic_hand(d, s):
    # Pointer reticle used as the in-world "press here" prompt.
    w = W_(s, 1.2)
    c = s / 2
    for ang in (45, 135, 225, 315):
        r = math.radians(ang)
        x, y = c + math.cos(r) * s * .40, c + math.sin(r) * s * .40
        dx, dy = math.copysign(s * .14, -math.cos(r)), math.copysign(s * .14, -math.sin(r))
        d.line([(x + dx, y), (x, y), (x, y + dy)], fill="white", width=w)
    d.ellipse([c - s * .1, c - s * .1, c + s * .1, c + s * .1], fill="white")


# ---------------------------------------------------------------- big art

def logo():
    """Title lockup: mission patch + DAY 181 + subtitle line."""
    w, h = 1200, 360
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    S = SS
    # Patch, drawn on its own layer and clipped to the circle.
    cx, cy, r = 180 * S, 180 * S, 150 * S
    patch = canvas(w, h)
    p = ImageDraw.Draw(patch)
    p.rectangle([0, 0, w * S, h * S], fill=rgba(NAVY, 255))
    for (x, y) in [(-80, -95), (60, -110), (100, -80), (-115, -40), (20, -60)]:
        p.ellipse([cx + x * S - 4 * S, cy + y * S - 4 * S, cx + x * S + 4 * S, cy + y * S + 4 * S], fill=rgba(WHITE, 255))
    p.ellipse([cx - 260 * S, cy + 50 * S, cx + 260 * S, cy + 560 * S], fill=rgba(NAVY2, 255), outline=rgba(CYAN, 200), width=3 * S)
    # Orbit ring behind the station, station, then the front half of the ring.
    ob = [cx - 125 * S, cy - 48 * S, cx + 125 * S, cy + 48 * S]
    p.arc(ob, 180, 360, fill=rgba(AMBER, 160), width=3 * S)
    p.rectangle([cx - 70 * S, cy - 7 * S, cx + 70 * S, cy + 7 * S], fill=rgba(WHITE, 255))
    p.rectangle([cx - 104 * S, cy - 30 * S, cx - 74 * S, cy + 30 * S], fill=rgba(WHITE, 255))
    p.rectangle([cx + 74 * S, cy - 30 * S, cx + 104 * S, cy + 30 * S], fill=rgba(WHITE, 255))
    p.ellipse([cx - 24 * S, cy - 24 * S, cx + 24 * S, cy + 24 * S], fill=rgba(AMBER, 255))
    p.arc(ob, 0, 180, fill=rgba(AMBER, 255), width=5 * S)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
    img.paste(patch, (0, 0), mask)
    d = ImageDraw.Draw(img)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=rgba(CYAN, 255), width=6 * S)
    d.ellipse([cx - r + 16 * S, cy - r + 16 * S, cx + r - 16 * S, cy + r - 16 * S], outline=rgba(CYAN, 110), width=2 * S)
    # Wordmark.
    big = font("Rajdhani-Bold.ttf", 210)
    text = canvas(w, h)
    ImageDraw.Draw(text).text((370 * S, 10 * S), "DAY 181", font=big, fill=rgba(WHITE, 255))
    img = Image.alpha_composite(img, glow(text, 6))
    d = ImageDraw.Draw(img)
    small = font("SpaceMono-Bold.ttf", 26)
    d.rectangle([374 * S, 246 * S, 420 * S, 252 * S], fill=rgba(AMBER, 255))
    d.text((434 * S, 230 * S), "SALVAGE CONTRACT  //  DERELICT RESEARCH STATION", font=small, fill=rgba(CYAN, 255))
    save(img, "logo_day181")


def emblem(name, fn, col):
    """End-screen emblem: hex frame with an icon inside."""
    size = 384
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    s = size * SS
    c = s / 2
    pts = [(c + math.cos(math.radians(a)) * s * .46, c + math.sin(math.radians(a)) * s * .46) for a in range(-90, 270, 60)]
    d.polygon(pts, fill=rgba(NAVY, 240))
    layer = canvas(size, size)
    ImageDraw.Draw(layer).line(pts + [pts[0]], fill=rgba(col, 255), width=8 * SS, joint="curve")
    img = Image.alpha_composite(img, glow(layer, 8))
    inner = Image.new("RGBA", (s // 2, s // 2), (0, 0, 0, 0))
    fn(ImageDraw.Draw(inner), s // 2)
    tint = Image.new("RGBA", inner.size, rgba(col, 255))
    tint.putalpha(inner.getchannel("A"))
    img.alpha_composite(tint, (s // 4, s // 4))
    save(img, name)


def divider():
    w, h = 512, 16
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    W, H = w * SS, h * SS
    d.line([(0, H / 2), (W * .42, H / 2)], fill=rgba(CYAN, 200), width=2 * SS)
    d.line([(W * .58, H / 2), (W, H / 2)], fill=rgba(CYAN, 200), width=2 * SS)
    c = W / 2
    for dx in (-30, 0, 30):
        x = c + dx * SS
        d.polygon([(x, H / 2 - 6 * SS), (x + 6 * SS, H / 2), (x, H / 2 + 6 * SS), (x - 6 * SS, H / 2)], fill=rgba(AMBER if dx == 0 else CYAN, 255))
    save(img, "divider")


def prompt_ring(name, col, label_icon):
    """In-world hover prompt: ring + icon, drawn over the object you point at."""
    size = 256
    img = canvas(size, size)
    s = size * SS
    c = s / 2
    layer = canvas(size, size)
    ld = ImageDraw.Draw(layer)
    ld.ellipse([c - s * .42, c - s * .42, c + s * .42, c + s * .42], outline=rgba(col, 255), width=7 * SS)
    # Tick marks around the ring.
    for a in range(0, 360, 30):
        r = math.radians(a)
        ld.line([(c + math.cos(r) * s * .44, c + math.sin(r) * s * .44), (c + math.cos(r) * s * .48, c + math.sin(r) * s * .48)], fill=rgba(col, 255), width=4 * SS)
    img = glow(layer, 6)
    d = ImageDraw.Draw(img)
    d.ellipse([c - s * .38, c - s * .38, c + s * .38, c + s * .38], fill=rgba(NAVY, 200))
    inner = Image.new("RGBA", (s // 2, s // 2), (0, 0, 0, 0))
    label_icon(ImageDraw.Draw(inner), s // 2)
    tint = Image.new("RGBA", inner.size, rgba(col, 255))
    tint.putalpha(inner.getchannel("A"))
    img.alpha_composite(tint, (s // 4, s // 4))
    save(img, name)


def vignette_bg():
    """Soft radial backdrop behind the start and end panels."""
    w, h = 512, 512
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for y in range(h):
        for x in range(w):
            dx, dy = (x - w / 2) / (w / 2), (y - h / 2) / (h / 2)
            r = min(1.0, math.sqrt(dx * dx + dy * dy))
            a = int(255 * (0.55 + 0.4 * r))
            px[x, y] = (4, 10, 18, a)
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, "backdrop.png"))
    print("wrote backdrop")


if __name__ == "__main__":
    panel("panel_main", fill_a=255)
    panel("panel_dialogue", cut=28)
    panel("panel_warn", accent=RED)
    panel("panel_hud", cut=20, fill_a=170, brackets=False)
    tab("tab_cyan", col=CYAN)
    tab("tab_amber", col=AMBER)
    tab("tab_red", col=RED)
    for st in ("normal", "hover", "pressed", "disabled"):
        button("btn_" + st, st)
        button("btn2_" + st, st, col=CYAN)
    for st in ("normal", "hover", "pressed"):
        key("key_" + st, st)
    toggle("switch_on", True)
    toggle("switch_off", False)
    icon(ic_trigger, "icon_trigger")
    icon(lambda d, s: ic_stick(d, s, "move"), "icon_stick_move")
    icon(lambda d, s: ic_stick(d, s, "turn"), "icon_stick_turn")
    icon(ic_diamond, "icon_objective")
    icon(ic_log, "icon_log")
    icon(ic_echo, "icon_echo")
    icon(ic_crew, "icon_crew")
    icon(ic_radio, "icon_radio")
    icon(ic_chevron, "icon_chevron")
    icon(ic_seal, "icon_seal")
    icon(ic_artifact, "icon_artifact")
    icon(ic_beacon, "icon_beacon")
    logo()
    emblem("emblem_day181", ic_artifact, AMBER)
    emblem("emblem_sealed", ic_seal, RED)
    emblem("emblem_logged", ic_beacon, CYAN)
    divider()
    prompt_ring("prompt_amber", AMBER, ic_hand)
    prompt_ring("prompt_cyan", CYAN, ic_log)
    vignette_bg()
