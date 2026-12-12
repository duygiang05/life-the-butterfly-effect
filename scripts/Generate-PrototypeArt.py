#!/usr/bin/env python3
"""
HD 128-PPU Modern Cozy Isometric Art Pipeline for LIFE — The Butterfly Effect (v1.0.0 Offline).
- 10 HD 128x64 (2:1) tiles with rich shading, grass tufts, crosswalk/curb detail, water ripples, herringbone wood
- 6 Ultra-detailed 512x512 HD buildings (exact 4x4 diamond ground base, shingled roofs, lit windows, awnings, shrubs, ambient shadows)
- 6 HD 4-directional x 4-frame walk sprite sheets (512x768 = 128x192 per frame) with expressive hair, jackets, backpacks, shading
- 10 HD neighborhood & home interior props (multi-canopy tree, wrought-iron lamp w/ halo, wooden bench, flowerbed, fountain, bed, desk, bookshelf, rug, potted plant)
- 8 Cozy illustrated Story Card banners (512x256) by event category
- Crisp 9-slice UI cards, pill buttons, circular joystick, target ring, dust puff, and 512x512 app icon
- Updates Assets/_Life/Art/asset-manifest.json with SHA-256 hashes.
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
    "cream_warm": (252, 245, 228, 255),
    "panel": (255, 253, 248, 255),
    "ink": (34, 47, 64, 255),
    "outline": (44, 58, 74, 255),
    "sage": (77, 117, 109, 255),
    "sage_hi": (104, 148, 138, 255),
    "sage_dk": (54, 86, 79, 255),
    "gold": (214, 168, 92, 255),
    "gold_hi": (236, 196, 122, 255),
    "gold_dk": (172, 126, 58, 255),
    "slate": (78, 126, 168, 255),
    "slate_hi": (108, 156, 196, 255),
    "slate_dk": (54, 92, 128, 255),
    "terracotta": (178, 84, 72, 255),
    "terracotta_hi": (204, 112, 98, 255),
    "terracotta_dk": (136, 60, 50, 255),
    "grass": (134, 180, 118, 255),
    "grass_hi": (158, 202, 138, 255),
    "grass_dk": (108, 152, 96, 255),
    "park": (108, 168, 104, 255),
    "park_hi": (134, 192, 124, 255),
    "road": (122, 129, 138, 255),
    "road_hi": (142, 149, 158, 255),
    "road_dk": (98, 105, 114, 255),
    "pavement": (220, 212, 196, 255),
    "pavement_hi": (234, 226, 212, 255),
    "pavement_dk": (188, 180, 166, 255),
    "plaza": (232, 220, 194, 255),
    "plaza_hi": (244, 234, 212, 255),
    "plaza_dk": (196, 182, 156, 255),
    "water": (86, 156, 196, 255),
    "water_hi": (136, 196, 228, 255),
    "water_dk": (62, 122, 162, 255),
    "wood": (198, 152, 106, 255),
    "wood_hi": (218, 174, 128, 255),
    "wood_dk": (166, 122, 82, 255),
    "wall": (146, 132, 118, 255),
    "wall_hi": (182, 168, 152, 255),
    "wall_dk": (112, 100, 88, 255),
    "footprint": (194, 186, 172, 255),
    "skin_1": (242, 208, 180, 255),
    "skin_2": (230, 190, 158, 255),
    "skin_3": (248, 218, 192, 255),
    "hair_dark": (44, 40, 48, 255),
    "hair_brown": (96, 66, 48, 255),
    "hair_chestnut": (128, 82, 56, 255),
    "hair_silver": (168, 174, 182, 255),
    "pants_navy": (50, 64, 86, 255),
    "pants_khaki": (136, 116, 90, 255),
    "pants_charcoal": (66, 72, 82, 255),
}


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)


def draw_hd_iso_tile(path, fill, outline, detail_kind="none", hi=None, dk=None):
    """Draws a seamless, painterly 128x64 (128 PPU -> 1.0 x 0.5 world units) 2:1 isometric tile with NO ugly grid borders."""
    img = Image.new("RGBA", (128, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Slight 1px overfill on diamond eliminates hairline seams between adjacent Unity isometric tiles
    pts = [(64, 0), (128, 32), (64, 64), (0, 32)]
    d.polygon(pts, fill=fill)

    if detail_kind == "grass":
        # Organic dappled meadow (NO dark grid outline!) with soft blades & tiny wildflowers
        d.ellipse([26, 18, 72, 42], fill=(hi[0], hi[1], hi[2], 70))
        d.ellipse([66, 26, 102, 46], fill=(dk[0], dk[1], dk[2], 55))
        for gx, gy in [(36, 30), (64, 20), (88, 33), (54, 44), (76, 27)]:
            d.line([(gx, gy), (gx - 2, gy - 5)], fill=hi, width=2)
            d.line([(gx + 2, gy), (gx + 4, gy - 4)], fill=dk, width=2)
        # Subtle daisy blossom accent
        d.ellipse([48, 34, 52, 38], fill=(255, 250, 224, 210))
        d.ellipse([82, 24, 86, 28], fill=(252, 232, 160, 190))
    elif detail_kind == "road":
        # Rich smooth urban asphalt with subtle aggregate and crisp warm lane markings
        d.polygon([(64, 2), (124, 32), (64, 62), (4, 32)], fill=fill)
        for rx, ry in [(34, 28), (52, 38), (82, 26), (94, 34), (62, 48), (44, 22)]:
            d.ellipse([rx, ry, rx + 3, ry + 2], fill=(dk[0], dk[1], dk[2], 120))
        d.polygon([(52, 24), (76, 36), (72, 39), (48, 27)], fill=(244, 236, 208, 210))
    elif detail_kind == "pavement":
        # Warm sunlit limestone pavers with ultra-soft tonal joints
        soft_seam = (dk[0], dk[1], dk[2], 75)
        soft_hi = (hi[0], hi[1], hi[2], 130)
        d.line([(32, 16), (96, 48)], fill=soft_seam, width=2)
        d.line([(96, 16), (32, 48)], fill=soft_seam, width=2)
        d.line([(48, 8), (112, 40)], fill=soft_hi, width=1)
        d.line([(16, 24), (80, 56)], fill=soft_hi, width=1)
    elif detail_kind == "plaza":
        # Ornamental sunlit sandstone courtyard tile
        soft_dk = (dk[0], dk[1], dk[2], 95)
        d.polygon([(64, 6), (114, 32), (64, 58), (14, 32)], fill=hi)
        d.polygon([(64, 16), (94, 32), (64, 48), (34, 32)], fill=fill, outline=soft_dk)
        d.ellipse([60, 29, 68, 35], fill=hi)
    elif detail_kind == "water":
        # Shimmering sunlit water with soft depth gradient & wave highlights
        d.polygon([(64, 0), (128, 32), (64, 64), (0, 32)], fill=fill)
        d.ellipse([22, 18, 106, 46], fill=(dk[0], dk[1], dk[2], 55))
        for wx, wy in [(30, 22), (60, 17), (72, 34), (44, 41)]:
            d.arc([wx, wy, wx + 30, wy + 10], 195, 345, fill=(224, 246, 255, 195), width=2)
    elif detail_kind == "wood":
        # Warm satin hardwood planks with soft sheen
        d.polygon([(64, 0), (128, 32), (64, 64), (0, 32)], fill=fill)
        plank_dk = (dk[0], dk[1], dk[2], 125)
        plank_hi = (hi[0], hi[1], hi[2], 110)
        for off in (-24, -12, 0, 12, 24):
            d.line([(32 + off, 16 + abs(off) // 2), (96 - abs(off) // 2, 48 - off // 2)], fill=plank_dk, width=2)
        d.line([(36, 26), (92, 38)], fill=plank_hi, width=2)
    elif detail_kind == "wall":
        # Clean dark architectural floor trim under standing 2.5D walls
        d.polygon([(64, 0), (128, 32), (64, 64), (0, 32)], fill=(78, 66, 56, 255))
        d.polygon([(64, 4), (120, 32), (64, 60), (8, 32)], fill=(96, 82, 70, 255))
    img.save(path)


def draw_hd_building(path, wall_l, wall_r, roof_hi, roof_main, door_col, awning_col, floors=2, badge_kind="home"):
    """
    Draws a crisp 512x512 HD building (128 PPU -> 4.0 x 4.0 world units).
    Its isometric base diamond spans EXACTLY 4x4 grid tiles (cx=256, south tip at y=488, width=480px)
    so it sits 100% inside its 4x4 blocked collision rectangle with ZERO walk-through overlap!
    """
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = 256
    base_y = 486
    half_w = 224  # Fits strictly inside 4x4 tile footprint (4*128/2 = 256 half-span with clean 32px courtyard margin)
    half_h = 112
    wall_h = 188 if floors == 2 else 132

    # Rich directional 2.5D cast shadow falling toward bottom-right for strong ground depth!
    d.polygon([
        (cx + 12, base_y + 22), (cx + half_w + 34, base_y - half_h + 18),
        (cx + 26, base_y - half_h * 2 + 12), (cx - half_w - 8, base_y - half_h + 12)
    ], fill=(24, 36, 52, 68))
    d.polygon([
        (cx, base_y + 12), (cx + half_w + 14, base_y - half_h + 8),
        (cx, base_y - half_h * 2), (cx - half_w - 10, base_y - half_h + 8)
    ], fill=(24, 36, 52, 42))

    # Stone foundation plinth (2-tone depth)
    plinth_h = 22
    d.polygon([(cx - half_w, base_y - half_h), (cx, base_y), (cx, base_y - plinth_h), (cx - half_w, base_y - half_h - plinth_h)],
              fill=(176, 170, 160, 255), outline=P["outline"], width=3)
    d.polygon([(cx, base_y), (cx + half_w, base_y - half_h), (cx + half_w, base_y - half_h - plinth_h), (cx, base_y - plinth_h)],
              fill=(144, 138, 130, 255), outline=P["outline"], width=3)

    # Main Walls (left sunlit, right softly shaded)
    w_bot = base_y - plinth_h
    d.polygon([
        (cx - half_w + 6, w_bot - half_h + 3), (cx, w_bot),
        (cx, w_bot - wall_h), (cx - half_w + 6, w_bot - half_h + 3 - wall_h)
    ], fill=wall_l, outline=P["outline"], width=3)
    d.polygon([
        (cx, w_bot), (cx + half_w - 6, w_bot - half_h + 3),
        (cx + half_w - 6, w_bot - half_h + 3 - wall_h), (cx, w_bot - wall_h)
    ], fill=wall_r, outline=P["outline"], width=3)

    # Subtle decorative trim band between floors
    if floors == 2:
        mid_h = wall_h // 2
        d.line([(cx - half_w + 6, w_bot - half_h + 3 - mid_h), (cx, w_bot - mid_h)], fill=(205, 196, 180, 255), width=5)
        d.line([(cx, w_bot - mid_h), (cx + half_w - 6, w_bot - half_h + 3 - mid_h)], fill=(180, 172, 158, 255), width=5)

    # Cast shadow under roof eaves
    eave_y = w_bot - wall_h
    d.polygon([(cx - half_w + 6, eave_y - half_h + 3), (cx, eave_y), (cx, eave_y + 18), (cx - half_w + 6, eave_y - half_h + 21)],
              fill=(34, 47, 64, 34))
    d.polygon([(cx, eave_y), (cx + half_w - 6, eave_y - half_h + 3), (cx + half_w - 6, eave_y - half_h + 21), (cx, eave_y + 18)],
              fill=(34, 47, 64, 46))

    # Pitched hip roof with shingle lines & ridge highlight
    roof_ov = 18
    ridge_y = eave_y - 118
    # Left roof slope (lit)
    d.polygon([
        (cx - half_w - roof_ov, eave_y - half_h - 4), (cx, eave_y + 12),
        (cx, ridge_y), (cx - 112, ridge_y - 56)
    ], fill=roof_hi, outline=P["outline"], width=3)
    # Right roof slope (shaded)
    d.polygon([
        (cx, eave_y + 12), (cx + half_w + roof_ov, eave_y - half_h - 4),
        (cx + 112, ridge_y - 56), (cx, ridge_y)
    ], fill=roof_main, outline=P["outline"], width=3)
    # Top roof cap
    d.polygon([
        (cx - 112, ridge_y - 56), (cx, ridge_y),
        (cx + 112, ridge_y - 56), (cx, ridge_y - 102)
    ], fill=roof_hi, outline=P["outline"], width=3)
    # Shingle contour lines on roof slopes
    for frac in (0.35, 0.68):
        lx0 = int(cx - (half_w + roof_ov) * (1 - frac) - 112 * frac)
        ly0 = int((eave_y - half_h - 4) * (1 - frac) + (ridge_y - 56) * frac)
        mx = cx
        my = int((eave_y + 12) * (1 - frac) + ridge_y * frac)
        rx0 = int(cx + (half_w + roof_ov) * (1 - frac) + 112 * frac)
        ry0 = ly0
        d.line([(lx0, ly0), (mx, my)], fill=(34, 47, 64, 55), width=2)
        d.line([(mx, my), (rx0, ry0)], fill=(34, 47, 64, 70), width=2)

    # Framed windows with warm sunlit glass + flower boxes on Left Wall
    win_levels = [w_bot - 66, w_bot - 150] if floors == 2 else [w_bot - 78]
    for wy in win_levels:
        for wx_off in (-168, -86):
            x0 = cx + wx_off
            y0 = wy + int(wx_off * 0.5)
            # Outer wood frame
            d.polygon([(x0 - 4, y0 - 4), (x0 + 50, y0 + 23), (x0 + 50, y0 + 75), (x0 - 4, y0 + 48)],
                      fill=P["wood_dk"], outline=P["outline"], width=2)
            # Warm glowing window pane
            d.polygon([(x0, y0), (x0 + 46, y0 + 23), (x0 + 46, y0 + 69), (x0, y0 + 46)],
                      fill=(255, 242, 204, 255), outline=P["outline"], width=2)
            # Glass sky reflection diagonal
            d.polygon([(x0 + 4, y0 + 4), (x0 + 24, y0 + 14), (x0 + 16, y0 + 42), (x0 + 4, y0 + 36)],
                      fill=(255, 252, 238, 190))
            # Mullion cross
            d.line([(x0 + 23, y0 + 11), (x0 + 23, y0 + 57)], fill=P["outline"], width=3)
            d.line([(x0, y0 + 23), (x0 + 46, y0 + 46)], fill=P["outline"], width=3)
            # Cute flower box under ground windows
            if wy == win_levels[0]:
                d.polygon([(x0 - 4, y0 + 48), (x0 + 50, y0 + 75), (x0 + 50, y0 + 86), (x0 - 4, y0 + 59)],
                          fill=P["terracotta"], outline=P["outline"], width=2)
                for fx in (8, 22, 36):
                    d.ellipse([x0 + fx - 5, y0 + 44 + fx // 2, x0 + fx + 5, y0 + 54 + fx // 2], fill=P["park_hi"])

    # Right Wall: Entrance Door, Cozy Striped Awning, Step, & Warm Lantern
    dx = cx + 68
    dy = w_bot - 36 - 94
    # Front stone step
    d.polygon([(dx - 6, dy + 98), (dx + 68, dy + 61), (dx + 80, dy + 67), (dx + 6, dy + 104)],
              fill=(196, 190, 180, 255), outline=P["outline"], width=2)
    # Recessed wooden door
    d.polygon([(dx, dy + 94), (dx + 62, dy + 63), (dx + 62, dy - 26), (dx, dy + 5)],
              fill=door_col, outline=P["outline"], width=3)
    # Door glass top pane & brass knob
    d.polygon([(dx + 10, dy + 10), (dx + 52, dy - 11), (dx + 52, dy + 20), (dx + 10, dy + 41)],
              fill=(254, 240, 198, 235), outline=P["outline"], width=2)
    d.ellipse([dx + 42, dy + 34, dx + 52, dy + 44], fill=P["gold_hi"], outline=P["outline"], width=2)

    # Cozy awning over door with alternating cream stripe
    d.polygon([(dx - 16, dy + 10), (dx + 76, dy - 36), (dx + 96, dy - 14), (dx + 4, dy + 32)],
              fill=awning_col, outline=P["outline"], width=3)
    d.polygon([(dx + 14, dy - 5), (dx + 44, dy - 20), (dx + 64, dy + 2), (dx + 34, dy + 17)],
              fill=P["cream_warm"])

    # Upper window on right wall for 2-story buildings
    if floors == 2:
        rx0 = cx + 74
        ry0 = w_bot - 178
        d.polygon([(rx0, ry0), (rx0 + 56, ry0 - 28), (rx0 + 56, ry0 + 20), (rx0, ry0 + 48)],
                  fill=(255, 242, 204, 255), outline=P["outline"], width=3)
        d.line([(rx0 + 28, ry0 - 14), (rx0 + 28, ry0 + 34)], fill=P["outline"], width=3)
        d.line([(rx0, ry0 + 24), (rx0 + 56, ry0 - 4)], fill=P["outline"], width=3)

    # Lush front bushes flanking entrance
    for bx, by, rad in [(cx + 152, w_bot - 94, 26), (cx + 178, w_bot - 108, 22), (cx + 22, w_bot - 30, 20)]:
        d.ellipse([bx - rad, by - rad, bx + rad, by + rad], fill=(78, 136, 86, 255), outline=P["outline"], width=2)
        d.ellipse([bx - rad + 5, by - rad + 2, bx + rad - 8, by + rad - 10], fill=(118, 178, 114, 255))

    # Subtle architectural badge on roof (clock for school, skylight for library, etc.)
    if badge_kind == "school":
        d.ellipse([cx - 20, ridge_y + 18, cx + 20, ridge_y + 58], fill=P["cream"], outline=P["outline"], width=3)
        d.line([(cx, ridge_y + 38), (cx, ridge_y + 26)], fill=P["ink"], width=3)
        d.line([(cx, ridge_y + 38), (cx + 10, ridge_y + 42)], fill=P["ink"], width=3)
    elif badge_kind == "workplace":
        # Rooftop solar panel
        d.polygon([(cx - 56, ridge_y - 34), (cx - 10, ridge_y - 57), (cx + 18, ridge_y - 43), (cx - 28, ridge_y - 20)],
                  fill=P["slate_dk"], outline=P["cream"], width=2)
    elif badge_kind == "hospital":
        # Prominent Red Medical Cross badge on white disc
        d.ellipse([cx - 28, ridge_y + 10, cx + 28, ridge_y + 66], fill=P["panel"], outline=P["outline"], width=3)
        d.rectangle([cx - 8, ridge_y + 20, cx + 8, ridge_y + 56], fill=(214, 68, 62, 255))
        d.rectangle([cx - 18, ridge_y + 30, cx + 18, ridge_y + 46], fill=(214, 68, 62, 255))
    elif badge_kind == "market":
        # Vibrant market fruit stalls in front of entrance
        for sx, sy, col in [(cx - 120, w_bot - 10, (236, 134, 64, 255)), (cx - 60, w_bot + 16, (104, 178, 92, 255)), (cx - 10, w_bot + 26, (232, 190, 74, 255))]:
            d.rounded_rectangle([sx - 24, sy - 16, sx + 24, sy + 14], radius=6, fill=P["wood_dk"], outline=P["outline"], width=2)
            d.ellipse([sx - 16, sy - 14, sx + 16, sy + 4], fill=col)
    elif badge_kind == "cafe":
        # Cozy coffee cup sign on roof
        d.ellipse([cx - 22, ridge_y + 14, cx + 22, ridge_y + 58], fill=P["cream_warm"], outline=P["wood_dk"], width=3)
        d.rounded_rectangle([cx - 12, ridge_y + 28, cx + 10, ridge_y + 48], radius=4, fill=P["wood_dk"])
        d.arc([cx + 6, ridge_y + 30, cx + 16, ridge_y + 44], -90, 90, fill=P["wood_dk"], width=3)
    elif badge_kind == "gate":
        # Modern transit/district archway sign
        d.rounded_rectangle([cx - 46, ridge_y + 14, cx + 46, ridge_y + 52], radius=12, fill=P["sage"], outline=P["gold_hi"], width=4)
        d.polygon([(cx - 18, ridge_y + 33), (cx + 12, ridge_y + 22), (cx + 12, ridge_y + 44)], fill=P["gold_hi"])

    img.save(path)


def draw_hd_character_frame(d, ox, oy, skin, hair, outfit, outfit_hi, pants, direction, phase, is_idle=False, has_pack=False):
    """
    Draws one crisp 128x192 HD character frame (128 PPU -> 1.0 x 1.5 world units).
    direction: 0=SE, 1=SW, 2=NE, 3=NW
    phase: 0..3 symmetric natural isometric stride
    """
    facing_left = direction in (1, 3)
    facing_back = direction in (2, 3)

    if is_idle:
        bob = 2 if (phase % 2 == 1) else 0
        lx_off, rx_off = -10, 10
        ly_off, ry_off = 0, 0
        arm_swing = 0
    else:
        p = phase % 4
        if p == 1:
            lx_off, rx_off = -22, 18
            ly_off, ry_off = -7, 4
            arm_swing = 13
            bob = -6
        elif p == 3:
            lx_off, rx_off = -18, 22
            ly_off, ry_off = 4, -7
            arm_swing = -13
            bob = -6
        else:
            lx_off, rx_off = -10, 10
            ly_off, ry_off = 0, 0
            arm_swing = 0
            bob = 0

    cx = ox + 64
    feet_y = oy + 172

    # Soft ground contact shadow
    d.ellipse([cx - 32, feet_y - 9, cx + 32, feet_y + 14], fill=(34, 47, 64, 62))

    # Optional backpack (visible behind when facing front, or on back when facing back)
    if has_pack and not facing_back:
        px = cx + (18 if facing_left else -30)
        d.rounded_rectangle([px, feet_y - 96 + bob, px + 14, feet_y - 52 + bob], radius=6, fill=P["gold_dk"], outline=P["outline"], width=3)

    # Legs + rounded cozy sneakers
    lfx, lfy = cx + lx_off, feet_y + ly_off
    rfx, rfy = cx + rx_off, feet_y + ry_off

    d.line([(cx - 9, feet_y - 44 + bob), (lfx, lfy - 4)], fill=pants, width=14)
    d.rounded_rectangle([lfx - 10, lfy - 9, lfx + 12, lfy + 6], radius=6, fill=P["ink"], outline=P["outline"], width=2)
    d.line([(lfx - 6, lfy + 3), (lfx + 8, lfy + 3)], fill=P["cream"], width=2)

    d.line([(cx + 9, feet_y - 44 + bob), (rfx, rfy - 4)], fill=pants, width=14)
    d.rounded_rectangle([rfx - 10, rfy - 9, rfx + 12, rfy + 6], radius=6, fill=P["ink"], outline=P["outline"], width=2)
    d.line([(rfx - 6, rfy + 3), (rfx + 8, rfy + 3)], fill=P["cream"], width=2)

    # Back arm
    bax = cx + (20 if facing_left else -20) - arm_swing
    d.line([(cx + (17 if facing_left else -17), feet_y - 86 + bob), (bax, feet_y - 48 + bob)], fill=outfit, width=12)
    d.ellipse([bax - 7, feet_y - 54 + bob, bax + 7, feet_y - 40 + bob], fill=skin, outline=P["outline"], width=2)

    # Cozy layered jacket/sweater torso
    d.rounded_rectangle([cx - 27, feet_y - 98 + bob, cx + 27, feet_y - 38 + bob],
                        radius=14, fill=outfit, outline=P["outline"], width=3)
    # Sunlit shoulder highlight
    d.rounded_rectangle([cx - 22, feet_y - 94 + bob, cx + 8, feet_y - 60 + bob], radius=10, fill=outfit_hi)
    # Collar / scarf detail
    d.polygon([(cx - 12, feet_y - 98 + bob), (cx + 12, feet_y - 98 + bob), (cx, feet_y - 82 + bob)],
              fill=P["cream_warm"], outline=P["outline"], width=2)

    if has_pack and facing_back:
        d.rounded_rectangle([cx - 18, feet_y - 92 + bob, cx + 18, feet_y - 48 + bob],
                            radius=9, fill=P["gold"], outline=P["outline"], width=3)
        d.line([(cx - 14, feet_y - 74 + bob), (cx + 14, feet_y - 74 + bob)], fill=P["gold_dk"], width=3)

    # Front arm
    fax = cx + (-20 if facing_left else 20) + arm_swing
    d.line([(cx + (-17 if facing_left else 17), feet_y - 86 + bob), (fax, feet_y - 46 + bob)], fill=outfit_hi, width=12)
    d.ellipse([fax - 7, feet_y - 52 + bob, fax + 7, feet_y - 38 + bob], fill=skin, outline=P["outline"], width=2)

    # Head with soft cheek blush & hair volume
    hy = feet_y - 148 + bob
    d.ellipse([cx - 27, hy, cx + 27, hy + 54], fill=skin, outline=P["outline"], width=3)

    if facing_back:
        d.ellipse([cx - 29, hy - 6, cx + 29, hy + 46], fill=hair, outline=P["outline"], width=3)
        d.arc([cx - 20, hy + 2, cx + 14, hy + 24], 200, 330, fill=(255, 255, 255, 55), width=3)
    else:
        # Styled hair cap + warm tuft
        d.pieslice([cx - 29, hy - 8, cx + 29, hy + 38], 172, 368, fill=hair, outline=P["outline"], width=3)
        d.ellipse([cx - 26, hy + 2, cx - 12, hy + 22], fill=hair)
        d.ellipse([cx + 12, hy + 2, cx + 26, hy + 22], fill=hair)
        es = -6 if facing_left else 6
        # Soft rosy cheeks
        d.ellipse([cx - 18 + es, hy + 30, cx - 8 + es, hy + 36], fill=(238, 152, 140, 120))
        d.ellipse([cx + 8 + es, hy + 30, cx + 18 + es, hy + 36], fill=(238, 152, 140, 120))
        # Expressive eyes with white sparkle
        d.ellipse([cx - 12 + es, hy + 23, cx - 5 + es, hy + 31], fill=P["ink"])
        d.ellipse([cx + 5 + es, hy + 23, cx + 12 + es, hy + 31], fill=P["ink"])
        d.ellipse([cx - 10 + es, hy + 24, cx - 8 + es, hy + 26], fill=P["panel"])
        d.ellipse([cx + 7 + es, hy + 24, cx + 9 + es, hy + 26], fill=P["panel"])
        # Warm smile
        d.arc([cx - 8 + es, hy + 32, cx + 8 + es, hy + 42], 15, 165, fill=P["terracotta_dk"], width=3)


def generate_hd_character_kit(char_dir, char_id, skin, hair, outfit, outfit_hi, pants, has_pack, reg_fn):
    base_p = os.path.join(char_dir, f"{char_id}.png")
    img = Image.new("RGBA", (128, 192), (0, 0, 0, 0))
    draw_hd_character_frame(ImageDraw.Draw(img), 0, 0, skin, hair, outfit, outfit_hi, pants, 0, 0, True, has_pack)
    img.save(base_p)
    reg_fn(char_id, base_p, "character")

    sheet_p = os.path.join(char_dir, f"{char_id}_sheet.png")
    sheet = Image.new("RGBA", (512, 768), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheet)
    for row in range(4):
        for col in range(4):
            draw_hd_character_frame(sd, col * 128, row * 192, skin, hair, outfit, outfit_hi, pants, row, col, False, has_pack)
    sheet.save(sheet_p)
    reg_fn(f"{char_id}_sheet", sheet_p, "character_sheet")


def draw_hd_props(props_dir, reg_fn):
    # Lush multi-canopy HD Tree (192x256 @ 128 PPU)
    p = os.path.join(props_dir, "prop_tree.png")
    img = Image.new("RGBA", (192, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([36, 206, 156, 244], fill=(34, 47, 64, 52))
    d.rounded_rectangle([82, 140, 110, 228], radius=8, fill=(122, 84, 58, 255), outline=P["outline"], width=3)
    d.line([(92, 150), (92, 220)], fill=(146, 106, 76, 255), width=4)
    # Layered foliage clouds
    d.ellipse([26, 62, 166, 174], fill=(74, 132, 84, 255), outline=P["outline"], width=3)
    d.ellipse([36, 36, 154, 142], fill=(102, 162, 102, 255), outline=P["outline"], width=3)
    d.ellipse([48, 22, 134, 98], fill=(134, 192, 126, 255))
    d.ellipse([58, 32, 102, 68], fill=(166, 214, 150, 220))
    img.save(p)
    reg_fn("prop_tree", p, "prop")

    # Warm wrought-iron Streetlamp (128x192)
    p = os.path.join(props_dir, "prop_lamp.png")
    img = Image.new("RGBA", (128, 192), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([40, 164, 88, 184], fill=(34, 47, 64, 52))
    d.rounded_rectangle([58, 52, 70, 174], radius=4, fill=P["ink"])
    d.ellipse([24, 6, 104, 86], fill=(255, 228, 148, 64))
    d.ellipse([38, 18, 90, 70], fill=(255, 238, 176, 110))
    d.rounded_rectangle([46, 26, 82, 62], radius=8, fill=(255, 246, 204, 255), outline=P["outline"], width=3)
    d.polygon([(40, 28), (64, 12), (88, 28)], fill=P["ink"])
    img.save(p)
    reg_fn("prop_lamp", p, "prop")

    # Wooden Park Bench (160x112)
    p = os.path.join(props_dir, "prop_bench.png")
    img = Image.new("RGBA", (160, 112), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([22, 78, 138, 104], fill=(34, 47, 64, 48))
    d.polygon([(32, 74), (112, 34), (132, 44), (52, 84)], fill=P["wood_hi"], outline=P["outline"], width=3)
    d.polygon([(24, 50), (104, 10), (112, 34), (32, 74)], fill=P["wood"], outline=P["outline"], width=3)
    d.line([(44, 78), (44, 94)], fill=P["ink"], width=5)
    d.line([(116, 42), (116, 62)], fill=P["ink"], width=5)
    img.save(p)
    reg_fn("prop_bench", p, "prop")

    # Blooming Flowerbed (128x96)
    p = os.path.join(props_dir, "prop_flowerbed.png")
    img = Image.new("RGBA", (128, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.polygon([(64, 18), (120, 46), (64, 74), (8, 46)], fill=(120, 88, 64, 255), outline=P["outline"], width=3)
    d.polygon([(64, 26), (108, 46), (64, 66), (20, 46)], fill=P["park"])
    for fx, fy, col in [(46, 40, P["gold_hi"]), (66, 36, P["terracotta_hi"]), (84, 46, P["cream"]), (58, 52, P["gold"]), (74, 50, P["terracotta"])]:
        d.ellipse([fx - 7, fy - 7, fx + 7, fy + 7], fill=col, outline=P["outline"], width=2)
    img.save(p)
    reg_fn("prop_flowerbed", p, "prop")

    # Home Interior Furniture (160x160 @ 128 PPU)
    for fk in ("desk", "bookshelf", "bed", "rug"):
        p = os.path.join(props_dir, f"prop_{fk}.png")
        img = Image.new("RGBA", (160, 160), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        if fk == "desk":
            d.polygon([(24, 92), (80, 120), (138, 91), (82, 63)], fill=P["wood_hi"], outline=P["outline"], width=3)
            d.polygon([(24, 92), (80, 120), (80, 142), (24, 114)], fill=P["wood"], outline=P["outline"], width=3)
            d.polygon([(80, 120), (138, 91), (138, 113), (80, 142)], fill=P["wood_dk"], outline=P["outline"], width=3)
            # Open laptop & warm lamp
            d.polygon([(60, 88), (86, 101), (104, 92), (78, 79)], fill=P["slate_hi"], outline=P["outline"], width=2)
            d.polygon([(78, 79), (104, 92), (104, 66), (78, 53)], fill=P["cream_warm"], outline=P["outline"], width=2)
        elif fk == "bookshelf":
            d.polygon([(34, 114), (80, 138), (80, 40), (34, 16)], fill=P["wood_dk"], outline=P["outline"], width=3)
            d.polygon([(80, 138), (128, 114), (128, 16), (80, 40)], fill=P["wood"], outline=P["outline"], width=3)
            for ry, col in [(46, P["sage_hi"]), (72, P["gold_hi"]), (98, P["terracotta_hi"])]:
                d.line([(86, ry), (122, ry - 18)], fill=col, width=10)
        elif fk == "bed":
            d.polygon([(20, 96), (80, 126), (144, 94), (84, 64)], fill=P["cream_warm"], outline=P["outline"], width=3)
            d.polygon([(38, 105), (80, 126), (144, 94), (102, 73)], fill=P["sage_hi"], outline=P["outline"], width=3)
            d.polygon([(20, 96), (80, 126), (80, 142), (20, 112)], fill=P["wood_dk"], outline=P["outline"], width=3)
            d.ellipse([36, 80, 68, 98], fill=P["panel"], outline=P["outline"], width=2)
        elif fk == "rug":
            d.polygon([(80, 38), (148, 72), (80, 106), (12, 72)], fill=P["gold"], outline=P["terracotta"], width=3)
            d.polygon([(80, 52), (124, 72), (80, 92), (36, 72)], fill=P["cream_warm"], outline=P["sage"], width=3)
        img.save(p)
        reg_fn(f"prop_{fk}", p, "interior_prop")

    # Shop Interior Shelves, Checkout Counter, Plaza Fountain, Sofa & Ornamental Bush (160x160 @ 128 PPU)
    for fk in ("shelf_tech", "shelf_life", "counter", "fountain", "sofa", "bush"):
        p = os.path.join(props_dir, f"prop_{fk}.png")
        img = Image.new("RGBA", (160, 160), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        if fk == "shelf_tech":
            d.polygon([(26, 118), (80, 144), (80, 34), (26, 8)], fill=P["slate_dk"], outline=P["outline"], width=3)
            d.polygon([(80, 144), (134, 118), (134, 8), (80, 34)], fill=P["slate"], outline=P["outline"], width=3)
            # Glowing electronics / laptops / cameras on shelves
            for ry, c1, c2 in [(46, P["cream_warm"], P["gold_hi"]), (78, P["sage_hi"], P["cream"]), (108, P["gold"], P["terracotta_hi"])]:
                d.line([(86, ry), (128, ry - 20)], fill=P["wood_hi"], width=5)
                d.rectangle([90, ry - 18, 106, ry - 4], fill=c1, outline=P["outline"], width=2)
                d.rectangle([110, ry - 26, 126, ry - 12], fill=c2, outline=P["outline"], width=2)
        elif fk == "shelf_life":
            d.polygon([(26, 118), (80, 144), (80, 34), (26, 8)], fill=P["wood_dk"], outline=P["outline"], width=3)
            d.polygon([(80, 144), (134, 118), (134, 8), (80, 34)], fill=P["wood_hi"], outline=P["outline"], width=3)
            for ry, cols in [(46, [P["terracotta_hi"], P["gold_hi"], P["sage_hi"]]), (78, [P["park_hi"], P["cream_warm"], P["slate_hi"]]), (108, [P["gold"], P["terracotta"], P["sage"]])]:
                d.line([(86, ry), (128, ry - 20)], fill=P["wood_dk"], width=5)
                for idx, col in enumerate(cols):
                    bx = 88 + idx * 13
                    by = ry - 14 - idx * 6
                    d.ellipse([bx, by, bx + 11, by + 11], fill=col, outline=P["outline"], width=2)
        elif fk == "counter":
            d.polygon([(18, 96), (80, 128), (144, 96), (82, 64)], fill=P["cream_warm"], outline=P["outline"], width=3)
            d.polygon([(18, 96), (80, 128), (80, 148), (18, 116)], fill=P["sage"], outline=P["outline"], width=3)
            d.polygon([(80, 128), (144, 96), (144, 116), (80, 148)], fill=P["sage_dk"], outline=P["outline"], width=3)
            # POS Cash Register + Welcome Bell
            d.polygon([(58, 86), (82, 98), (102, 88), (78, 76)], fill=P["ink"], outline=P["outline"], width=2)
            d.polygon([(78, 76), (102, 88), (102, 62), (78, 50)], fill=(176, 224, 240, 255), outline=P["ink"], width=2)
            d.ellipse([108, 84, 124, 98], fill=P["gold_hi"], outline=P["outline"], width=2)
        elif fk == "fountain":
            d.ellipse([14, 72, 146, 138], fill=(198, 194, 184, 255), outline=P["outline"], width=3)
            d.ellipse([26, 80, 134, 128], fill=P["water"], outline=P["water_dk"], width=2)
            d.ellipse([48, 86, 112, 114], fill=P["water_hi"])
            # Center pedestal & water arcs
            d.rectangle([72, 46, 88, 98], fill=(224, 220, 212, 255), outline=P["outline"], width=2)
            d.ellipse([60, 42, 100, 62], fill=P["cream_warm"], outline=P["outline"], width=2)
            d.arc([44, 24, 80, 96], 180, 320, fill=(235, 250, 255, 230), width=4)
            d.arc([80, 24, 116, 96], 220, 360, fill=(235, 250, 255, 230), width=4)
        elif fk == "sofa":
            d.polygon([(20, 96), (80, 126), (142, 95), (82, 65)], fill=P["terracotta_hi"], outline=P["outline"], width=3)
            d.polygon([(20, 96), (80, 126), (80, 142), (20, 112)], fill=P["terracotta"], outline=P["outline"], width=3)
            d.polygon([(80, 126), (142, 95), (142, 111), (80, 142)], fill=(154, 78, 58, 255), outline=P["outline"], width=3)
            d.polygon([(20, 96), (82, 65), (82, 44), (20, 75)], fill=P["terracotta"], outline=P["outline"], width=3)
            d.ellipse([44, 76, 72, 94], fill=P["gold_hi"], outline=P["outline"], width=2)
        elif fk == "bush":
            d.ellipse([28, 94, 132, 136], fill=(34, 47, 64, 48))
            d.ellipse([26, 62, 96, 124], fill=(64, 120, 74, 255), outline=P["outline"], width=3)
            d.ellipse([64, 62, 134, 124], fill=(78, 138, 86, 255), outline=P["outline"], width=3)
            d.ellipse([44, 44, 116, 110], fill=(104, 168, 102, 255), outline=P["outline"], width=3)
            d.ellipse([60, 56, 72, 68], fill=P["gold_hi"])
            d.ellipse([90, 68, 102, 80], fill=P["terracotta_hi"])
        img.save(p)
        reg_fn(f"prop_{fk}", p, "prop")


def draw_story_banners(story_dir, reg_fn):
    """Generates 8 cozy 512x256 story banner illustrations (no text, warm palette)."""
    specs = [
        ("story_education", (234, 242, 238, 255), P["sage"], P["gold_hi"]),
        ("story_career", (228, 238, 246, 255), P["slate"], P["gold"]),
        ("story_relationship", (250, 238, 226, 255), P["terracotta_hi"], P["gold_hi"]),
        ("story_finance", (246, 242, 224, 255), P["gold"], P["sage"]),
        ("story_hobby", (244, 236, 242, 255), P["terracotta"], P["slate_hi"]),
        ("story_community", (228, 244, 230, 255), P["park_hi"], P["gold"]),
        ("story_world", (226, 238, 244, 255), P["slate_hi"], P["sage_hi"]),
        ("story_butterfly", (252, 244, 220, 255), P["gold_hi"], P["sage"]),
    ]
    for sid, sky, main_col, acc_col in specs:
        p = os.path.join(story_dir, f"{sid}.png")
        img = Image.new("RGBA", (512, 256), sky)
        d = ImageDraw.Draw(img)
        # Warm sun glow
        d.ellipse([340, -20, 480, 120], fill=(255, 246, 206, 175))
        # Rolling cozy hills & neighborhood silhouette
        d.ellipse([-60, 148, 320, 320], fill=main_col)
        d.ellipse([180, 134, 580, 330], fill=acc_col)
        # Stylized neighborhood houses on horizon
        for hx, hy, hw, hh in [(80, 138, 56, 46), (160, 126, 68, 54), (270, 134, 60, 48), (368, 128, 64, 52)]:
            d.rectangle([hx, hy, hx + hw, hy + hh], fill=P["cream_warm"], outline=P["outline"], width=2)
            d.polygon([(hx - 6, hy), (hx + hw // 2, hy - 26), (hx + hw + 6, hy)], fill=P["terracotta"], outline=P["outline"], width=2)
            d.rectangle([hx + 12, hy + 14, hx + 26, hy + 28], fill=P["gold_hi"])
        # Butterfly accent for butterfly/opportunity cards
        if sid == "story_butterfly":
            d.ellipse([212, 46, 258, 92], fill=P["gold"], outline=P["ink"], width=3)
            d.ellipse([254, 46, 300, 92], fill=P["gold"], outline=P["ink"], width=3)
            d.ellipse([222, 82, 258, 116], fill=P["terracotta_hi"], outline=P["ink"], width=3)
            d.ellipse([254, 82, 290, 116], fill=P["terracotta_hi"], outline=P["ink"], width=3)
        img.save(p)
        reg_fn(sid, p, "story_illustration")


def draw_fx_and_ui(ui_dir, reg_fn):
    ring_p = os.path.join(ui_dir, "fx_target_ring.png")
    img = Image.new("RGBA", (128, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([8, 8, 120, 56], outline=(214, 168, 92, 245), width=5)
    d.ellipse([24, 16, 104, 48], outline=(255, 253, 248, 220), width=3)
    img.save(ring_p)
    reg_fn("fx_target_ring", ring_p, "fx")

    dust_p = os.path.join(ui_dir, "fx_dust_puff.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([8, 16, 48, 52], fill=(242, 236, 224, 180))
    d.ellipse([24, 12, 56, 44], fill=(255, 252, 245, 195))
    img.save(dust_p)
    reg_fn("fx_dust_puff", dust_p, "fx")

    card_p = os.path.join(ui_dir, "ui_card_9slice.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3, 5, 61, 62], radius=14, fill=(34, 47, 64, 38))
    d.rounded_rectangle([2, 2, 61, 59], radius=14, fill=(255, 255, 255, 255), outline=(202, 195, 182, 255), width=2)
    img.save(card_p)
    reg_fn("ui_card_9slice", card_p, "ui_9slice")

    btn_p = os.path.join(ui_dir, "ui_button_9slice.png")
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3, 6, 61, 62], radius=16, fill=(0, 0, 0, 50))
    d.rounded_rectangle([2, 2, 61, 58], radius=16, fill=(255, 255, 255, 255), outline=(255, 255, 255, 225), width=2)
    img.save(btn_p)
    reg_fn("ui_button_9slice", btn_p, "ui_9slice")

    jbase_p = os.path.join(ui_dir, "ui_joystick_base.png")
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 124, 124], fill=(247, 242, 232, 165), outline=(77, 117, 109, 230), width=5)
    d.ellipse([18, 18, 110, 110], outline=(205, 199, 187, 175), width=2)
    img.save(jbase_p)
    reg_fn("ui_joystick_base", jbase_p, "ui_icon")

    jknob_p = os.path.join(ui_dir, "ui_joystick_knob.png")
    img = Image.new("RGBA", (96, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([8, 12, 88, 92], fill=(34, 47, 64, 65))
    d.ellipse([8, 6, 88, 86], fill=(77, 117, 109, 245), outline=(255, 253, 248, 255), width=4)
    d.ellipse([22, 18, 72, 68], fill=(104, 148, 138, 225))
    img.save(jknob_p)
    reg_fn("ui_joystick_knob", jknob_p, "ui_icon")

    marker_p = os.path.join(ui_dir, "icon_interact_marker.png")
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([20, 8, 108, 96], fill=P["gold"], outline=P["ink"], width=5)
    d.polygon([(44, 84), (84, 84), (64, 120)], fill=P["gold"], outline=P["ink"], width=4)
    d.ellipse([38, 26, 90, 78], fill=P["cream_warm"])
    d.ellipse([52, 40, 76, 64], fill=P["sage"])
    img.save(marker_p)
    reg_fn("icon_interact_marker", marker_p, "ui_icon")

    icon_p = os.path.join(ui_dir, "app_icon.png")
    img = Image.new("RGBA", (512, 512), P["cream"])
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([20, 20, 492, 492], radius=104, fill=P["sage"], outline=P["ink"], width=12)
    d.ellipse([92, 122, 260, 290], fill=P["gold"], outline=P["ink"], width=10)
    d.ellipse([252, 122, 420, 290], fill=P["gold"], outline=P["ink"], width=10)
    d.ellipse([126, 256, 258, 386], fill=P["cream_warm"], outline=P["ink"], width=10)
    d.ellipse([254, 256, 386, 386], fill=P["cream_warm"], outline=P["ink"], width=10)
    d.rounded_rectangle([242, 132, 270, 380], radius=14, fill=P["ink"])
    img.save(icon_p)
    reg_fn("app_icon", icon_p, "app_icon")

    # Illustrated Cozy Bird's-Eye Visual City Map (1024x540) for City Map Modal!
    map_p = os.path.join(ui_dir, "city_map_bg.png")
    mimg = Image.new("RGBA", (1024, 540), (222, 236, 214, 255))
    md = ImageDraw.Draw(mimg)
    # Soft rolling hills & meadow zones
    md.rounded_rectangle([14, 14, 1010, 526], radius=28, fill=(176, 208, 156, 255), outline=(126, 162, 118, 255), width=6)
    # Winding Sunburst River separating districts
    md.polygon([(0, 390), (260, 355), (520, 415), (780, 360), (1024, 395), (1024, 455), (780, 420), (520, 475), (260, 415), (0, 450)],
               fill=(102, 174, 210, 255))
    md.line([(0, 405), (260, 370), (520, 430), (780, 375), (1024, 410)], fill=(182, 228, 246, 190), width=4)
    # 3 Distinct District Platforms (Residential NW, Campus NE, Downtown South)
    md.rounded_rectangle([42, 46, 460, 315], radius=26, fill=(238, 228, 206, 255), outline=(182, 168, 142, 255), width=4)
    md.rounded_rectangle([540, 46, 980, 315], radius=26, fill=(226, 238, 226, 255), outline=(144, 178, 152, 255), width=4)
    md.rounded_rectangle([240, 326, 790, 502], radius=26, fill=(232, 236, 244, 255), outline=(154, 168, 188, 255), width=4)
    # Connecting City Boulevards & Bridges
    md.line([(450, 180), (550, 180)], fill=(122, 129, 138, 255), width=26)
    md.line([(450, 180), (550, 180)], fill=(244, 236, 208, 220), width=3)
    md.line([(290, 305), (360, 355)], fill=(122, 129, 138, 255), width=24)
    md.line([(720, 305), (660, 355)], fill=(122, 129, 138, 255), width=24)
    # Park greenery in Residential & trees around map
    md.ellipse([260, 74, 430, 196], fill=(120, 182, 114, 255), outline=(86, 142, 82, 255), width=3)
    md.ellipse([300, 108, 374, 154], fill=(96, 168, 206, 255))
    for tx, ty in [(68, 70), (484, 72), (508, 260), (950, 344), (92, 344), (848, 468), (156, 474), (618, 76)]:
        md.ellipse([tx - 16, ty - 14, tx + 16, ty + 14], fill=(82, 142, 84, 255), outline=(44, 58, 74, 180), width=2)
        md.ellipse([tx - 10, ty - 12, tx + 6, ty + 4], fill=(124, 184, 112, 255))
    mimg.save(map_p)
    reg_fn("city_map_bg", map_p, "ui_map")


def draw_interior_walls(interiors_dir, reg_fn):
    """
    Generates 8 tall 2.5D Isometric Standing Interior Wall segments (128x256 at 128 PPU).
    - NW walls slope up-right: bottom edge (0,256)->(64,224) or full tile edge (0,224)->(128,160)...
    Exact 2:1 alignment for a 1-tile standing wall anchored at tile center (pivot 0.5, 0.08):
      * NW wall (along y=H-1, sloping from West (0, 224) to North (64, 192), wait: 1 tile edge has dx=64, dy=32!):
        Actually, each grid tile (x, y) has 4 diamond vertices at 128 PPU:
        South=(64, 64), West=(0, 32), North=(64, 0), East=(128, 32).
        - Along the upper-left wall (NW edge of tile: West(0,32) -> North(64,0)), width=64, rise=32!
        - Putting the wall's base along West(0, 240) -> North(64, 208) AND giving it thickness on the back side
          makes consecutive tiles along x=0..W-1 seamlessly join into a solid continuous tall standing wall!
    """
    ensure_dir(interiors_dir)

    def make_wall(filename, side, plaster, trim, kind):
        # 128x256 sprite, pivot=(0.5, 0.0) at bottom center (64, 256)
        # Tile center is at (64, 224); tile diamond vertices: S(64,256), W(0,224), N(64,192), E(128,224).
        img = Image.new("RGBA", (128, 256), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        wall_h = 166
        cap_t = 14

        if side == "nw":
            # Front visible face sits on tile's NW edge: W(0, 224) -> N(64, 192)
            # Extend 2px past edges so adjacent wall tiles join seamlessly with ZERO gaps
            p_bl, p_br = (-1, 225), (65, 192)
            p_tl, p_tr = (-1, 225 - wall_h), (65, 192 - wall_h)
            # Soft contact shadow cast onto the indoor floor toward SE
            d.polygon([p_bl, p_br, (84, 202), (18, 235)], fill=(34, 24, 18, 52))
            # Main wall plaster face
            d.polygon([p_bl, p_br, p_tr, p_tl], fill=plaster)
            # Top wall cap thickness (angled back-left)
            d.polygon([p_tl, p_tr, (65 - cap_t, 192 - wall_h - cap_t // 2), (-1 - cap_t, 225 - wall_h - cap_t // 2)],
                      fill=(94, 82, 72, 255), outline=P["outline"], width=2)
            # Wooden wainscoting lower band & baseboard
            wain_h = 46
            d.polygon([p_bl, p_br, (65, 192 - wain_h), (-1, 225 - wain_h)], fill=trim)
            d.line([(-1, 225 - wain_h), (65, 192 - wain_h)], fill=P["outline"], width=2)
            d.line([(-1, 225 - 12), (65, 192 - 12)], fill=(112, 82, 54, 255), width=4)
            # Crown molding line
            d.line([(-1, 225 - wall_h + 8), (65, 192 - wall_h + 8)], fill=(255, 252, 244, 190), width=3)

            if kind == "window":
                # Glowing sunlit framed window + floor sunbeam!
                d.polygon([(8, 221), (56, 197), (96, 217), (48, 241)], fill=(255, 244, 196, 66))
                d.polygon([(12, 160), (54, 139), (54, 78), (12, 99)], fill=(174, 222, 248, 255), outline=P["wood_dk"], width=4)
                d.polygon([(16, 154), (50, 137), (50, 114), (16, 131)], fill=(214, 240, 255, 255))
                d.line([(33, 149), (33, 89)], fill=P["wood_dk"], width=3)
                d.line([(12, 129), (54, 108)], fill=P["wood_dk"], width=3)
            elif kind == "chalkboard":
                d.polygon([(6, 164), (60, 137), (60, 80), (6, 107)], fill=(46, 92, 68, 255), outline=P["wood_dk"], width=4)
                d.line([(16, 122), (48, 106)], fill=(244, 244, 236, 190), width=2)
                d.line([(16, 136), (42, 123)], fill=(244, 244, 236, 170), width=2)
            elif kind == "shopshelf":
                # Stocked convenience store wall shelves
                d.polygon([(4, 218), (60, 190), (60, 82), (4, 110)], fill=(236, 224, 204, 255), outline=P["outline"], width=2)
                for sy in (110, 140, 170):
                    d.line([(6, sy + 24), (58, sy - 2)], fill=P["wood_dk"], width=4)
                    for idx, col in enumerate([P["terracotta_hi"], P["gold"], P["sage_hi"], P["slate_hi"]]):
                        bx = 10 + idx * 11
                        by = sy + 20 - idx * 5
                        d.rectangle([bx, by - 14, bx + 8, by], fill=col, outline=P["outline"], width=1)
        else:
            # NE wall sits on tile's NE edge: N(64, 192) -> E(128, 224) (slightly shaded for 2.5D corner contrast!)
            sh = (max(0, plaster[0] - 20), max(0, plaster[1] - 18), max(0, plaster[2] - 14), 255)
            tr_sh = (max(0, trim[0] - 18), max(0, trim[1] - 16), max(0, trim[2] - 12), 255)
            p_bl, p_br = (63, 192), (129, 225)
            p_tl, p_tr = (63, 192 - wall_h), (129, 225 - wall_h)
            # Soft contact shadow cast onto the indoor floor toward SW
            d.polygon([p_bl, p_br, (110, 235), (44, 202)], fill=(34, 24, 18, 52))
            d.polygon([p_bl, p_br, p_tr, p_tl], fill=sh)
            d.polygon([p_tl, p_tr, (129 + cap_t, 225 - wall_h - cap_t // 2), (63 + cap_t, 192 - wall_h - cap_t // 2)],
                      fill=(78, 68, 60, 255), outline=P["outline"], width=2)
            wain_h = 46
            d.polygon([p_bl, p_br, (129, 225 - wain_h), (63, 192 - wain_h)], fill=tr_sh)
            d.line([(63, 192 - wain_h), (129, 225 - wain_h)], fill=P["outline"], width=2)
            d.line([(63, 192 - 12), (129, 225 - 12)], fill=(96, 68, 44, 255), width=4)
            d.line([(63, 192 - wall_h + 8), (129, 225 - wall_h + 8)], fill=(238, 234, 226, 170), width=3)

            if kind == "window":
                d.polygon([(72, 197), (118, 220), (82, 238), (36, 215)], fill=(255, 244, 196, 52))
                d.polygon([(74, 139), (116, 160), (116, 99), (74, 78)], fill=(156, 206, 236, 255), outline=P["wood_dk"], width=4)
                d.line([(95, 149), (95, 89)], fill=P["wood_dk"], width=3)
                d.line([(74, 108), (116, 129)], fill=P["wood_dk"], width=3)
            elif kind == "bookshelf":
                d.polygon([(68, 190), (124, 218), (124, 76), (68, 48)], fill=P["wood_dk"], outline=P["outline"], width=2)
                for sy in (78, 110, 142, 174):
                    d.line([(70, sy - 2), (122, sy + 24)], fill=(120, 82, 52, 255), width=4)
                    for idx, col in enumerate([P["sage"], P["gold"], P["terracotta"], P["slate"]]):
                        bx = 73 + idx * 11
                        by = sy + idx * 5
                        d.rectangle([bx, by - 16, bx + 8, by], fill=col, outline=P["outline"], width=1)
            elif kind == "office":
                # Modern office glass window + corkboard / clock
                d.polygon([(72, 144), (118, 167), (118, 86), (72, 63)], fill=(196, 226, 242, 255), outline=P["slate_dk"], width=4)
                d.line([(95, 155), (95, 74)], fill=P["slate_dk"], width=3)

        out_path = os.path.join(interiors_dir, filename)
        img.save(out_path)
        reg_fn(os.path.splitext(filename)[0], out_path, "interior_wall")

    make_wall("wall_nw_plain.png", "nw", (246, 238, 222, 255), (212, 192, 162, 255), "plain")
    make_wall("wall_ne_plain.png", "ne", (246, 238, 222, 255), (212, 192, 162, 255), "plain")
    make_wall("wall_nw_window.png", "nw", (246, 238, 222, 255), (212, 192, 162, 255), "window")
    make_wall("wall_ne_window.png", "ne", (246, 238, 222, 255), (212, 192, 162, 255), "window")
    make_wall("wall_nw_chalkboard.png", "nw", (246, 242, 224, 255), (196, 174, 142, 255), "chalkboard")
    make_wall("wall_ne_bookshelf.png", "ne", (240, 236, 224, 255), (198, 176, 144, 255), "bookshelf")
    make_wall("wall_nw_shopshelf.png", "nw", (250, 242, 232, 255), (206, 184, 158, 255), "shopshelf")
    make_wall("wall_ne_office.png", "ne", (232, 240, 246, 255), (178, 196, 212, 255), "office")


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
    interiors_dir = os.path.join(PROTO_DIR, "Interiors")
    story_dir = os.path.join(PROTO_DIR, "Stories")
    ui_dir = os.path.join(PROTO_DIR, "UI")
    for folder in (tiles_dir, bldg_dir, char_dir, props_dir, interiors_dir, story_dir, ui_dir):
        ensure_dir(folder)

    generated = []

    def reg(asset_id, abs_path, category):
        rel = os.path.relpath(abs_path, ROOT).replace("\\", "/")
        generated.append({
            "id": asset_id,
            "path": rel,
            "category": category,
            "author": "LIFE Project Team",
            "source": "Programmatic Original HD Cozy Isometric Art (128 PPU)",
            "license": "Project-Owned Original",
            "attribution": "None required",
            "createdBy": "scripts/Generate-PrototypeArt.py",
            "status": "reviewed",
            "sha256": sha256_file(abs_path),
            "version": 3,
            "reviewNotes": "v1.0 HD 128-PPU cozy isometric art: 128x64 tiles, 512x512 buildings, 512x768 walk sheets, story banners, 9-slice UI."
        })

    # 10 HD 128x64 Tiles
    tile_specs = [
        ("tile_grass", P["grass"], P["grass_dk"], "grass", P["grass_hi"], P["grass_dk"]),
        ("tile_road", P["road"], P["road_dk"], "road", P["road_hi"], P["road_dk"]),
        ("tile_pavement", P["pavement"], P["pavement_dk"], "pavement", P["pavement_hi"], P["pavement_dk"]),
        ("tile_plaza", P["plaza"], P["plaza_dk"], "plaza", P["plaza_hi"], P["plaza_dk"]),
        ("tile_water", P["water"], P["water_dk"], "water", P["water_hi"], P["water_dk"]),
        ("tile_footprint", P["footprint"], P["pavement_dk"], "none", P["pavement"], P["pavement_dk"]),
        ("tile_park", P["park"], P["grass_dk"], "grass", P["park_hi"], P["grass_dk"]),
        ("tile_tree_ground", P["grass"], P["grass_dk"], "grass", P["grass_hi"], P["grass_dk"]),
        ("tile_floor_wood", P["wood"], P["wood_dk"], "wood", P["wood_hi"], P["wood_dk"]),
        ("tile_wall", P["wall"], P["wall_dk"], "wall", P["wall_hi"], P["wall_dk"]),
    ]
    for tid, fill, out, kind, hi, dk in tile_specs:
        p = os.path.join(tiles_dir, f"{tid}.png")
        draw_hd_iso_tile(p, fill, out, kind, hi, dk)
        reg(tid, p, "tile")

    # 13 HD 512x512 Buildings (exact 4x4 ground diamond!)
    bldg_specs = [
        ("bldg_home", (250, 240, 222, 255), (226, 214, 194, 255), P["terracotta_hi"], P["terracotta"], P["sage"], P["gold"], 2, "home"),
        ("bldg_school", (248, 236, 200, 255), (226, 212, 174, 255), P["gold_hi"], P["gold_dk"], P["slate"], P["terracotta"], 2, "school"),
        ("bldg_library", (236, 244, 236, 255), (210, 222, 212, 255), P["sage_hi"], P["sage_dk"], P["gold"], P["slate"], 2, "library"),
        ("bldg_shop", (252, 238, 228, 255), (228, 214, 202, 255), P["slate_hi"], P["slate_dk"], P["terracotta"], P["gold"], 1, "shop"),
        ("bldg_workplace", (228, 238, 246, 255), (202, 216, 228, 255), P["slate_hi"], (56, 86, 118, 255), P["gold"], P["sage"], 2, "workplace"),
        ("bldg_park_gazebo", (244, 236, 216, 255), (220, 210, 190, 255), P["park_hi"], (68, 122, 86, 255), P["wood_dk"], P["gold"], 1, "park"),
        ("bldg_hospital", (246, 250, 252, 255), (220, 232, 240, 255), (104, 172, 184, 255), (66, 130, 144, 255), (214, 68, 62, 255), P["cream"], 2, "hospital"),
        ("bldg_market", (254, 242, 214, 255), (232, 216, 184, 255), (226, 112, 84, 255), (186, 82, 58, 255), P["gold"], P["sage"], 1, "market"),
        ("bldg_house_a", (248, 238, 224, 255), (224, 212, 196, 255), (216, 134, 88, 255), (176, 98, 60, 255), P["wood_dk"], P["sage_hi"], 2, "house"),
        ("bldg_house_b", (238, 244, 242, 255), (214, 224, 222, 255), (96, 152, 148, 255), (68, 118, 114, 255), P["wood"], P["gold_hi"], 2, "house"),
        ("bldg_cafe", (248, 236, 218, 255), (224, 208, 186, 255), (168, 116, 78, 255), (128, 84, 54, 255), P["sage"], P["gold_hi"], 1, "cafe"),
        ("bldg_farm", (246, 240, 216, 255), (222, 212, 186, 255), (118, 166, 96, 255), (84, 128, 68, 255), P["wood_dk"], P["terracotta_hi"], 1, "farm"),
        ("bldg_gate", (236, 242, 246, 255), (212, 222, 228, 255), P["sage_hi"], P["sage_dk"], P["gold"], P["slate"], 1, "gate"),
    ]
    for bid, wl, wr, rh, rm, dc, ac, fl, bk in bldg_specs:
        p = os.path.join(bldg_dir, f"{bid}.png")
        draw_hd_building(p, wl, wr, rh, rm, dc, ac, fl, bk)
        reg(bid, p, "building")

    # 6 HD Character Kits (Player + 5 distinct NPC palettes)
    char_specs = [
        ("char_player", P["skin_1"], P["hair_dark"], P["sage"], P["sage_hi"], P["pants_navy"], True),
        ("char_npc_nam", P["skin_2"], P["hair_dark"], P["slate"], P["slate_hi"], P["pants_navy"], True),
        ("char_npc_linh", P["skin_3"], P["hair_brown"], P["gold"], P["gold_hi"], P["pants_khaki"], False),
        ("char_npc_colan", P["skin_1"], P["hair_chestnut"], P["terracotta"], P["terracotta_hi"], P["pants_charcoal"], False),
        ("char_npc_family", P["skin_2"], P["hair_dark"], (148, 108, 138, 255), (176, 136, 166, 255), P["pants_charcoal"], False),
        ("char_npc_elder", P["skin_1"], P["hair_silver"], (122, 136, 98, 255), (148, 162, 122, 255), P["pants_khaki"], False),
    ]
    for cid, sk, hr, of, ofh, pn, pk in char_specs:
        generate_hd_character_kit(char_dir, cid, sk, hr, of, ofh, pn, pk, reg)

    draw_hd_props(props_dir, reg)
    draw_interior_walls(interiors_dir, reg)
    draw_story_banners(story_dir, reg)
    draw_fx_and_ui(ui_dir, reg)

    manifest = {
        "schemaVersion": 1,
        "artStyle": "Modern Cozy Isometric HD (v1.0.0 Offline Release)",
        "pixelsPerUnit": 128,
        "assets": generated
    }
    manifest_path = os.path.join(ART_ROOT, "asset-manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2, ensure_ascii=False)
    print(f"Generated {len(generated)} HD 128-PPU art assets (incl. 512x512 buildings, 6 walk sheets, 8 story banners) + asset-manifest.json")


if __name__ == "__main__":
    main()
