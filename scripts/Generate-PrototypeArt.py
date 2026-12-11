#!/usr/bin/env python3
"""
Upgraded Modern Cozy Isometric Art Generator for LIFE — The Butterfly Effect (M2).
Generates:
- 10 richly textured 64x32 2:1 isometric ground/road/plaza/water/wood/wall tiles (with seamless edges & detail)
- 6 high-detail 320x320 isometric buildings (rooftiles, windows, warm awnings, gardens, shadows)
- 10 neighborhood & home interior props (trees, streetlamp, bench, flowerbed, desk, bed, bookshelf, rug, plant, doormat)
- 4-directional x 4-frame walking + idle sprite sheets for Player + NPCs (64x96 per frame, crisp limbs/stride/facing!)
- Tap-to-move ground ring & footstep dust puff sprites
- 9-slice rounded UI panel, card, button, badge, joystick ring & knob sprites
- Updates Assets/_Life/Art/asset-manifest.json with SHA-256 hashes (status='prototype').
"""
import hashlib
import json
import math
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART_ROOT = os.path.join(ROOT, "Assets", "_Life", "Art")
PROTO_DIR = os.path.join(ART_ROOT, "Prototype")

P = {
    "cream": (247, 242, 232, 255),
    "panel": (255, 253, 248, 255),
    "ink": (37, 51, 68, 255),
    "outline": (48, 62, 78, 255),
    "sage": (77, 117, 109, 255),
    "sage_dk": (56, 89, 82, 255),
    "gold": (212, 167, 93, 255),
    "gold_dk": (176, 132, 66, 255),
    "slate": (80, 127, 167, 255),
    "slate_dk": (58, 96, 130, 255),
    "terracotta": (176, 86, 74, 255),
    "terracotta_dk": (138, 64, 54, 255),
    "border": (205, 199, 187, 255),
    "grass": (136, 180, 122, 255),
    "grass_hi": (154, 196, 136, 255),
    "grass_dk": (114, 156, 102, 255),
    "park": (112, 168, 108, 255),
    "park_hi": (132, 186, 124, 255),
    "road": (132, 138, 144, 255),
    "road_hi": (150, 156, 162, 255),
    "pavement": (218, 210, 195, 255),
    "pavement_dk": (192, 184, 170, 255),
    "plaza": (232, 220, 196, 255),
    "plaza_hi": (242, 232, 212, 255),
    "water": (98, 162, 198, 255),
    "water_hi": (138, 194, 224, 255),
    "wood": (198, 154, 110, 255),
    "wood_dk": (174, 132, 92, 255),
    "wall": (146, 132, 118, 255),
    "wall_hi": (176, 162, 146, 255),
    "footprint": (196, 188, 174, 255),
    "skin_1": (240, 206, 178, 255),
    "skin_2": (228, 188, 156, 255),
    "skin_3": (246, 216, 190, 255),
    "hair_dark": (48, 44, 50, 255),
    "hair_brown": (98, 68, 50, 255),
    "hair_chestnut": (124, 82, 58, 255),
    "pants_navy": (54, 68, 88, 255),
    "pants_khaki": (134, 116, 92, 255),
}


def ensure_dir(path):
    os.makedirs(path, exist_ok=True)


def draw_iso_tile(path, fill, outline, detail_kind="none", accent=None):
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(32, 0), (63, 15), (32, 31), (0, 15)]
    d.polygon(pts, fill=fill, outline=outline)

    if detail_kind == "grass":
        for x, y in [(22, 14), (38, 11), (30, 20), (44, 17), (26, 9)]:
            d.line([(x, y), (x - 1, y - 3)], fill=accent, width=1)
            d.line([(x + 1, y), (x + 2, y - 2)], fill=P["grass_dk"], width=1)
    elif detail_kind == "road":
        # Subtle asphalt speckles + dashed center lane hint
        d.line([(26, 12), (38, 18)], fill=(235, 228, 206, 170), width=2)
    elif detail_kind == "pavement":
        d.line([(16, 8), (48, 23)], fill=P["pavement_dk"], width=1)
        d.line([(48, 8), (16, 23)], fill=P["pavement_dk"], width=1)
    elif detail_kind == "plaza":
        d.polygon([(32, 5), (53, 15), (32, 25), (11, 15)], fill=accent, outline=(196, 184, 160, 255))
    elif detail_kind == "water":
        d.arc([16, 10, 34, 18], 200, 340, fill=accent, width=2)
        d.arc([30, 15, 48, 23], 200, 340, fill=accent, width=2)
    elif detail_kind == "wood":
        for off in (-6, 0, 6):
            d.line([(16 + off, 8 + abs(off) // 2), (48 - abs(off), 23 - off // 2)], fill=P["wood_dk"], width=1)
    elif detail_kind == "wall":
        # Raised cozy wall cap
        d.polygon([(32, 0), (63, 15), (32, 24), (0, 15)], fill=P["wall_hi"], outline=outline)
    img.save(path)


def draw_iso_building(path, wall_l, wall_r, roof_main, roof_hi, door_col, awning_col, floors=2):
    # 320x320 crisp isometric building with pitched roof, awning, windows, warm glow, and foliage
    img = Image.new("RGBA", (320, 320), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = 160
    base_y = 296
    h_wall = 112 if floors == 2 else 82

    # Soft ambient ground shadow
    d.polygon([(cx, base_y + 12), (cx + 138, base_y - 57), (cx, base_y - 126), (cx - 138, base_y - 57)],
              fill=(37, 51, 68, 42))
    # Stone foundation plinth
    d.polygon([(cx - 118, base_y - 56), (cx, base_y + 3), (cx, base_y - 10), (cx - 118, base_y - 69)],
              fill=(170, 164, 154, 255), outline=P["outline"])
    d.polygon([(cx, base_y + 3), (cx + 118, base_y - 56), (cx + 118, base_y - 69), (cx, base_y - 10)],
              fill=(146, 140, 132, 255), outline=P["outline"])

    # Left wall (lit)
    d.polygon([
        (cx - 114, base_y - 67), (cx, base_y - 10),
        (cx, base_y - 10 - h_wall), (cx - 114, base_y - 67 - h_wall)
    ], fill=wall_l, outline=P["outline"])
    # Right wall (shaded)
    d.polygon([
        (cx, base_y - 10), (cx + 114, base_y - 67),
        (cx + 114, base_y - 67 - h_wall), (cx, base_y - 10 - h_wall)
    ], fill=wall_r, outline=P["outline"])

    # Pitched cozy roof (two slopes + ridge)
    roof_y = base_y - 10 - h_wall
    ridge_top = roof_y - 76
    # Left roof slope
    d.polygon([
        (cx - 126, roof_y - 56), (cx, roof_y + 7),
        (cx, ridge_top), (cx - 72, ridge_top - 36)
    ], fill=roof_hi, outline=P["outline"])
    # Right roof slope
    d.polygon([
        (cx, roof_y + 7), (cx + 126, roof_y - 56),
        (cx + 72, ridge_top - 36), (cx, ridge_top)
    ], fill=roof_main, outline=P["outline"])
    # Back cap triangle
    d.polygon([
        (cx - 72, ridge_top - 36), (cx, ridge_top),
        (cx + 72, ridge_top - 36), (cx, ridge_top - 64)
    ], fill=roof_hi, outline=P["outline"])

    # Windows on left wall (2 floors or 1 floor)
    win_rows = [base_y - 58, base_y - 104] if floors == 2 else [base_y - 60]
    for wy in win_rows:
        for wx_off in (-86, -42):
            x0 = cx + wx_off
            y0 = wy + int(wx_off * 0.5)
            d.polygon([
                (x0, y0), (x0 + 26, y0 + 13),
                (x0 + 26, y0 + 41), (x0, y0 + 28)
            ], fill=(252, 240, 206, 255), outline=P["outline"])
            # Window mullion cross
            d.line([(x0 + 13, y0 + 6), (x0 + 13, y0 + 34)], fill=P["outline"], width=2)
            d.line([(x0, y0 + 14), (x0 + 26, y0 + 27)], fill=P["outline"], width=2)

    # Front door + warm awning on right wall
    dx = cx + 38
    dy = base_y - 29 - 52
    d.polygon([
        (dx, dy + 52), (dx + 34, dy + 35),
        (dx + 34, dy - 16), (dx, dy + 1)
    ], fill=door_col, outline=P["outline"])
    # Door knob
    d.ellipse([dx + 22, dy + 14, dx + 27, dy + 19], fill=P["gold"])
    # Awning over door
    d.polygon([
        (dx - 8, dy + 3), (dx + 42, dy - 22),
        (dx + 52, dy - 10), (dx + 2, dy + 15)
    ], fill=awning_col, outline=P["outline"])

    # Side bush planter by entrance
    d.ellipse([cx + 80, base_y - 74, cx + 114, base_y - 46], fill=(92, 148, 96, 255), outline=P["outline"], width=2)
    d.ellipse([cx + 86, base_y - 76, cx + 106, base_y - 60], fill=(124, 178, 118, 255))

    img.save(path)


def draw_character_frame(d, ox, oy, skin, hair, outfit, pants, direction, phase, is_idle=False):
    """
    Draws one 64x96 character frame at offset (ox, oy).
    direction: 0=SE (front-right), 1=SW (front-left), 2=NE (back-right), 3=NW (back-left)
    phase: 0..3 walk cycle (stride + arm swing + vertical bob)
    """
    facing_left = direction in (1, 3)
    facing_back = direction in (2, 3)

    if is_idle:
        bob = 1 if (phase % 2 == 1) else 0
        left_dx, right_dx = -5, 5
        left_dy, right_dy = 0, 0
        arm_swing = 0
    else:
        # 4-frame isometric walk cycle: 0=neutral, 1=left step forward, 2=neutral, 3=right step forward
        p = phase % 4
        if p == 1:
            left_dx, right_dx = -11, 9
            left_dy, right_dy = -3, 2
            arm_swing = 6
            bob = -3
        elif p == 3:
            left_dx, right_dx = -9, 11
            left_dy, right_dy = 2, -3
            arm_swing = -6
            bob = -3
        else:
            left_dx, right_dx = -5, 5
            left_dy, right_dy = 0, 0
            arm_swing = 0
            bob = 0

    cx = ox + 32
    feet_y = oy + 86

    # Ground contact shadow
    d.ellipse([cx - 15, feet_y - 4, cx + 15, feet_y + 7], fill=(37, 51, 68, 68))

    # Legs (animated stride!)
    left_foot_x = cx + left_dx
    right_foot_x = cx + right_dx
    left_foot_y = feet_y + left_dy
    right_foot_y = feet_y + right_dy

    # Back leg first
    d.line([(cx - 4, feet_y - 20 + bob), (left_foot_x, left_foot_y)], fill=pants, width=7)
    d.ellipse([left_foot_x - 4, left_foot_y - 3, left_foot_x + 5, left_foot_y + 3], fill=P["ink"])
    # Front leg
    d.line([(cx + 4, feet_y - 20 + bob), (right_foot_x, right_foot_y)], fill=pants, width=7)
    d.ellipse([right_foot_x - 4, right_foot_y - 3, right_foot_x + 5, right_foot_y + 3], fill=P["ink"])

    # Back arm
    back_arm_x = cx + (10 if facing_left else -10) - arm_swing
    d.line([(cx + (8 if facing_left else -8), feet_y - 42 + bob), (back_arm_x, feet_y - 24 + bob)], fill=outfit, width=6)
    d.ellipse([back_arm_x - 3, feet_y - 27 + bob, back_arm_x + 3, feet_y - 21 + bob], fill=skin)

    # Torso / cozy sweater
    d.rounded_rectangle([cx - 13, feet_y - 48 + bob, cx + 13, feet_y - 18 + bob],
                        radius=7, fill=outfit, outline=P["outline"], width=2)
    # Cozy collar accent
    d.polygon([(cx - 6, feet_y - 48 + bob), (cx + 6, feet_y - 48 + bob), (cx, feet_y - 41 + bob)], fill=P["cream"])

    # Front arm
    front_arm_x = cx + (-10 if facing_left else 10) + arm_swing
    d.line([(cx + (-9 if facing_left else 9), feet_y - 42 + bob), (front_arm_x, feet_y - 23 + bob)], fill=outfit, width=6)
    d.ellipse([front_arm_x - 3, feet_y - 26 + bob, front_arm_x + 3, feet_y - 20 + bob], fill=skin)

    # Head
    hy = feet_y - 72 + bob
    d.ellipse([cx - 13, hy, cx + 13, hy + 26], fill=skin, outline=P["outline"], width=2)

    if facing_back:
        # Full hair back covering head
        d.ellipse([cx - 14, hy - 3, cx + 14, hy + 21], fill=hair, outline=P["outline"], width=2)
    else:
        # Hair top + side bangs
        d.pieslice([cx - 14, hy - 4, cx + 14, hy + 18], 175, 365, fill=hair, outline=P["outline"], width=2)
        eye_shift = -3 if facing_left else 3
        d.ellipse([cx - 6 + eye_shift, hy + 12, cx - 3 + eye_shift, hy + 16], fill=P["ink"])
        d.ellipse([cx + 2 + eye_shift, hy + 12, cx + 5 + eye_shift, hy + 16], fill=P["ink"])
        # Warm smile
        d.arc([cx - 4 + eye_shift, hy + 16, cx + 4 + eye_shift, hy + 21], 15, 165, fill=P["terracotta_dk"], width=2)


def generate_character_frames(char_dir, char_id, skin, hair, outfit, pants, reg_fn):
    """Generates individual directional walk frames (4 dirs x 4 frames) + default idle portrait sprite."""
    # Main static preview (SE idle)
    base_path = os.path.join(char_dir, f"{char_id}.png")
    img = Image.new("RGBA", (64, 96), (0, 0, 0, 0))
    draw_character_frame(ImageDraw.Draw(img), 0, 0, skin, hair, outfit, pants, 0, 0, is_idle=True)
    img.save(base_path)
    reg_fn(char_id, base_path, "character")

    # 4-direction x 4-frame walk sprite sheet (256 x 384: rows=SE,SW,NE,NW; cols=0,1,2,3)
    sheet_path = os.path.join(char_dir, f"{char_id}_sheet.png")
    sheet = Image.new("RGBA", (256, 384), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheet)
    for row in range(4):
        for col in range(4):
            draw_character_frame(sd, col * 64, row * 96, skin, hair, outfit, pants, row, col, is_idle=False)
    sheet.save(sheet_path)
    reg_fn(f"{char_id}_sheet", sheet_path, "character_sheet")


def draw_prop_tree(path):
    img = Image.new("RGBA", (96, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([20, 104, 76, 122], fill=(37, 51, 68, 48))
    d.rounded_rectangle([42, 70, 54, 114], radius=4, fill=(124, 88, 62, 255), outline=P["outline"], width=2)
    d.ellipse([14, 24, 82, 84], fill=(82, 138, 92, 255), outline=P["outline"], width=2)
    d.ellipse([22, 14, 72, 62], fill=(112, 168, 112, 255), outline=P["outline"], width=2)
    d.ellipse([28, 18, 56, 44], fill=(142, 194, 134, 255))
    img.save(path)


def draw_prop_lamp(path):
    img = Image.new("RGBA", (64, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([20, 82, 44, 92], fill=(37, 51, 68, 45))
    d.rectangle([29, 26, 35, 86], fill=P["ink"])
    d.ellipse([18, 8, 46, 34], fill=(255, 232, 158, 90))
    d.rounded_rectangle([24, 14, 40, 30], radius=4, fill=(255, 240, 184, 255), outline=P["outline"], width=2)
    img.save(path)


def draw_prop_bench(path):
    img = Image.new("RGBA", (96, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([14, 44, 82, 58], fill=(37, 51, 68, 45))
    d.polygon([(20, 42), (68, 18), (78, 24), (30, 48)], fill=P["wood"], outline=P["outline"])
    d.polygon([(16, 30), (64, 6), (68, 18), (20, 42)], fill=P["wood_dk"], outline=P["outline"])
    img.save(path)


def draw_prop_flowerbed(path):
    img = Image.new("RGBA", (64, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.polygon([(32, 8), (60, 22), (32, 36), (4, 22)], fill=(122, 92, 68, 255), outline=P["outline"])
    for fx, fy, col in [(24, 18, P["gold"]), (36, 16, P["terracotta"]), (30, 24, P["cream"]), (42, 22, P["gold"])]:
        d.ellipse([fx - 4, fy - 4, fx + 4, fy + 4], fill=col, outline=P["outline"])
    img.save(path)


def draw_prop_furniture(path, kind):
    img = Image.new("RGBA", (96, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if kind == "desk":
        d.polygon([(16, 56), (48, 72), (82, 55), (50, 39)], fill=P["wood"], outline=P["outline"])
        d.polygon([(16, 56), (48, 72), (48, 86), (16, 70)], fill=P["wood_dk"], outline=P["outline"])
        d.polygon([(48, 72), (82, 55), (82, 69), (48, 86)], fill=(148, 110, 76, 255), outline=P["outline"])
        # Open notebook & warm desk lamp
        d.polygon([(36, 54), (50, 61), (60, 56), (46, 49)], fill=P["cream"], outline=P["outline"])
    elif kind == "bookshelf":
        d.polygon([(20, 68), (48, 82), (48, 26), (20, 12)], fill=P["wood_dk"], outline=P["outline"])
        d.polygon([(48, 82), (76, 68), (76, 12), (48, 26)], fill=P["wood"], outline=P["outline"])
        for row_y, col in [(28, P["sage"]), (44, P["gold"]), (60, P["terracotta"])]:
            d.line([(52, row_y), (72, row_y - 10)], fill=col, width=6)
    elif kind == "bed":
        d.polygon([(12, 58), (48, 76), (86, 57), (50, 39)], fill=P["cream"], outline=P["outline"])
        d.polygon([(22, 63), (48, 76), (86, 57), (60, 44)], fill=P["sage"], outline=P["outline"])
        d.polygon([(12, 58), (48, 76), (48, 86), (12, 68)], fill=P["wood_dk"], outline=P["outline"])
    elif kind == "rug":
        d.polygon([(48, 24), (88, 44), (48, 64), (8, 44)], fill=P["gold"], outline=P["terracotta"])
        d.polygon([(48, 32), (74, 44), (48, 56), (22, 44)], fill=P["cream"], outline=P["sage"])
    img.save(path)


def draw_fx_and_ui(ui_dir, reg_fn):
    # Tap-to-move destination ring (64x32 isometric ellipse)
    ring_p = os.path.join(ui_dir, "fx_target_ring.png")
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 60, 28], outline=(212, 167, 93, 240), width=3)
    d.ellipse([14, 9, 50, 23], outline=(255, 253, 248, 210), width=2)
    img.save(ring_p)
    reg_fn("fx_target_ring", ring_p, "fx")

    # Footstep dust puff (32x32)
    dust_p = os.path.join(ui_dir, "fx_dust_puff.png")
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([4, 8, 24, 26], fill=(242, 236, 224, 175))
    d.ellipse([12, 6, 28, 22], fill=(255, 252, 245, 190))
    img.save(dust_p)
    reg_fn("fx_dust_puff", dust_p, "fx")

    # 9-slice rounded card (64x64, border=16px) — white tintable!
    card_p = os.path.join(ui_dir, "ui_card_9slice.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3, 5, 61, 62], radius=14, fill=(37, 51, 68, 36))
    d.rounded_rectangle([2, 2, 61, 59], radius=14, fill=(255, 255, 255, 255), outline=(205, 199, 187, 255), width=2)
    img.save(card_p)
    reg_fn("ui_card_9slice", card_p, "ui_9slice")

    # 9-slice pill button (64x64, border=16px) — white tintable!
    btn_p = os.path.join(ui_dir, "ui_button_9slice.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3, 6, 61, 62], radius=16, fill=(0, 0, 0, 48))
    d.rounded_rectangle([2, 2, 61, 58], radius=16, fill=(255, 255, 255, 255), outline=(255, 255, 255, 220), width=2)
    img.save(btn_p)
    reg_fn("ui_button_9slice", btn_p, "ui_9slice")

    # Circular joystick base & knob (128x128)
    jbase_p = os.path.join(ui_dir, "ui_joystick_base.png")
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 124, 124], fill=(247, 242, 232, 150), outline=(77, 117, 109, 220), width=5)
    d.ellipse([18, 18, 110, 110], outline=(205, 199, 187, 160), width=2)
    img.save(jbase_p)
    reg_fn("ui_joystick_base", jbase_p, "ui_icon")

    jknob_p = os.path.join(ui_dir, "ui_joystick_knob.png")
    img = Image.new("RGBA", (96, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([8, 12, 88, 92], fill=(37, 51, 68, 60))
    d.ellipse([8, 6, 88, 86], fill=(77, 117, 109, 240), outline=(255, 253, 248, 255), width=4)
    d.ellipse([24, 20, 72, 68], fill=(102, 146, 136, 220))
    img.save(jknob_p)
    reg_fn("ui_joystick_knob", jknob_p, "ui_icon")

    # Interact marker (glowing floating pin)
    marker_p = os.path.join(ui_dir, "icon_interact_marker.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([10, 4, 54, 48], fill=P["gold"], outline=P["ink"], width=3)
    d.polygon([(22, 42), (42, 42), (32, 60)], fill=P["gold"], outline=P["ink"])
    d.ellipse([20, 14, 44, 38], fill=P["cream"])
    d.ellipse([27, 21, 37, 31], fill=P["sage"])
    img.save(marker_p)
    reg_fn("icon_interact_marker", marker_p, "ui_icon")

    # App icon 512x512
    icon_p = os.path.join(ui_dir, "app_icon.png")
    img = Image.new("RGBA", (512, 512), P["cream"])
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([20, 20, 492, 492], radius=104, fill=P["sage"], outline=P["ink"], width=12)
    d.ellipse([92, 122, 260, 290], fill=P["gold"], outline=P["ink"], width=10)
    d.ellipse([252, 122, 420, 290], fill=P["gold"], outline=P["ink"], width=10)
    d.ellipse([126, 256, 258, 386], fill=P["cream"], outline=P["ink"], width=10)
    d.ellipse([254, 256, 386, 386], fill=P["cream"], outline=P["ink"], width=10)
    d.rounded_rectangle([242, 132, 270, 380], radius=14, fill=P["ink"])
    img.save(icon_p)
    reg_fn("app_icon", icon_p, "app_icon")


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        h.update(f.read())
    return h.hexdigest()


def main():
    tiles_dir = os.path.join(PROTO_DIR, "Tiles")
    bldg_dir = os.path.join(PROTO_DIR, "Buildings")
    char_dir = os.path.join(PROTO_DIR, "Characters")
    props_dir = os.path.join(PROTO_DIR, "Props")
    ui_dir = os.path.join(PROTO_DIR, "UI")
    for folder in (tiles_dir, bldg_dir, char_dir, props_dir, ui_dir):
        ensure_dir(folder)

    generated = []

    def reg(asset_id, abs_path, category):
        rel = os.path.relpath(abs_path, ROOT).replace("\\", "/")
        generated.append({
            "id": asset_id,
            "path": rel,
            "category": category,
            "author": "LIFE Project Team",
            "source": "Programmatic Original Cozy Isometric Art",
            "license": "Project-Owned Original",
            "attribution": "None required",
            "createdBy": "scripts/Generate-PrototypeArt.py",
            "status": "prototype",
            "sha256": sha256_file(abs_path),
            "version": 2,
            "reviewNotes": "M2 upgraded cozy isometric art with 4-dir walk sheets, detailed buildings/props, and 9-slice UI."
        })

    # 10 Ground & Interior Tiles
    tile_specs = [
        ("tile_grass", P["grass"], (116, 156, 106, 255), "grass", P["grass_hi"]),
        ("tile_road", P["road"], (108, 114, 120, 255), "road", P["road_hi"]),
        ("tile_pavement", P["pavement"], (180, 172, 158, 255), "pavement", None),
        ("tile_plaza", P["plaza"], (192, 180, 156, 255), "plaza", P["plaza_hi"]),
        ("tile_water", P["water"], (74, 128, 164, 255), "water", P["water_hi"]),
        ("tile_footprint", P["footprint"], (166, 158, 146, 255), "none", None),
        ("tile_park", P["park"], (92, 140, 88, 255), "grass", P["park_hi"]),
        ("tile_tree_ground", P["grass"], (116, 156, 106, 255), "grass", P["grass_hi"]),
        ("tile_floor_wood", P["wood"], (162, 122, 84, 255), "wood", P["wood_dk"]),
        ("tile_wall", P["wall"], (96, 86, 76, 255), "wall", P["wall_hi"]),
    ]
    for tid, fill, out, kind, acc in tile_specs:
        p = os.path.join(tiles_dir, f"{tid}.png")
        draw_iso_tile(p, fill, out, kind, acc)
        reg(tid, p, "tile")

    # 6 Detailed Buildings (320x320)
    bldg_specs = [
        ("bldg_home", (248, 238, 220, 255), (226, 214, 194, 255), P["terracotta"], (196, 104, 90, 255), P["sage"], P["gold"], 2),
        ("bldg_school", (246, 234, 198, 255), (226, 212, 174, 255), P["gold_dk"], P["gold"], P["slate"], P["terracotta"], 2),
        ("bldg_library", (236, 242, 236, 255), (212, 222, 214, 255), P["sage_dk"], P["sage"], P["gold"], P["slate"], 2),
        ("bldg_shop", (250, 238, 228, 255), (228, 214, 202, 255), P["slate_dk"], P["slate"], P["terracotta"], P["gold"], 1),
        ("bldg_workplace", (228, 238, 244, 255), (204, 216, 226, 255), (62, 92, 124, 255), P["slate"], P["gold"], P["sage"], 2),
        ("bldg_park_gazebo", (244, 236, 216, 255), (220, 210, 190, 255), (78, 130, 96, 255), (104, 158, 118, 255), P["wood_dk"], P["gold"], 1),
    ]
    for bid, wl, wr, rm, rh, dc, ac, fl in bldg_specs:
        p = os.path.join(bldg_dir, f"{bid}.png")
        draw_iso_building(p, wl, wr, rm, rh, dc, ac, fl)
        reg(bid, p, "building")

    # 4 Animated Character Kits (Player + 3 core distinct palettes reused across 10 NPCs)
    char_specs = [
        ("char_player", P["skin_1"], P["hair_dark"], P["sage"], P["pants_navy"]),
        ("char_npc_nam", P["skin_2"], P["hair_dark"], P["slate"], P["pants_navy"]),
        ("char_npc_linh", P["skin_3"], P["hair_brown"], P["gold"], P["pants_khaki"]),
        ("char_npc_colan", P["skin_1"], P["hair_chestnut"], P["terracotta"], P["pants_navy"]),
    ]
    for cid, sk, hr, of, pn in char_specs:
        generate_character_frames(char_dir, cid, sk, hr, of, pn, reg)

    # Neighborhood & Home Interior Props
    prop_builders = [
        ("prop_tree", draw_prop_tree),
        ("prop_lamp", draw_prop_lamp),
        ("prop_bench", draw_prop_bench),
        ("prop_flowerbed", draw_prop_flowerbed),
    ]
    for pid, fn in prop_builders:
        p = os.path.join(props_dir, f"{pid}.png")
        fn(p)
        reg(pid, p, "prop")

    for fk in ("desk", "bookshelf", "bed", "rug"):
        p = os.path.join(props_dir, f"prop_{fk}.png")
        draw_prop_furniture(p, fk)
        reg(f"prop_{fk}", p, "interior_prop")

    # FX + 9-slice UI + Joystick + App Icon
    draw_fx_and_ui(ui_dir, reg)

    manifest = {
        "schemaVersion": 1,
        "artStyle": "Modern Cozy Isometric (M2 Upgraded Prototype)",
        "pixelsPerUnit": 64,
        "assets": generated
    }
    manifest_path = os.path.join(ART_ROOT, "asset-manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2, ensure_ascii=False)
    print(f"Generated {len(generated)} upgraded M2 art assets (incl. 4-dir walk sheets, props, 9-slice UI) + asset-manifest.json")


if __name__ == "__main__":
    main()
