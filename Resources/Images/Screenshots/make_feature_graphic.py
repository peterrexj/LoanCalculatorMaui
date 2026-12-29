"""
Google Play feature graphic, 1024x500.

Drawn from scratch with Pillow rather than cropped from a screenshot, so it stays sharp: the card on
the right is a hand-built mock of the Loan hero (payment, principal/interest split bar, two totals)
using the app's own palette and the same example loan as the store captures. It is rendered at 2x and
scaled down, which is what keeps the small text and the rounded edges clean.

    python3 make_feature_graphic.py                 # -> Store/feature-graphic/feature-graphic.png
    python3 make_feature_graphic.py --scale 1       # draw at 1x (faster, rougher)

Edit COPY and CARD below to change the words or the figures.
"""
import argparse
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

import make_store_images as b

W, H = 1024, 500

COPY = dict(
    kicker="LOAN AFFORDABILITY CALCULATOR",
    line1="Understand your",
    line2="loan repayments",
    sub="Repayments, budget and nine ‘what if’ scenarios.",
    chip="Your financial figures stay on your device",
)

# Same example loan as the store captures (30 years, $2,791 a month).
CARD = dict(
    label="Monthly payment",
    payment="$2,791",
    principal_pct=52,                 # the remainder is interest
    stats=[("Total repaid", "$1,004,930"), ("Interest", "$484,930")],
    # Estimated surplus, copied from the What If ▸ Answer capture the phone variants show ($2,791 repayment,
    # $7,085 net income, $4,294 spare, 28% of income), so a graphic that pairs the card with a phone
    # screenshot never contradicts itself. Change both together if the captures change.
    verdict="STRONG SURPLUS (estimate)",
    afford=[("Est. monthly surplus", "$4,294"), ("Of income", "28%")],
)

MINT = (120, 230, 200)
GOLD = (232, 176, 72)
PRINCIPAL = (95, 189, 176)            # LoanAppChartColor1 (teal)
INTEREST = (224, 164, 88)             # LoanAppChartColor2 (amber)


def _font(px):
    return ImageFont.truetype(b.FONT_BOLD, int(px))


def draw_card(img, s, box, compact=False):
    """The hero-card mock (payment, split bar, totals, affordability) inside `box` (1x px)."""
    cx0, cy0, cx1, cy1 = [v * s for v in box]
    d = ImageDraw.Draw(img)
    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((cx0, cy0 + 10 * s, cx1, cy1 + 10 * s), radius=26 * s, fill=(0, 0, 0, 120))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(14 * s)))

    card = b.gradient((cx1 - cx0, cy1 - cy0), [(44, 90, 102), (29, 49, 80)]).convert("RGBA")
    mask = Image.new("L", card.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, card.width - 1, card.height - 1), radius=26 * s, fill=255)
    img.paste(card, (cx0, cy0), mask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((cx0, cy0, cx1, cy1), radius=26 * s, outline=(150, 210, 215, 150), width=max(2, int(1.5 * s)))

    px = cx0 + 30 * s
    d.text((px, cy0 + 40 * s), CARD["label"], font=_font(17 * s), fill=(214, 232, 236, 210), anchor="ls")
    d.text((px, cy0 + 104 * s), CARD["payment"], font=_font((54 if compact else 60) * s), fill=(255, 255, 255, 255), anchor="ls")

    # split bar: whole bar rounded in interest colour, principal laid over the left share
    bx0, bx1, by0, by1 = px, cx1 - 30 * s, cy0 + 120 * s, cy0 + 138 * s
    bar_w = bx1 - bx0
    split = bx0 + int(bar_w * CARD["principal_pct"] / 100)
    d.rounded_rectangle((bx0, by0, bx1, by1), radius=9 * s, fill=INTEREST + (255,))
    pm = Image.new("L", img.size, 0)
    pd = ImageDraw.Draw(pm)
    pd.rounded_rectangle((bx0, by0, bx1, by1), radius=9 * s, fill=255)
    pd.rectangle((split, by0 - 1, bx1 + 1, by1 + 1), fill=0)
    img.paste(Image.new("RGBA", img.size, PRINCIPAL + (255,)), (0, 0), pm)
    d = ImageDraw.Draw(img)
    lf = _font(15 * s)
    d.text((bx0, by1 + 22 * s), f"{CARD['principal_pct']}% Principal", font=lf, fill=PRINCIPAL + (255,), anchor="ls")
    d.text((bx1, by1 + 22 * s), f"{100 - CARD['principal_pct']}% Interest", font=lf, fill=INTEREST + (255,), anchor="rs")

    colw = (cx1 - cx0 - 60 * s) // 2
    rule = lambda y: d.line((px, cy0 + y * s, cx1 - 30 * s, cy0 + y * s), fill=(255, 255, 255, 50), width=max(1, s))

    def row(cap_y, pairs):
        for i, (cap, val) in enumerate(pairs):
            sx = px + i * colw
            d.text((sx, cy0 + cap_y * s), cap, font=_font(14 * s), fill=(214, 232, 236, 200), anchor="ls")
            d.text((sx, cy0 + (cap_y + 30) * s), val, font=_font((21 if compact else 24) * s), fill=(255, 255, 255, 255), anchor="ls")

    rule(186)
    row(214, CARD["stats"])
    rule(268)
    d.text((px, cy0 + 296 * s), CARD["verdict"], font=_font(15 * s), fill=MINT + (255,), anchor="ls")
    row(326, CARD["afford"])




def build_card(scale=2):
    s = scale
    img = b.gradient((W * s, H * s), [(7, 20, 38), (11, 52, 66), (16, 88, 94)], horizontal=True).convert("RGBA")
    b.glow(img, int(W * 0.78 * s), int(H * 0.5 * s), int(330 * s), int(260 * s), b.GLOW, 60)
    d = ImageDraw.Draw(img)

    # ── left: words ──
    x = 56 * s
    d.text((x, 92 * s), COPY["kicker"], font=_font(15 * s), fill=MINT + (230,), anchor="ls")
    d.rounded_rectangle((x, 106 * s, x + 54 * s, 110 * s), radius=2 * s, fill=GOLD + (255,))
    d.text((x, 186 * s), COPY["line1"], font=_font(52 * s), fill=(255, 255, 255, 255), anchor="ls")
    d.text((x, 248 * s), COPY["line2"], font=_font(52 * s), fill=MINT + (255,), anchor="ls")
    d.text((x, 298 * s), COPY["sub"], font=_font(20 * s), fill=(214, 232, 236, 235), anchor="ls")

    cf = _font(16 * s)
    cw = int(cf.getlength(COPY["chip"])) + 34 * s
    chip = Image.new("RGBA", img.size, (0, 0, 0, 0))      # own layer: ImageDraw overwrites, it does not blend
    ImageDraw.Draw(chip).rounded_rectangle((x, 340 * s, x + cw, 376 * s), radius=18 * s,
                                           fill=(255, 255, 255, 26), outline=MINT + (170,), width=max(1, s))
    img.alpha_composite(chip)
    d = ImageDraw.Draw(img)
    d.text((x + 17 * s, 358 * s), COPY["chip"], font=cf, fill=(235, 248, 245, 255), anchor="lm")

    draw_card(img, s, (596, 52, 972, 448))

    return img


# ── Variants ─────────────────────────────────────────────────────────────────
# A feature graphic is shown small and often cropped, so each variant keeps to three things at most:
# the words, one visual idea, and breathing room. Phones are the app's real screens, framed.

PHONE_CFG = b.DEVICES["iphone"]
TABLET_CFG = b.DEVICES["tablet10"]


def _cap(device, stem):
    cfg = PHONE_CFG if device == "phone" else TABLET_CFG
    return os.path.join(b.HERE, "Captures", cfg["folder"], f"iOS-default-{stem}.png")


def _bg(pal, s):
    img = b.gradient((W * s, H * s), pal["bg"], horizontal=True).convert("RGBA")
    b.glow(img, int(W * 0.80 * s), int(H * 0.5 * s), int(320 * s), int(250 * s), pal["glow"], 55)
    return img


def _words(img, s, pal, kicker, l1, l2, sub, chip=None, size=52):
    """Left-hand copy block. l2 is drawn in the accent colour."""
    d = ImageDraw.Draw(img)
    x, ink, acc = 48 * s, pal["ink"], pal.get("accent", MINT)
    d.text((x, 92 * s), kicker, font=_font(14 * s), fill=acc + (230,), anchor="ls")
    d.rounded_rectangle((x, 104 * s, x + 54 * s, 108 * s), radius=2 * s, fill=GOLD + (255,))
    d.text((x, 174 * s), l1, font=_font(size * s), fill=ink + (255,), anchor="ls")
    d.text((x, 174 * s + int(size * 1.2) * s), l2, font=_font(size * s), fill=acc + (255,), anchor="ls")
    sub_y = 174 + int(size * 1.2) + 50
    d.text((x, sub_y * s), sub, font=_font(19 * s), fill=ink + (225,), anchor="ls")
    if chip:
        cf = _font(15 * s)
        cw = int(cf.getlength(chip)) + 32 * s
        top, bot = (sub_y + 36) * s, (sub_y + 70) * s
        ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(ov).rounded_rectangle((x, top, x + cw, bot), radius=17 * s,
                                             fill=ink + (30,), outline=acc + (170,), width=max(1, s))
        img.alpha_composite(ov)
        ImageDraw.Draw(img).text((x + 16 * s, (top + bot) // 2), chip, font=cf, fill=ink + (255,), anchor="lm")


def _device(img, s, path, cfg, width, cx, top, tilt=0, skin=None):
    """Framed capture, `width` px wide at 1x, centred on cx, top edge at `top`. May bleed off any edge."""
    dev = b.framed_device(path, cfg, width * s, skin=skin)
    sd = b.shadowed(dev, alpha=150)
    if tilt:
        sd = sd.rotate(tilt, resample=Image.BICUBIC, expand=True)
    b._paste_clipped(img, sd, cx * s - sd.width // 2, top * s - (sd.height - dev.height) // 2)


def _chip(img, s, box, lines, ink=(255, 255, 255), fill=(16, 38, 62, 235), edge=(150, 210, 215, 170)):
    """A floating info pill: [(text, px, colour)] stacked, left aligned."""
    x0, y0, x1, y1 = [v * s for v in box]
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((x0, y0 + 6 * s, x1, y1 + 6 * s), radius=18 * s, fill=(0, 0, 0, 110))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(8 * s)))
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).rounded_rectangle((x0, y0, x1, y1), radius=18 * s, fill=fill, outline=edge, width=max(1, s))
    img.alpha_composite(ov)
    d = ImageDraw.Draw(img)
    y = y0 + 14 * s
    for text, px, colour in lines:
        y += int(px * 1.05) * s
        d.text((x0 + 16 * s, y), text, font=_font(px * s), fill=colour + (255,), anchor="ls")
        y += 4 * s


def build_card_phone(s):
    """The original layout, narrowed, with one phone beside the card. Busiest of the set."""
    pal = dict(P_OCEAN)
    img = _bg(pal, s)
    _words(img, s, pal, COPY["kicker"], COPY["line1"], COPY["line2"], "Repayments, budget, what-ifs.", None, size=44)
    draw_card(img, s, (494, 52, 834, 448), compact=True)
    _device(img, s, _cap("phone", "06-whatif-answer"), PHONE_CFG, 178, 925, 96, tilt=0)
    return img


def build_phone_fan(s):
    pal = dict(P_OCEAN)
    img = _bg(pal, s)
    _words(img, s, pal, "NINE WHAT-IF SCENARIOS", "See how every choice", "changes your loan",
           "Rate, term, extra repayments and more.", "Your financial figures stay on your device", size=46)
    _device(img, s, _cap("phone", "01-loan"), PHONE_CFG, 150, 690, 128, tilt=7)
    _device(img, s, _cap("phone", "05-budget-summary"), PHONE_CFG, 150, 940, 128, tilt=-7)
    _device(img, s, _cap("phone", "06-whatif-answer"), PHONE_CFG, 176, 815, 74)
    return img


def build_phone_stats(s):
    pal = dict(P_MIDNIGHT)
    img = _bg(pal, s)
    _words(img, s, pal, "LOAN AFFORDABILITY CALCULATOR", "Understand your", "loan repayments",
           "Your repayment, your budget, one clear estimate.", None, size=48)
    _device(img, s, _cap("phone", "06-whatif-answer"), PHONE_CFG, 196, 880, 66)
    _chip(img, s, (548, 116, 776, 190), [("Monthly payment", 13, (190, 210, 225)), (CARD["payment"], 30, (255, 255, 255))])
    _chip(img, s, (528, 214, 776, 288), [("Est. monthly surplus", 13, (190, 210, 225)), (CARD["afford"][0][1], 30, MINT)])
    _chip(img, s, (548, 312, 776, 386), [("Of your income", 13, (190, 210, 225)), (CARD["afford"][1][1], 30, (255, 255, 255))])
    return img


def build_light_duo(s):
    pal = dict(P_PAPER)
    img = _bg(pal, s)
    _words(img, s, pal, "LOAN AFFORDABILITY CALCULATOR", "Your loan, your budget,", "one clear picture",
           "Repayments, schedule and projection.", "Your financial figures stay on your device", size=40)
    _device(img, s, _cap("phone", "02-schedule"), PHONE_CFG, 172, 710, 100, tilt=5, skin="silver")
    _device(img, s, _cap("phone", "01-loan"), PHONE_CFG, 172, 905, 70, tilt=-4, skin="silver")
    return img


def build_sunset_tablet(s):
    pal = dict(P_SUNSET)
    img = _bg(pal, s)
    _words(img, s, pal, "PHONE AND TABLET", "Every repayment,", "year by year",
           "See the whole schedule on any screen.", None, size=46)
    _device(img, s, _cap("tablet", "02-schedule"), TABLET_CFG, 300, 760, 56, tilt=-5)
    _device(img, s, _cap("phone", "06-whatif-answer"), PHONE_CFG, 130, 934, 214, tilt=4)
    return img


def build_card_thumbs(s):
    """The original card layout, plus a row of small phone screens peeking up from the bottom-left."""
    img = build_card(s)
    stems = ["01-loan", "05-budget-summary", "10-whatif-scenarios", "07-whatif-projection", "02-schedule"]
    for i, stem in enumerate(stems):
        _device(img, s, _cap("phone", stem), PHONE_CFG, 64, 80 + i * 84, 392)
    return img


P_OCEAN = dict(bg=[(7, 20, 38), (11, 52, 66), (16, 88, 94)], glow=b.GLOW, ink=(255, 255, 255), accent=MINT)
P_MIDNIGHT = dict(bg=[(6, 8, 14), (14, 22, 40), (22, 36, 66)], glow=(80, 140, 255), ink=(255, 255, 255), accent=MINT)
P_PAPER = dict(bg=[(250, 250, 252), (236, 241, 249), (214, 226, 244)], glow=(110, 150, 255), ink=(18, 24, 40), accent=(14, 120, 112))
P_SUNSET = dict(bg=[(40, 14, 62), (130, 36, 88), (226, 104, 78)], glow=(255, 170, 90), ink=(255, 255, 255), accent=(255, 214, 140))

VARIANTS = {
    "card":         ("Original: payment and surplus card, no phones",    build_card),
    "card-thumbs":  ("Original card, plus small phone thumbnails along the bottom", build_card_thumbs),
    "card-phone":   ("Card plus one phone beside it (busiest)",                build_card_phone),
    "phone-fan":    ("Three phones fanned, scenarios message",                 build_phone_fan),
    "phone-stats":  ("One phone with floating stat chips, midnight",           build_phone_stats),
    "light-duo":    ("Light, two silver phones, schedule and loan",            build_light_duo),
    "sunset-tablet": ("Sunset, tablet plus a phone, schedule message",         build_sunset_tablet),
}


FOOTNOTE = "Illustrative example only. Results are estimates and depend on the figures you enter."


def _footnote(im, right=False):
    """Mandatory small print: the figures shown are an example, not a result or a promise."""
    d = ImageDraw.Draw(im)
    f = _font(11)
    x = W - 20 if right else 48
    y = H - 12
    lum = sum(im.getpixel((min(max(x, 0), W - 1), y))) / 3
    ink = (40, 48, 64) if lum > 150 else (205, 220, 228)
    d.text((x, y), FOOTNOTE, font=f, fill=ink, anchor="rs" if right else "ls")


def main():
    ap = argparse.ArgumentParser(description="Build the 1024x500 Play feature graphic (several variants).")
    ap.add_argument("variants", nargs="*", help=f"{', '.join(VARIANTS)} or all (default: all)")
    ap.add_argument("--scale", type=int, default=3, help="supersampling factor (default 3)")
    ap.add_argument("-l", "--list", action="store_true")
    args = ap.parse_args()
    if args.list:
        for k, (desc, _) in VARIANTS.items():
            print(f"{k:<14} {desc}")
        return
    names = list(VARIANTS) if not args.variants or "all" in args.variants else args.variants
    bad = [n for n in names if n not in VARIANTS]
    if bad:
        raise SystemExit(f"Unknown variant {bad}. Choose from: {', '.join(VARIANTS)}")
    out_dir = os.path.join(b.HERE, "Store", "feature-graphic")
    os.makedirs(out_dir, exist_ok=True)
    for n in names:
        img = VARIANTS[n][1](args.scale)
        im = img.convert("RGB").resize((W, H), Image.LANCZOS) if args.scale != 1 else img.convert("RGB")
        _footnote(im, right=n in ("card-thumbs", "card-phone"))
        out = os.path.join(out_dir, "feature-graphic.png" if n == "card" else f"feature-graphic-{n}.png")
        im.save(out, optimize=True)
        print(f"{n:<14}-> {out}")


if __name__ == "__main__":
    main()
