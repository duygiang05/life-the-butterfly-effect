#!/usr/bin/env python3
"""
Generates original Modern Cozy Isometric prototype PNG assets for LIFE — The Butterfly Effect (M1).
Follows GDD Section 10 palette and exact dimensions (64x32 diamond tiles, 256x256 buildings, 64x96 characters).
Automatically writes Assets/_Life/Art/asset-manifest.json with SHA-256 checksums and status='prototype'.
"""
import hashlib
import json
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART_ROOT = os.path.join(ROOT, "Assets", "_Life", "Art")
PROTO_DIR = os.path.join(ART_ROOT, "Prototype")

# GDD Section 10.1 Warm Cozy Palette
PALETTE = {
    "cream": (247, 242, 232, 255),
    "ink": (37, 51, 68, 255),
    "sage": (77, 117, 109, 255),
    "gold": (212, 167, 93, 255),
    "slate": (80, 127, 167, 255),
    "terracotta": (166, 76, 67, 255),
    "border": (205, 199, 187, 255),
    "grass": (140, 179, 126, 255),
    "grass_hi": (158, 194, 140, 255),
    "park": (118, 168, 112, 255),
    "road": (142, 145, 148, 255),
    "pavement": (214, 206, 191, 255),
    "plaza": (229, 217, 192, 255),
    "water": (108, 164, 196, 255),
    "wood": (196, 155, 112, 255),
    "wall": (132, 118, 106, 255),
    "footprint": (184, 176, 164, 255),
    "skin_1": (238, 204, 176, 255),
    "skin_2": (226, 186, 154, 255),
    "skin_3": (244, 214, 188, 255),
    "hair_dark": (54, 48, 52, 255),
    "hair_brown": (94, 68, 54, 255),
}


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)


def draw_iso_tile(path, fill, outline, accent=None):
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(32, 0), (63, 15), (32, 31), (0, 15)]
    d.polygon(pts, fill=fill, outline=outline)
    if accent:
        inner = [(32, 6), (50, 15), (32, 24), (14, 15)]
        d.polygon(inner, fill=accent)
    img.save(path)


def draw_iso_building(path, wall_left, wall_right, roof_color, door_color):
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Soft ground shadow
    d.polygon([(128, 246), (232, 196), (128, 146), (24, 196)], fill=(37, 51, 68, 45))
    # Left wall (lit from upper-left)
    d.polygon([(36, 192), (128, 238), (128, 134), (36, 88)], fill=wall_left, outline=PALETTE["ink"])
    # Right wall (soft shaded)
    d.polygon([(128, 238), (220, 192), (220, 88), (128, 134)], fill=wall_right, outline=PALETTE["ink"])
    # Roof diamond + pitched cap
    d.polygon([(128, 36), (228, 86), (128, 136), (28, 86)], fill=roof_color, outline=PALETTE["ink"])
    # Windows left wall
    d.polygon([(58, 132), (82, 144), (82, 170), (58, 158)], fill=PALETTE["cream"], outline=PALETTE["ink"])
    d.polygon([(92, 149), (114, 160), (114, 186), (92, 175)], fill=PALETTE["cream"], outline=PALETTE["ink"])
    # Door right wall
    d.polygon([(156, 224), (186, 209), (186, 162), (156, 177)], fill=door_color, outline=PALETTE["ink"])
    img.save(path)


def draw_character(path, skin, hair, outfit):
    img = Image.new("RGBA", (64, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Ground shadow at feet (pivot bottom-center)
    d.ellipse([18, 82, 46, 94], fill=(37, 51, 68, 60))
    # Legs
    d.rectangle([23, 66, 30, 87], fill=PALETTE["ink"])
    d.rectangle([34, 66, 41, 87], fill=PALETTE["ink"])
    # Torso / cozy outfit
    d.rounded_rectangle([18, 38, 46, 69], radius=6, fill=outfit, outline=PALETTE["ink"], width=2)
    # Head
    d.ellipse([20, 14, 44, 38], fill=skin, outline=PALETTE["ink"], width=2)
    # Hair cap
    d.pieslice([19, 10, 45, 34], 180, 360, fill=hair, outline=PALETTE["ink"], width=2)
    # Friendly eyes
    d.ellipse([26, 25, 29, 28], fill=PALETTE["ink"])
    d.ellipse([35, 25, 38, 28], fill=PALETTE["ink"])
    img.save(path)


def draw_tree(path):
    img = Image.new("RGBA", (64, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([14, 80, 50, 94], fill=(37, 51, 68, 50))
    d.rectangle([28, 56, 36, 86], fill=(120, 86, 62, 255), outline=PALETTE["ink"])
    d.ellipse([10, 18, 54, 64], fill=(92, 146, 98, 255), outline=PALETTE["ink"], width=2)
    d.ellipse([16, 12, 44, 42], fill=(122, 174, 118, 255))
    img.save(path)


def draw_icon_marker(path):
    img = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([8, 6, 56, 54], fill=PALETTE["gold"], outline=PALETTE["ink"], width=3)
    d.ellipse([22, 20, 42, 40], fill=PALETTE["cream"])
    img.save(path)


def draw_app_icon(path):
    img = Image.new("RGBA", (512, 512), PALETTE["cream"])
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([24, 24, 488, 488], radius=96, fill=PALETTE["sage"], outline=PALETTE["ink"], width=12)
    # Stylized cozy butterfly emblem (left & right wings)
    d.ellipse([96, 128, 260, 292], fill=PALETTE["gold"], outline=PALETTE["ink"], width=10)
    d.ellipse([252, 128, 416, 292], fill=PALETTE["gold"], outline=PALETTE["ink"], width=10)
    d.ellipse([128, 260, 258, 384], fill=PALETTE["cream"], outline=PALETTE["ink"], width=10)
    d.ellipse([254, 260, 384, 384], fill=PALETTE["cream"], outline=PALETTE["ink"], width=10)
    d.rounded_rectangle([242, 136, 270, 376], radius=14, fill=PALETTE["ink"])
    img.save(path)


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
    for p in (tiles_dir, bldg_dir, char_dir, props_dir, ui_dir):
        ensure_dir(p)

    generated = []

    def reg(asset_id, abs_path, category):
        rel = os.path.relpath(abs_path, ROOT).replace("\\", "/")
        generated.append({
            "id": asset_id,
            "path": rel,
            "category": category,
            "author": "LIFE Project Team",
            "source": "Programmatic Original Prototype",
            "license": "Project-Owned Original",
            "attribution": "None required",
            "createdBy": "scripts/Generate-PrototypeArt.py",
            "status": "prototype",
            "sha256": sha256_file(abs_path),
            "version": 1,
            "reviewNotes": "M1 cozy isometric prototype art (64 PPU); replace or polish during M4/M5 art review."
        })

    # 10 Ground/Interior Tiles
    tile_specs = [
        ("tile_grass", PALETTE["grass"], (112, 148, 102, 255), PALETTE["grass_hi"]),
        ("tile_road", PALETTE["road"], (110, 114, 118, 255), (156, 159, 162, 255)),
        ("tile_pavement", PALETTE["pavement"], (178, 170, 156, 255), None),
        ("tile_plaza", PALETTE["plaza"], (188, 176, 150, 255), (238, 228, 206, 255)),
        ("tile_water", PALETTE["water"], (78, 130, 164, 255), (132, 186, 214, 255)),
        ("tile_footprint", PALETTE["footprint"], (148, 142, 134, 255), None),
        ("tile_park", PALETTE["park"], (92, 138, 88, 255), (134, 182, 126, 255)),
        ("tile_tree_ground", PALETTE["grass"], (112, 148, 102, 255), None),
        ("tile_floor_wood", PALETTE["wood"], (158, 120, 84, 255), (210, 170, 126, 255)),
        ("tile_wall", PALETTE["wall"], (92, 82, 74, 255), None),
    ]
    for tid, fill, out, acc in tile_specs:
        p = os.path.join(tiles_dir, f"{tid}.png")
        draw_iso_tile(p, fill, out, acc)
        reg(tid, p, "tile")

    # 6 Buildings
    bldg_specs = [
        ("bldg_home", (246, 236, 218, 255), (222, 210, 190, 255), PALETTE["terracotta"], PALETTE["sage"]),
        ("bldg_school", (244, 232, 194, 255), (222, 208, 168, 255), PALETTE["gold"], PALETTE["slate"]),
        ("bldg_library", (236, 240, 234, 255), (210, 218, 210, 255), PALETTE["sage"], PALETTE["gold"]),
        ("bldg_shop", (248, 236, 226, 255), (224, 210, 200, 255), PALETTE["slate"], PALETTE["terracotta"]),
        ("bldg_workplace", (228, 236, 242, 255), (202, 214, 224, 255), (68, 102, 136, 255), PALETTE["gold"]),
        ("bldg_park_gazebo", (242, 234, 214, 255), (218, 208, 188, 255), (96, 148, 118, 255), PALETTE["wood"]),
    ]
    for bid, wl, wr, roof, door in bldg_specs:
        p = os.path.join(bldg_dir, f"{bid}.png")
        draw_iso_building(p, wl, wr, roof, door)
        reg(bid, p, "building")

    # 4 Characters (Player + 3 M1 Living NPCs)
    char_specs = [
        ("char_player", PALETTE["skin_1"], PALETTE["hair_dark"], PALETTE["sage"]),
        ("char_npc_nam", PALETTE["skin_2"], PALETTE["hair_dark"], PALETTE["slate"]),
        ("char_npc_linh", PALETTE["skin_3"], PALETTE["hair_brown"], PALETTE["gold"]),
        ("char_npc_colan", PALETTE["skin_1"], PALETTE["hair_brown"], PALETTE["terracotta"]),
    ]
    for cid, skin, hair, outfit in char_specs:
        p = os.path.join(char_dir, f"{cid}.png")
        draw_character(p, skin, hair, outfit)
        reg(cid, p, "character")

    # Props & UI
    tree_p = os.path.join(props_dir, "prop_tree.png")
    draw_tree(tree_p)
    reg("prop_tree", tree_p, "prop")

    marker_p = os.path.join(ui_dir, "icon_interact_marker.png")
    draw_icon_marker(marker_p)
    reg("icon_interact_marker", marker_p, "ui_icon")

    icon_p = os.path.join(ui_dir, "app_icon.png")
    draw_app_icon(icon_p)
    reg("app_icon", icon_p, "app_icon")

    manifest = {
        "schemaVersion": 1,
        "artStyle": "Modern Cozy Isometric (Prototype M1)",
        "pixelsPerUnit": 64,
        "assets": generated
    }
    manifest_path = os.path.join(ART_ROOT, "asset-manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2, ensure_ascii=False)
    print(f"Generated {len(generated)} original prototype PNG assets + asset-manifest.json")


if __name__ == "__main__":
    main()
