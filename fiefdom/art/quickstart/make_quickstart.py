"""
Generates the six Fiefdom Quick Start visual guide cards (1920x1080 PNGs).
Reads raw screenshots and MeitouClient ui-tree JSON from ./raw/ so that
red highlight boxes automatically track real interface widget coordinates.
"""

import json
import math
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw")
OUT = HERE

FONT_BOLD = "C:/Windows/Fonts/segoeuib.ttf"
FONT_REG = "C:/Windows/Fonts/segoeui.ttf"

RED = (235, 38, 38, 255)
RED_BRIGHT = (255, 48, 48, 255)
RED_DARK = (140, 18, 18, 255)
GOLD = (228, 174, 68, 255)
CREAM = (240, 232, 212, 255)
WHITE = (255, 255, 255, 255)
BG_DARK = (18, 16, 14, 244)
CARD_BG = (16, 14, 12, 238)
SHADOW = (0, 0, 0, 195)


def font(size, bold=True):
    return ImageFont.truetype(FONT_BOLD if bold else FONT_REG, size)


def load_ui(json_name):
    with open(os.path.join(RAW, json_name), "r", encoding="utf-8") as f:
        nodes = json.load(f)
    by_id = {}
    for n in nodes:
        nid = n.get("id")
        r = n.get("rect")
        if nid and isinstance(r, list) and len(r) == 4:
            by_id[nid] = (r[0], r[1], r[0] + r[2], r[1] + r[3])
    return by_id, nodes


def union_rects(rects, pad=0):
    x0 = min(r[0] for r in rects) - pad
    y0 = min(r[1] for r in rects) - pad
    x1 = max(r[2] for r in rects) + pad
    y1 = max(r[3] for r in rects) + pad
    return (int(x0), int(y0), int(x1), int(y1))


def apply_spotlight(base_rgba, keep_rects, dim_alpha=78):
    """Dim the image gently except inside keep_rects so highlighted UI pops."""
    overlay = Image.new("RGBA", base_rgba.size, (0, 0, 0, dim_alpha))
    od = ImageDraw.Draw(overlay)
    for r in keep_rects:
        od.rectangle(r, fill=(0, 0, 0, 0))
    return Image.alpha_composite(base_rgba, overlay)


def draw_header(img, step_badge, title, subtitle):
    w, _ = img.size
    bar_h = 88
    dr = ImageDraw.Draw(img)
    dr.rectangle([0, 0, w, bar_h], fill=BG_DARK)
    dr.rectangle([0, bar_h - 4, w, bar_h], fill=GOLD)

    # Step pill
    f_pill = font(24, bold=True)
    pb = dr.textbbox((0, 0), step_badge, font=f_pill)
    pw = (pb[2] - pb[0]) + 32
    ph = 44
    px, py = 26, (bar_h - ph) // 2 - 1
    dr.rounded_rectangle([px, py, px + pw, py + ph], radius=8, fill=RED)
    dr.text((px + 16, py + 6), step_badge, font=f_pill, fill=WHITE)

    # Title
    f_title = font(34, bold=True)
    tx = px + pw + 22
    dr.text((tx, 18), title, font=f_title, fill=WHITE)

    # Right-aligned short subtitle
    f_sub = font(23, bold=False)
    sb = dr.textbbox((0, 0), subtitle, font=f_sub)
    sw = sb[2] - sb[0]
    dr.text((w - sw - 28, 28), subtitle, font=f_sub, fill=CREAM)


def draw_red_box(img, rect, width=5, badge_num=None, badge_corner="tl"):
    dr = ImageDraw.Draw(img)
    x0, y0, x1, y1 = rect
    # Subtle dark outer halo so red pops against bright sand or dark UI
    dr.rounded_rectangle([x0 - 2, y0 - 2, x1 + 2, y1 + 2], radius=6, outline=SHADOW, width=width + 4)
    dr.rounded_rectangle([x0, y0, x1, y1], radius=5, outline=RED_BRIGHT, width=width)

    if badge_num is not None:
        r = 22
        if badge_corner == "tl":
            cx, cy = x0 - 4, y0 - 4
        elif badge_corner == "tr":
            cx, cy = x1 + 4, y0 - 4
        elif badge_corner == "bl":
            cx, cy = x0 - 4, y1 + 4
        else:
            cx, cy = x1 + 4, y1 + 4
        draw_badge(img, cx, cy, badge_num, radius=r)


def draw_badge(img, cx, cy, num, radius=22):
    dr = ImageDraw.Draw(img)
    dr.ellipse([cx - radius - 2, cy - radius - 2, cx + radius + 2, cy + radius + 2], fill=SHADOW)
    dr.ellipse([cx - radius, cy - radius, cx + radius, cy + radius], fill=RED, outline=WHITE, width=3)
    f = font(int(radius * 1.15), bold=True)
    s = str(num)
    bb = dr.textbbox((0, 0), s, font=f)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    dr.text((cx - tw / 2 - bb[0], cy - th / 2 - bb[1] - 1), s, font=f, fill=WHITE)


def draw_arrow(img, start, end, width=6, head_len=20, head_w=13):
    dr = ImageDraw.Draw(img)
    x0, y0 = start
    x1, y1 = end
    dx, dy = x1 - x0, y1 - y0
    dist = math.hypot(dx, dy)
    if dist < 1:
        return
    ux, uy = dx / dist, dy / dist
    px, py = -uy, ux

    # Shorten line so shaft meets base of arrowhead cleanly
    lx1 = x1 - ux * (head_len - 3)
    ly1 = y1 - uy * (head_len - 3)

    # Shadow
    dr.line([(x0, y0), (lx1, ly1)], fill=SHADOW, width=width + 4)
    # Shaft
    dr.line([(x0, y0), (lx1, ly1)], fill=RED_BRIGHT, width=width)

    # Arrowhead
    tip = (x1, y1)
    b1 = (x1 - ux * head_len + px * head_w, y1 - uy * head_len + py * head_w)
    b2 = (x1 - ux * head_len - px * head_w, y1 - uy * head_len - py * head_w)
    dr.polygon([tip, b1, b2], fill=RED_BRIGHT, outline=SHADOW)


def wrap_lines(dr, text, f, max_w):
    words = text.split()
    lines, cur = [], ""
    for w in words:
        test = f"{cur} {w}".strip()
        bb = dr.textbbox((0, 0), test, font=f)
        if bb[2] - bb[0] <= max_w or not cur:
            cur = test
        else:
            lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines


def draw_callout(img, x, y, max_w, text, num=None, font_size=26, border_color=RED_BRIGHT, subtext=None):
    dr = ImageDraw.Draw(img)
    f_main = font(font_size, bold=True)
    f_sub = font(max(18, font_size - 6), bold=False)

    pad_x = 20
    pad_y = 14
    left_extra = 48 if num is not None else 0
    inner_w = max_w - pad_x * 2 - left_extra

    lines = wrap_lines(dr, text, f_main, inner_w)
    sub_lines = wrap_lines(dr, subtext, f_sub, inner_w) if subtext else []

    line_h = int(font_size * 1.28)
    sub_h = int(max(18, font_size - 6) * 1.28)

    text_w = 0
    for ln in lines:
        bb = dr.textbbox((0, 0), ln, font=f_main)
        text_w = max(text_w, bb[2] - bb[0])
    for ln in sub_lines:
        bb = dr.textbbox((0, 0), ln, font=f_sub)
        text_w = max(text_w, bb[2] - bb[0])

    box_w = min(max_w, int(text_w + pad_x * 2 + left_extra + 4))
    box_h = pad_y * 2 + len(lines) * line_h + (8 + len(sub_lines) * sub_h if sub_lines else 0)
    if num is not None:
        box_h = max(box_h, 64)

    rect = (int(x), int(y), int(x + box_w), int(y + box_h))
    # Drop shadow
    dr.rounded_rectangle([rect[0] + 4, rect[1] + 5, rect[2] + 4, rect[3] + 5], radius=12, fill=SHADOW)
    dr.rounded_rectangle(rect, radius=12, fill=CARD_BG, outline=border_color, width=4)

    if num is not None:
        draw_badge(img, rect[0] + 32, rect[1] + box_h // 2, num, radius=20)

    ty = rect[1] + pad_y - 2
    tx = rect[0] + pad_x + left_extra
    for ln in lines:
        dr.text((tx, ty), ln, font=f_main, fill=WHITE)
        ty += line_h
    if sub_lines:
        ty += 6
        for ln in sub_lines:
            dr.text((tx, ty), ln, font=f_sub, fill=CREAM)
            ty += sub_h
    return rect


def draw_bottom_tip(img, text, y=None):
    w, h = img.size
    dr = ImageDraw.Draw(img)
    f = font(24, bold=True)
    bb = dr.textbbox((0, 0), text, font=f)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    pad_x, pad_y = 28, 12
    bw = tw + pad_x * 2
    bh = th + pad_y * 2 + 4
    bx = (w - bw) // 2
    by = (h - bh - 18) if y is None else y
    dr.rounded_rectangle([bx + 3, by + 4, bx + bw + 3, by + bh + 4], radius=10, fill=SHADOW)
    dr.rounded_rectangle([bx, by, bx + bw, by + bh], radius=10, fill=BG_DARK, outline=GOLD, width=3)
    dr.text((bx + pad_x, by + pad_y - 2), text, font=f, fill=CREAM)


# ==============================================================================
# PICTURE 1: MAKE A TOWN
# ==============================================================================
def build_01():
    base = Image.open(os.path.join(RAW, "01_alt_house_raw.png")).convert("RGBA")
    outpost_panel = (1604, 548, 1906, 776)
    make_btn = (1618, 728, 1892, 760)

    # Gentle uniform dim across the world while keeping the Your Outpost panel at 100% brightness (no seams on ground)
    img = apply_spotlight(base, [outpost_panel], dim_alpha=46)
    draw_header(
        img,
        "STEP 1 OF 6",
        "MAKE YOUR OUTPOST A TOWN",
        "Outpost job and town management, with less micromanagement.",
    )

    # Red box around the Make a town button
    draw_red_box(img, make_btn, width=5)

    # Big clear intro card on upper-left open area
    draw_callout(
        img,
        44,
        122,
        630,
        "Settlers move in and run your outpost.",
        font_size=29,
        border_color=GOLD,
        subtext="You set homes, shared storage, and jobs. Everything you built stays yours.",
    )

    # Callout 1 pointing straight to Make a town (clear of bottom HUD bar)
    c1 = draw_callout(
        img,
        960,
        476,
        575,
        'Click "Make a town" on your outpost panel.',
        num=1,
        font_size=27,
    )
    draw_arrow(img, (c1[2] + 2, (c1[1] + c1[3]) // 2 + 18), (make_btn[0] - 8, (make_btn[1] + make_btn[3]) // 2))

    # Callout 2 right below Callout 1 with generous clearance above bottom HUD bar
    draw_callout(
        img,
        960,
        588,
        575,
        'It turns into "Town window". Click anytime.',
        num=2,
        font_size=26,
        subtext="Every Fiefdom tab and setting lives inside Town window.",
    )

    out_path = os.path.join(OUT, "step_1.jpg")
    img.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


# ==============================================================================
# PICTURE 2: MARK HOUSES AND STORAGE (SIDE-BY-SIDE SPLIT WITH ZOOMED PANELS)
# ==============================================================================
def build_02():
    w, h = 1920, 1080
    bar_h = 88
    canvas = Image.new("RGBA", (w, h), (22, 20, 18, 255))

    house_raw = Image.open(os.path.join(RAW, "02a_house_raw.png")).convert("RGBA")
    stor_raw = Image.open(os.path.join(RAW, "02b_storage_raw.png")).convert("RGBA")

    half_w = 956
    top_h = 468
    bot_y = bar_h + top_h

    # --- LEFT TOP: Storm House cutaway showing beds inside ---
    h_scene = house_raw.crop((280, 96, 1520, 720))
    h_scene = h_scene.resize((half_w, top_h), Image.Resampling.LANCZOS)
    canvas.paste(h_scene, (0, bar_h))

    # --- RIGHT TOP: Food Store barrel cleanly framed ---
    s_scene = stor_raw.crop((340, 120, 1560, 730))
    s_scene = s_scene.resize((half_w, top_h), Image.Resampling.LANCZOS)
    canvas.paste(s_scene, (half_w + 8, bar_h))

    # Clean dark band at bottom half for crisp zoomed building panels + zero-overlap horizontal callouts
    dr = ImageDraw.Draw(canvas)
    dr.rectangle([0, bot_y, w, h], fill=(24, 22, 20, 255))
    dr.rectangle([0, bot_y - 4, w, bot_y], fill=GOLD)
    # Center vertical divider
    dr.rectangle([half_w, bar_h, half_w + 8, h], fill=(12, 10, 9, 255))

    # Sub-header pills on top of each half
    for sx, label in [(24, "A. MARK A HOUSE WITH BEDS"), (half_w + 32, "B. MARK STORAGE BOXES")]:
        f_sh = font(25, bold=True)
        bb = dr.textbbox((0, 0), label, font=f_sh)
        pw = (bb[2] - bb[0]) + 32
        dr.rounded_rectangle([sx, bar_h + 18, sx + pw, bar_h + 62], radius=8, fill=BG_DARK, outline=GOLD, width=3)
        dr.text((sx + 16, bar_h + 24), label, font=f_sh, fill=WHITE)

    # Crop just the crisp left-plus-header panel (14..498, 780..1064) zoomed 1.38x so buttons are huge!
    # Left half of panel (buttons) ends at x=224 -> 210*1.38 = 290px wide, leaving x=360..936 completely open!
    scale = 1.36
    h_panel_crop = house_raw.crop((14, 780, 498, 1064))
    hp_w, hp_h = int(h_panel_crop.width * scale), int(h_panel_crop.height * scale)
    h_panel = h_panel_crop.resize((hp_w, hp_h), Image.Resampling.LANCZOS)
    hp_x, hp_y = 24, bot_y + 44
    canvas.paste(h_panel, (hp_x, hp_y))

    def map_rect(orig, px, py, sc):
        return (
            int(px + (orig[0] - 14) * sc),
            int(py + (orig[1] - 780) * sc),
            int(px + (orig[2] - 14) * sc),
            int(py + (orig[3] - 780) * sc),
        )

    lives_rect = map_rect((28, 974, 220, 1003), hp_x, hp_y, scale)
    boxes_rect = map_rect((28, 1005, 220, 1034), hp_x, hp_y, scale)
    draw_red_box(canvas, lives_rect, width=5)
    draw_red_box(canvas, boxes_rect, width=4)

    # Left callouts placed cleanly over the empty lower-right void of the panel -> ZERO crossed text, arrows anchored to each card!
    c1 = draw_callout(
        canvas,
        366,
        bot_y + 244,
        566,
        'Click a house -> "Lives here: Residents".',
        num=1,
        font_size=25,
        subtext="One organic resident per bed. Robots need no beds.",
    )
    draw_arrow(canvas, (c1[0] - 2, (c1[1] + c1[3]) // 2 + 12), (lives_rect[2] + 8, (lives_rect[1] + lives_rect[3]) // 2))

    c2 = draw_callout(
        canvas,
        366,
        bot_y + 378,
        566,
        'Optional: share all boxes inside.',
        num=2,
        font_size=24,
        subtext='Sets every container inside to Town stock.',
    )
    draw_arrow(canvas, (c2[0] - 2, (c2[1] + c2[3]) // 2 - 14), (boxes_rect[2] + 8, (boxes_rect[1] + boxes_rect[3]) // 2))

    # --- RIGHT BOTTOM: Zoomed Food Store panel ---
    s_panel_crop = stor_raw.crop((14, 780, 498, 1064))
    s_panel = s_panel_crop.resize((hp_w, hp_h), Image.Resampling.LANCZOS)
    sp_x, sp_y = half_w + 32, bot_y + 44
    canvas.paste(s_panel, (sp_x, sp_y))

    stock_rect = map_rect((28, 994, 220, 1024), sp_x, sp_y, scale)
    draw_red_box(canvas, stock_rect, width=5)

    c3 = draw_callout(
        canvas,
        half_w + 374,
        bot_y + 258,
        558,
        'Click a box -> "Storage: Town stock".',
        num=3,
        font_size=25,
        subtext="Workers eat and craft from Town stock.",
    )
    draw_arrow(canvas, (c3[0] - 2, (c3[1] + c3[3]) // 2 + 16), (stock_rect[2] + 8, (stock_rect[1] + stock_rect[3]) // 2))

    draw_callout(
        canvas,
        half_w + 374,
        bot_y + 392,
        558,
        'Private boxes stay untouched.',
        font_size=24,
        border_color=GOLD,
        subtext='"Keep for me" boxes are strictly for your squad.',
    )

    draw_header(
        canvas,
        "STEP 2 OF 6",
        "MARK HOUSES AND STORAGE",
        "Tell residents where to live and which boxes are shared.",
    )

    out_path = os.path.join(OUT, "step_2.jpg")
    canvas.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


# ==============================================================================
# PICTURE 3: GET SETTLERS (DRIVEN BY ui-tree JSON)
# ==============================================================================
def build_03():
    base = Image.open(os.path.join(RAW, "03_settlers_raw.png")).convert("RGBA")
    by_id, _ = load_ui("03_settlers_ui.json")

    win_hdr = by_id["hud/fiefdom:win-header"]
    win_rect = (win_hdr[0] - 8, win_hdr[1] - 8, win_hdr[2] + 8, 902)

    sett_tab = by_id["hud/fiefdom:tab-3"]
    # Tight pill strictly around "Beds 2 free" (clear of "Idle 0")
    beds_pill = (1094, win_hdr[1] + 3, 1184, win_hdr[3] - 3)
    open_and_cap = union_rects([
        (win_hdr[0] + 8, by_id["hud/fiefdom:set-open"][1] - 6, by_id["hud/fiefdom:set-open"][2] + 6, by_id["hud/fiefdom:set-cap-up"][3] + 6),
    ])
    steward_box = (
        win_hdr[0] + 8,
        by_id["hud/fiefdom:set-steward-pick"][1] - 6,
        by_id["hud/fiefdom:set-steward-pick"][2] + 6,
        by_id["hud/fiefdom:set-steward-pick"][3] + 34,
    )
    races_box = union_rects([
        by_id["hud/fiefdom:race-filter-dd"],
        by_id["hud/fiefdom:race-search"],
        by_id["hud/fiefdom:race-22"],
    ], pad=6)
    races_box = (races_box[0], races_box[1] - 32, races_box[2] + 8, min(888, races_box[3]))

    # Stronger dim outside the Fiefdom window so background tutorial pills fade away cleanly
    img = apply_spotlight(base, [win_rect], dim_alpha=155)
    draw_header(
        img,
        "STEP 3 OF 6",
        "GET SETTLERS",
        "Open your town, add beds, and settlers walk in.",
    )

    dr = ImageDraw.Draw(img)
    dr.rounded_rectangle(sett_tab, radius=4, outline=GOLD, width=3)

    draw_red_box(img, beds_pill, width=5)
    draw_red_box(img, open_and_cap, width=5)
    draw_red_box(img, steward_box, width=5)
    draw_red_box(img, races_box, width=5)

    # Callout 1: Above window, pointing cleanly down to Beds 2 free
    c1 = draw_callout(
        img,
        660,
        102,
        860,
        "Free beds attract organic settlers. Robots need no beds.",
        num=1,
        font_size=24,
    )
    draw_arrow(img, ((beds_pill[0] + beds_pill[2]) // 2, c1[3] + 2), ((beds_pill[0] + beds_pill[2]) // 2, beds_pill[1] - 6))

    # Callout 2: Left margin pointing right to Settlers Open & Cap
    c2 = draw_callout(
        img,
        20,
        278,
        356,
        "Keep Settlers Open and set your cap.",
        num=2,
        font_size=25,
    )
    draw_arrow(img, (c2[2] + 2, (c2[1] + c2[3]) // 2), (open_and_cap[0] - 8, (open_and_cap[1] + open_and_cap[3]) // 2))

    # Callout 3: Left margin pointing right to Steward
    c3 = draw_callout(
        img,
        20,
        524,
        356,
        "Optional: pick a Steward to accept groups for you.",
        num=3,
        font_size=24,
    )
    draw_arrow(img, (c3[2] + 2, (c3[1] + c3[3]) // 2), (steward_box[0] - 8, (steward_box[1] + steward_box[3]) // 2))

    # Callout 4: Right margin pointing left to Allowed Races
    c4 = draw_callout(
        img,
        1546,
        360,
        352,
        "Choose which races are welcome (optional).",
        num=4,
        font_size=25,
    )
    draw_arrow(img, (c4[0] - 2, (c4[1] + c4[3]) // 2), (races_box[2] + 8, (c4[1] + c4[3]) // 2))

    draw_bottom_tip(img, "Groups walk in every few days. Click Accept when asked.", y=962)

    out_path = os.path.join(OUT, "step_3.jpg")
    img.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


# ==============================================================================
# PICTURE 4: ASSIGN JOBS (DRIVEN BY ui-tree JSON)
# ==============================================================================
def build_04():
    base = Image.open(os.path.join(RAW, "04_work_raw.png")).convert("RGBA")
    by_id, _ = load_ui("04_work_ui.json")

    win_hdr = by_id["hud/fiefdom:win-header"]
    win_rect = (win_hdr[0] - 8, win_hdr[1] - 8, win_hdr[2] + 8, 902)
    work_tab = by_id["hud/fiefdom:tab-1"]

    people_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:work-people-")]
    staff_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:work-plus-") or k.startswith("hud/fiefdom:work-minus-")]
    inspector_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:people-")]

    # Tight right edge on jobs_list_box so "SHIFT" column is never clipped
    j_raw = union_rects(people_rects, pad=0)
    jobs_list_box = (j_raw[0] - 6, j_raw[1] - 48, j_raw[2] - 2, j_raw[3] + 10)

    s_raw = union_rects(staff_rects, pad=6)
    staff_col_box = (s_raw[0] - 2, jobs_list_box[1], s_raw[2] + 4, jobs_list_box[3])

    i_raw = union_rects(inspector_rects, pad=8)
    inspector_box = (i_raw[0] - 4, jobs_list_box[1], win_hdr[2] - 4, i_raw[3] + 8)

    img = apply_spotlight(base, [win_rect], dim_alpha=155)
    draw_header(
        img,
        "STEP 4 OF 6",
        "ASSIGN JOBS",
        "Residents run your machines, farms, shops, and patrols.",
    )

    dr = ImageDraw.Draw(img)
    dr.rounded_rectangle(work_tab, radius=4, outline=GOLD, width=3)

    draw_red_box(img, jobs_list_box, width=5)
    draw_red_box(img, staff_col_box, width=5)
    draw_red_box(img, inspector_box, width=4)

    # Top tip bar cleanly above the window (zero arrows crossing tabs!)
    draw_bottom_tip(img, "Tip: Assign a Porter to haul food, tidy up, and run automatic machines.", y=108)

    # Callout 1: Left margin pointing right to the job list
    c1 = draw_callout(
        img,
        20,
        400,
        356,
        "Every machine, shop, and guard post appears here.",
        num=1,
        font_size=25,
    )
    draw_arrow(img, (c1[2] + 2, (c1[1] + c1[3]) // 2), (jobs_list_box[0] - 8, (c1[1] + c1[3]) // 2))

    # Callout 2: Below the window pointing cleanly UP into the STAFF (+ / -) column (zero crossed tabs or text!)
    c2 = draw_callout(
        img,
        660,
        938,
        620,
        "Click + to assign a worker (or - to remove).",
        num=2,
        font_size=25,
    )
    sx = (staff_col_box[0] + staff_col_box[2]) // 2
    draw_arrow(img, (sx, c2[1] - 2), (sx, staff_col_box[3] + 8))

    # Callout 3: Right margin pointing left to the right-hand inspector
    c3 = draw_callout(
        img,
        1546,
        400,
        352,
        "Optional tweaks (shifts, uniforms, titles). Ignore at first.",
        num=3,
        font_size=24,
    )
    draw_arrow(img, (c3[0] - 2, (c3[1] + c3[3]) // 2), (inspector_box[2] + 8, (c3[1] + c3[3]) // 2))

    out_path = os.path.join(OUT, "step_4.jpg")
    img.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


# ==============================================================================
# PICTURE 5: RESIDENTS TAB (DRIVEN BY ui-tree JSON)
# ==============================================================================
def build_05():
    base = Image.open(os.path.join(RAW, "05_residents_raw.png")).convert("RGBA")
    by_id, _ = load_ui("05_residents_ui.json")

    win_hdr = by_id["hud/fiefdom:win-header"]
    win_rect = (win_hdr[0] - 8, win_hdr[1] - 8, win_hdr[2] + 8, 902)
    res_tab = by_id["hud/fiefdom:tab-2"]

    sub_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:res-sub-")]
    sub_box = union_rects(sub_rects, pad=4)

    filt_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:res-f-") or k == "hud/fiefdom:res-search"]
    filt_box = union_rects(filt_rects, pad=4)
    filt_box = (filt_box[0] - 72, filt_box[1], filt_box[2], filt_box[3])

    stats_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:res-stats-")]
    stats_box = union_rects(stats_rects, pad=5)
    stats_box = (stats_box[0] - 14, stats_box[1] - 26, stats_box[2] + 4, stats_box[3] + 4)

    rows_box = (win_hdr[0] + 2, stats_box[1], stats_box[0] - 10, stats_box[3])

    img = apply_spotlight(base, [win_rect], dim_alpha=155)
    draw_header(
        img,
        "STEP 5 OF 6",
        "MANAGE RESIDENTS",
        "See everyone in town, their job, cash, and live activity.",
    )

    dr = ImageDraw.Draw(img)
    dr.rounded_rectangle(res_tab, radius=4, outline=GOLD, width=3)

    draw_red_box(img, sub_box, width=5)
    draw_red_box(img, filt_box, width=5)
    draw_red_box(img, rows_box, width=5)
    draw_red_box(img, stats_box, width=5)

    # Callout 1: Left margin pointing right to sub-tabs (People / Homes / Animals)
    c1 = draw_callout(
        img,
        20,
        214,
        356,
        "Switch between People, Homes, Animals, Prisoners, and Slaves.",
        num=1,
        font_size=23,
    )
    draw_arrow(img, (c1[2] + 2, (sub_box[1] + sub_box[3]) // 2), (sub_box[0] - 8, (sub_box[1] + sub_box[3]) // 2))

    # Callout 2: Right margin pointing left to Search & Filter pills
    c2 = draw_callout(
        img,
        1546,
        214,
        352,
        "Filter to find idle, missing, or stuck residents.",
        num=2,
        font_size=24,
    )
    draw_arrow(img, (c2[0] - 2, (filt_box[1] + filt_box[3]) // 2), (filt_box[2] + 8, (filt_box[1] + filt_box[3]) // 2))

    # Callout 3: Left margin pointing right to the resident list rows
    c3 = draw_callout(
        img,
        20,
        358,
        356,
        "Check each resident's job, cash, and live activity.",
        num=3,
        font_size=24,
    )
    draw_arrow(img, (c3[2] + 2, (rows_box[1] + rows_box[3]) // 2), (rows_box[0] - 8, (rows_box[1] + rows_box[3]) // 2))

    # Callout 4: Right margin pointing left to the Stats column
    c4 = draw_callout(
        img,
        1546,
        358,
        352,
        "Open full stats sheet (or relocate and unassign).",
        num=4,
        font_size=24,
    )
    draw_arrow(img, (c4[0] - 2, (stats_box[1] + stats_box[3]) // 2), (stats_box[2] + 8, (stats_box[1] + stats_box[3]) // 2))

    draw_bottom_tip(img, "Right-click any resident in town to hire, manage gear, or evict.", y=956)

    out_path = os.path.join(OUT, "step_5.jpg")
    img.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


# ==============================================================================
# PICTURE 6: LAW & DEFENSE / POLICIES TAB (DRIVEN BY ui-tree JSON)
# ==============================================================================
def build_06():
    base = Image.open(os.path.join(RAW, "06_policies_raw.png")).convert("RGBA")
    by_id, _ = load_ui("06_policies_ui.json")

    win_hdr = by_id["hud/fiefdom:win-header"]
    win_rect = (win_hdr[0] - 8, win_hdr[1] - 8, win_hdr[2] + 8, 902)
    law_tab = by_id["hud/fiefdom:tab-4"]

    cap_box = (
        win_hdr[0] + 6,
        by_id["hud/fiefdom:pol-cap-pick"][1] - 8,
        by_id["hud/fiefdom:pol-cap-clear"][2] + 6,
        by_id["hud/fiefdom:pol-cap-pick"][3] + 38,
    )
    rules_box = (
        win_hdr[0] + 6,
        by_id["hud/fiefdom:policy-auto-cage"][1] - 6,
        by_id["hud/fiefdom:policy-auto-cage"][2] + 6,
        by_id["hud/fiefdom:policy-recruit"][3] + 60,
    )
    kind_box = (
        by_id["hud/fiefdom:policy-kind-0"][0] - 6,
        by_id["hud/fiefdom:policy-kind-0"][1] - 4,
        win_hdr[2] - 4,
        by_id["hud/fiefdom:policy-kind-0"][3] + 4,
    )
    atk_rects = [by_id[k] for k in by_id if k.startswith("hud/fiefdom:policy-attack-")]
    resp_box = (
        by_id["hud/fiefdom:policy-kind-0"][0] - 6,
        min(r[1] for r in atk_rects) - 28,
        win_hdr[2] - 4,
        max(r[3] for r in atk_rects) + 8,
    )

    img = apply_spotlight(base, [win_rect], dim_alpha=155)
    draw_header(
        img,
        "STEP 6 OF 6",
        "LAW AND DEFENSE",
        "Set your guard captain, town rules, and attack-on-sight policies.",
    )

    dr = ImageDraw.Draw(img)
    dr.rounded_rectangle(law_tab, radius=4, outline=GOLD, width=3)

    draw_red_box(img, cap_box, width=5)
    draw_red_box(img, rules_box, width=5)
    draw_red_box(img, kind_box, width=5)
    draw_red_box(img, resp_box, width=5)

    # Callout 1: Left margin pointing right to Guard captain
    c1 = draw_callout(
        img,
        20,
        270,
        356,
        "Pick a Guard captain to muster guards during raids.",
        num=1,
        font_size=24,
    )
    draw_arrow(img, (c1[2] + 2, (cap_box[1] + cap_box[3]) // 2), (cap_box[0] - 8, (cap_box[1] + cap_box[3]) // 2))

    # Callout 2: Left margin pointing right to town rule toggles
    c2 = draw_callout(
        img,
        20,
        452,
        356,
        "Toggle caging, civilian fighting, slavery, and recruiting.",
        num=2,
        font_size=24,
    )
    draw_arrow(img, (c2[2] + 2, (rules_box[1] + rules_box[3]) // 2), (rules_box[0] - 8, (rules_box[1] + rules_box[3]) // 2))

    # Callout 3: Right margin pointing left to Races / Factions switcher
    c3 = draw_callout(
        img,
        1546,
        244,
        352,
        "Switch between Races and Factions to set guard rules.",
        num=3,
        font_size=24,
    )
    draw_arrow(img, (c3[0] - 2, (kind_box[1] + kind_box[3]) // 2), (kind_box[2] + 8, (kind_box[1] + kind_box[3]) // 2))

    # Callout 4: Right margin pointing left to Guard response list (now showing an active Attack on sight + Once down example)
    c4 = draw_callout(
        img,
        1546,
        420,
        352,
        'Switch a row to "Attack on sight".',
        num=4,
        font_size=24,
        subtext="Then pick what happens once they are down.",
    )
    draw_arrow(img, (c4[0] - 2, (resp_box[1] + resp_box[3]) // 2), (resp_box[2] + 8, (resp_box[1] + resp_box[3]) // 2))

    draw_bottom_tip(img, "Defaults keep town peaceful. Adjust policies whenever you want.", y=956)

    out_path = os.path.join(OUT, "step_6.jpg")
    img.convert("RGB").save(out_path, "JPEG", quality=90, subsampling=0, optimize=True)
    print("Wrote", out_path)


if __name__ == "__main__":
    build_01()
    build_02()
    build_03()
    build_04()
    build_05()
    build_06()
    print("Done.")
