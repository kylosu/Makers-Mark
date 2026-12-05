"""Builds the Workshop preview and description panels: icon medallions and RimWorld's title face over a RimWorld-style
world map, where each faction holds a territory in its own colour.

  python scripts/workshop_images.py            # the description panels
  python scripts/workshop_images.py preview    # About/Preview.png

Writes docs/images/workshop/*.png, or the Workshop preview. Needs Pillow, NumPy and Windows' Segoe UI.

The world shown is one example: faction names are from the in-game captures in work/showcase, their specialities are
picked to show medieval gear, and every trait is one Defs/CraftBonusDefs.xml can roll for that category. The master
trait text is MakersMark_MasterCraftsman's description, and the learning and reforging lines follow
Languages/English/Keyed. Re-render when those change.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "docs" / "images" / "workshop"
ITEM_TEX = ROOT / "Textures" / "Things" / "Item"
FRAGMENT = ITEM_TEX / "MakersMark_LostFragment.png"
RELIC_PART = ITEM_TEX / "MakersMark_RelicPart.png"
# Vanilla sprites, faction icons and world-map textures, extracted from the game (never committed). Names are case
# sensitive:
#   python E:/Coding/Templates/tools/rimworld-textures/extract.py Things/Item/Equipment/WeaponMelee/Longsword \
#     Things/Item/Equipment/WeaponRanged/BowRecurve Things/Pawn/Humanlike/Apparel/PlateArmor/PlateArmor \
#     World/WorldObjects/Expanding/Village World/WorldObjects/Expanding/Town World/WorldObjects/Expanding/TownRough \
#     World/WorldObjects/Expanding/Empire UI/Icons/PassionMajor UI/Icons/Prisoner UI/Commands/Trade \
#     UI/Letters/LetterUnopened Things/Building/Misc/AncientTerminal/AncientTerminal_south \
#     World/WorldObjects/Expanding/Sites/AncientComplex World/WorldObjects/Expanding/Sites/AncientRelic \
#     Things/Pawn/Humanlike/Apparel/FlakJacket/FlakJacket \
#     Things/Pawn/Humanlike/Apparel/PowerArmor/PowerArmor \
#     World/Biomes/TemperateForest World/Biomes/TemperateSwamp World/Biomes/AridShrubland World/Biomes/Desert \
#     World/Biomes/BorealForest World/Biomes/Tundra World/Biomes/Ocean \
#     World/Hills/SmallHills World/Hills/LargeHills World/Hills/Mountains --out work/art
ART = ROOT / "work" / "art"
TITLE_FONT = "E:/Coding/Rimworld/Configurable Quality/artifacts/steam-page-mockup/RimWordFont.ttf"
FONTS = "C:/Windows/Fonts/"

# Twice Steam's 636-pixel description column, so text stays sharp when scaled down.
W = 1272
TEXT = (240, 236, 228)
MUTED = (200, 196, 190)
GOOD = (150, 226, 132)
STEEL = (196, 200, 206)  # vanilla draws stuff-made gear white and tints it by material

# Each faction's colours: territory, dark, accent for labels, border and ring.
TRIBE = ((96, 116, 58), (26, 32, 16), (196, 222, 140), (138, 158, 96))
SHOIN = ((64, 98, 140), (20, 28, 48), (150, 196, 236), (104, 132, 168))
TONA = ((140, 66, 50), (44, 20, 18), (240, 170, 130), (170, 110, 92))
EMPIRE = ((150, 116, 48), (44, 30, 12), (246, 210, 128), (186, 152, 86))
SEAL_RED = ((120, 40, 58), (34, 12, 20), (240, 150, 170), (168, 96, 116))

# The example world: name, faction icon, its tint on the world map, colours, speciality, gear sprite, trait.
FACTIONS = {
    "tribe": ("The Ashfern Clans", "Village", (150, 190, 90), TRIBE, "Bow", "BowRecurve", "+13% range"),
    "shoin": ("Southeastern Shoin", "Town", (120, 170, 230), SHOIN, "Armour", "PlateArmor", "+15% sharp armour"),
    "tona": ("The Tona Coalition", "TownRough", (230, 130, 100), TONA, "Blade", "Longsword", "+11% damage"),
    "empire": ("The Shattered Empire", "Empire", (240, 200, 90), EMPIRE, "Blade", "Longsword", "+12% attack speed"),
}
TINTED = {"Longsword", "Mace", "PlateArmor"}


def font(size, weight="regular"):
    files = {"regular": "segoeui.ttf", "semibold": "seguisb.ttf", "bold": "segoeuib.ttf"}
    return ImageFont.truetype(FONTS + files[weight], size)


def sprite(name, colour=None):
    """A sprite from work/art, or the mod's own texture by path, cropped to its content. Stuff-made gear and faction
    icons are white in the files, so they take a tint."""
    im = Image.open(name if isinstance(name, Path) else ART / f"{name}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    colour = colour or (STEEL if name in TINTED else None)
    if colour:
        r, g, b, a = im.split()
        r, g, b = (ch.point(lambda v, c=c: v * c // 255) for ch, c in zip((r, g, b), colour))
        im = Image.merge("RGBA", (r, g, b, a))
    return im


def fit(im, box):
    scale = min(box / im.width, box / im.height)
    return im.resize((max(1, round(im.width * scale)), max(1, round(im.height * scale))), Image.LANCZOS)


# --------------------------------------------------------------------------------------------------------------------
# The world map behind every image


BIOME_TEX = ["TemperateForest", "TemperateSwamp", "AridShrubland", "Desert", "BorealForest", "Tundra"]
BIOME_AT = [0.0, 0.34, 0.46, 0.60, 0.72, 0.86]


def noise(w, h, scale, seed, octaves=4):
    """Smooth value noise in 0..1."""
    rng = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        cells = max(2, int(scale * 2 ** o))
        grid = rng.random((cells + 1, cells + 1))
        out += np.asarray(Image.fromarray((grid * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), float) / 255 * amp
        total += amp
        amp *= 0.5
    return out / total


def hexes(w, h, size):
    """For a pointy-top hex grid like RimWorld's world map: how close each pixel is to its tile's edge (1 on the
    line), and the centre of the tile it falls in."""
    y, x = np.mgrid[0:h, 0:w].astype(float)
    cx, cz = (np.sqrt(3) / 3 * x - y / 3) / size, (2 / 3 * y) / size
    cy = -cx - cz
    rx, ry, rz = np.round(cx), np.round(cy), np.round(cz)
    dx, dy, dz = abs(rx - cx), abs(ry - cy), abs(rz - cz)
    fx = np.where((dx > dy) & (dx > dz), -ry - rz, rx)
    fz = np.where(~((dx > dy) & (dx > dz)) & ~(dy > dz), -rx - ry, rz)
    tx, ty = size * np.sqrt(3) * (fx + fz / 2), size * 1.5 * fz
    px, py = np.abs(x - tx), np.abs(y - ty)
    inner = size * np.sqrt(3) / 2
    edge = np.maximum(px / inner, (px * 0.5 + py * np.sqrt(3) / 2) / inner)
    return (np.clip((edge - 0.9) / 0.1, 0, 1), np.clip(tx, 0, w - 1).astype(int), np.clip(ty, 0, h - 1).astype(int))


def texture(name, w, h, scale=0.7):
    a = np.asarray(Image.open(ART / f"{name}.png").convert("RGB"), float)
    y, x = np.mgrid[0:h, 0:w]
    return a[(y * scale).astype(int) % a.shape[0], (x * scale).astype(int) % a.shape[1]]


def world(w, h, lights, size=15, seed=3):
    """A hex world in RimWorld's own biome textures, hills and rivers, with one territory per light, bordered in its
    colour. Returns the image and which light owns each pixel (-1 for sea)."""
    edges, tcx, tcy = hexes(w, h, size)
    y, x = np.mgrid[0:h, 0:w]
    coast = np.minimum.reduce([x / w, (w - x) / w, y / h * 1.6, (h - y) / h * 1.6])
    elev = noise(w, h, 3, 101 + seed, octaves=5) * 0.75 + np.clip(coast * 3.2, 0, 1) * 0.45
    e = elev[tcy, tcx]
    m = noise(w, h, 2.5, 202 + seed)[tcy, tcx]
    r = noise(w, h, 7, 303 + seed, octaves=3)[tcy, tcx]
    sea = e < 0.55

    base = np.zeros((h, w, 3))
    for at, name in zip(BIOME_AT, BIOME_TEX):
        base[m >= at] = texture(name, w, h)[m >= at]
    base[sea] = texture("Ocean", w, h)[sea] * (0.8 + 0.35 * (e[sea] / 0.55))[:, None]

    # Each territory grows from its light, nudged up or down so the borders don't run straight, with ragged edges.
    rng = np.random.default_rng(5 + seed)
    seeds = [(lx, ly + rng.uniform(-0.25, 0.25) * h) for lx, ly, _ in lights]
    jag = noise(w, h, 4, 404 + seed, octaves=3)[tcy, tcx] - 0.5
    dist = np.stack([np.hypot(tcx - sx, tcy - sy) + jag * 260 * (i % 2 * 2 - 1) for i, (sx, sy) in enumerate(seeds)])
    owner = np.where(sea, -1, dist.argmin(0))
    for i, (_, _, colours) in enumerate(lights):
        base[owner == i] = base[owner == i] * 0.72 + np.array(colours[0]) * 0.42
    im = Image.fromarray(np.clip(base * (1 - 0.22 * edges[..., None]), 0, 255).astype(np.uint8)).convert("RGBA")

    # The game's hill and mountain sprites on rough land.
    atlases = {n: Image.open(ART / f"{n}.png").convert("RGBA") for n in ("SmallHills", "LargeHills", "Mountains")}
    seen = set()
    for tx, ty, rough, wet in zip(tcx.ravel()[::7], tcy.ravel()[::7], r.ravel()[::7], sea.ravel()[::7]):
        if wet or rough < 0.56 or (tx, ty) in seen:
            continue
        seen.add((tx, ty))
        atlas = atlases["SmallHills" if rough < 0.62 else "LargeHills" if rough < 0.68 else "Mountains"]
        q = int((tx * 7 + ty * 13) % 4)
        cell = atlas.crop(((q % 2) * 64, (q // 2) * 64, (q % 2) * 64 + 64, (q // 2) * 64 + 64))
        cell = cell.resize((int(size * 2.2), int(size * 2.2)), Image.LANCZOS)
        im.alpha_composite(cell, (int(tx - cell.width / 2), int(ty - cell.height / 2)))

    d = ImageDraw.Draw(im)
    for _ in range(3):  # rivers meandering out to the sea
        px, py = rng.uniform(0.2, 0.8) * w, rng.uniform(0.35, 0.75) * h
        ang = rng.uniform(0, 2 * np.pi)
        pts = [(px, py)]
        for _ in range(80):
            ang += rng.normal(0, 0.35)
            px, py = px + np.cos(ang) * 9, py + np.sin(ang) * 9
            if not (0 <= px < w and 0 <= py < h):
                break
            pts.append((px, py))
            if sea[int(py), int(px)]:
                break
        d.line(pts, fill=(70, 104, 150), width=4, joint="curve")

    border = np.zeros((h, w), bool)
    border[:, 1:] |= owner[:, 1:] != owner[:, :-1]
    border[1:, :] |= owner[1:, :] != owner[:-1, :]
    line = np.asarray(Image.fromarray(border.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(3)))
    for i, (_, _, colours) in enumerate(lights):
        layer = Image.new("RGBA", (w, h), colours[3] + (255,))
        layer.putalpha(Image.fromarray(np.where(owner == i, line, 0).astype(np.uint8)))
        im.alpha_composite(layer)
    return im, owner


def map_background(w, h, lights, darken=0.74):
    """The world map lit like a lamp over a table, darkened so the medallions and text sit in front of it."""
    im, owner = world(w, h, lights)
    y, x = np.mgrid[0:h, 0:w]
    lamp = np.clip(1.3 - np.hypot((x - w / 2) / w, (y - h * 0.4) / h) * 1.2, 0.45, 1.2)
    a = np.asarray(im, float)
    a[..., :3] *= lamp[..., None] * np.array([1.0, 0.94, 0.84]) * darken
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), owner


def scrim(im, lights, alpha=105):
    """Darkens softly behind each column's medallion and text."""
    w, h = im.size
    layer = Image.new("L", (w, h), 0)
    colw = w / len(lights)
    for lx, ly, _ in lights:
        ImageDraw.Draw(layer).rounded_rectangle((lx - colw * 0.44, ly - 0.30 * h, lx + colw * 0.44, ly + 0.33 * h),
                                                radius=60, fill=alpha)
    shade = Image.new("RGBA", (w, h), (6, 6, 10, 255))
    shade.putalpha(layer.filter(ImageFilter.GaussianBlur(40)))
    im.alpha_composite(shade)


def on_content(px, py, lights, w, h, pad=20):
    """Whether a point falls on the title, a column's medallion or its label band."""
    if py < min(ly for _, ly, _ in lights) - 0.27 * h and w * 0.08 < px < w * 0.92:
        return True
    colw, r = w / len(lights), 0.165 * h
    for lx, ly, _ in lights:
        cy = ly - 0.06 * h
        if (px - lx) ** 2 + (py - cy) ** 2 < (r + 24 + pad) ** 2:
            return True
        if abs(px - lx) < colw * 0.47 and cy + r < py < cy + r + 0.17 * h + pad:
            return True
    return False


def settlements(im, owner, lights, per=3, size=30):
    """Each faction's own world-map icon in its land, a few per faction, in the gaps around the content."""
    w, h = im.size
    rng = np.random.default_rng(81)
    placed = []
    for i, (lx, ly, colours) in enumerate(lights):
        f = next(f for f in FACTIONS.values() if f[3] is colours)
        icon = fit(sprite(f[1], f[2]), size)
        count = 0
        for _ in range(4000):
            if count == per:
                break
            px, py = int(rng.uniform(50, w - 50)), int(rng.uniform(50, h - 50))
            if owner[py, px] != i or any(on_content(px + ox, py + oy, lights, w, h)
                                         for ox in (-size // 2, size // 2) for oy in (-size // 2, size // 2)):
                continue
            if any((px - qx) ** 2 + (py - qy) ** 2 < 110 ** 2 for qx, qy in placed):
                continue
            placed.append((px, py))
            count += 1
            shadow = Image.new("RGBA", im.size, (0, 0, 0, 0))
            ImageDraw.Draw(shadow).ellipse((px - size * 0.5, py - size * 0.42, px + size * 0.5, py + size * 0.55),
                                           fill=(0, 0, 0, 85))
            im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(3)))
            im.alpha_composite(icon, (px - icon.width // 2, py - icon.height // 2))


def faction_map(w, h, lights):
    """For the faction columns: the map with a soft shade behind each column and settlements in the gaps."""
    im, owner = map_background(w, h, lights)
    scrim(im, lights)
    settlements(im, owner, lights)
    return im


def card_map(w, h, lights):
    """For cards with longer text: the same map, darker, without settlements."""
    return map_background(w, h, lights, darken=0.5)[0]


# --------------------------------------------------------------------------------------------------------------------
# Drawing


def smooth_circle(im, cx, cy, r, fill, outline, width):
    """A circle drawn at four times the size and scaled down, since ImageDraw's own circles have jagged edges."""
    k, pad = 4, width + 2
    side = (r + pad) * 2
    big = Image.new("RGBA", (side * k, side * k), (0, 0, 0, 0))
    c = side * k / 2
    ImageDraw.Draw(big).ellipse((c - r * k, c - r * k, c + r * k, c + r * k), fill=fill, outline=outline, width=width * k)
    im.alpha_composite(big.resize((side, side), Image.LANCZOS), (round(cx - side / 2), round(cy - side / 2)))


def medallion(im, cx, cy, r, ring, art, badge=None, size=None):
    """A dark disc with a soft shadow and a thin ring, the art inside, and an optional small badge (faction icon and
    its tint) on the lower right."""
    w, h = im.size
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse((cx - r - 6, cy - r + 10, cx + r + 6, cy + r + 26), fill=(0, 0, 0, 120))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(max(6, r // 8))))
    smooth_circle(im, cx, cy, r, (0, 0, 0, 90), ring + (210,), 3)
    if art.width > art.height * 2.5:
        # A long, thin sprite such as a sword reads larger across the disc's diagonal.
        art = art.rotate(40, expand=True, resample=Image.BICUBIC)
    art = fit(art, size or round(r * (1.55 if art.width > art.height * 0.8 and art.height > art.width * 0.8 else 1.3)))
    im.alpha_composite(art, (cx - art.width // 2, cy - art.height // 2))
    if badge:
        icon, tint = badge
        br = round(r * 0.36)
        bx, by = round(cx + r * 0.68), round(cy + r * 0.68)
        smooth_circle(im, bx, by, br, (16, 16, 20, 235), ring + (255,), 3)
        mark = fit(sprite(icon, tint), round(br * 1.25))
        im.alpha_composite(mark, (bx - mark.width // 2, by - mark.height // 2))


def title(d, x, y, text, size, anchor="la"):
    # The face draws capital O as a star emblem; its lower case is the same letterforms with a plain O.
    text = text.replace("O", "o")
    f = ImageFont.truetype(TITLE_FONT, size)
    d.text((x + 3, y + 3), text, font=f, fill=(0, 0, 0, 150), anchor=anchor)
    d.text((x, y), text, font=f, fill=TEXT, anchor=anchor)


def label(d, accent, x, y, text, size=26, anchor="la"):
    d.text((x, y), text.upper(), font=font(size, "semibold"), fill=accent, anchor=anchor)
    return y + size + 10


def centred(d, cx, y, text, f, fill):
    d.text((cx, y), text, font=f, fill=fill, anchor="ma")


def faction_column(im, key, cx, cy, r, name_size):
    """A faction's medallion with its name and effect under it, centred on cx."""
    name, icon, tint, colours, category, gear, trait = FACTIONS[key]
    medallion(im, cx, cy, r, colours[3], sprite(gear), badge=(icon, tint))
    d = ImageDraw.Draw(im)
    y = cy + r + 22
    centred(d, cx, y, name, font(name_size, "semibold"), TEXT)
    centred(d, cx, y + name_size + 12, trait, font(name_size + 2, "bold"), GOOD)


def columns(w, h, keys, cy):
    """Column centres, and the lights for the map: each faction's territory centred a little below its medallion."""
    xs = [w * (2 * i + 1) // (2 * len(keys)) for i in range(len(keys))]
    return xs, [(x, cy + 0.06 * h, FACTIONS[k][3]) for x, k in zip(xs, keys)]


def save(im, name):
    OUT.mkdir(parents=True, exist_ok=True)
    im.convert("RGB").save(OUT / name, optimize=True)
    print(OUT / name)


# --------------------------------------------------------------------------------------------------------------------
# The images


def speciality():
    """The world: four factions, each known for one craft."""
    h, cy = 600, 268
    keys = ["tribe", "shoin", "tona", "empire"]
    xs, lights = columns(W, h, keys, cy)
    im = faction_map(W, h, lights)
    title(ImageDraw.Draw(im), W // 2, 40, "A WORLD OF CRAFTS", 46, anchor="ma")
    for x, k in zip(xs, keys):
        faction_column(im, k, x, cy, 108, name_size=26)
    save(im, "speciality.png")


def traits():
    """A longsword from an Empire master, with a second Blade trait reforged on from the Tona Coalition."""
    h = 560
    im = card_map(W, h, [(170, 280, EMPIRE)])
    accent = EMPIRE[2]
    medallion(im, 170, 280, 120, EMPIRE[3], sprite("Longsword"), badge=("Empire", FACTIONS["empire"][2]))
    d = ImageDraw.Draw(im)
    x, vx = 350, 640
    title(d, x, 40, "Steel longsword (legendary)", 40)
    y = label(d, accent, x + 2, 100, "Item")
    for k, v in [("Made by", "Antonina Estes"), ("Made in", "Asteros"), ("Maker's faction", "The Shattered Empire")]:
        d.text((x, y), k, font=font(30), fill=MUTED)
        d.text((vx, y), v, font=font(30, "semibold"), fill=TEXT)
        y += 42
    y = label(d, accent, x + 2, y + 22, "Traits")
    for source, trait in [("The Shattered Empire (Blade)", "+12% attack speed"),
                          ("The Tona Coalition (Blade)", "+11% damage")]:
        d.text((x, y), source, font=font(30), fill=TEXT)
        d.text((vx + 120, y), trait, font=font(30, "bold"), fill=GOOD)
        y += 42
    d.text((x, y + 24), "Trait slots used: 2 of 4. Better quality holds more traits.", font=font(26), fill=MUTED)
    save(im, "traits.png")


def masters():
    """A master craftsman: the trait as the game shows it, and where masters turn up."""
    h = 540
    im = card_map(W, h, [(170, 270, EMPIRE)])
    accent = EMPIRE[2]
    medallion(im, 170, 250, 120, EMPIRE[3], sprite("PassionMajor"), size=112, badge=("Empire", FACTIONS["empire"][2]))
    d = ImageDraw.Draw(im)
    centred(d, 170, 400, "Antonina Estes", font(28, "semibold"), TEXT)
    centred(d, 170, 440, "THE SHATTERED EMPIRE", font(20, "semibold"), accent)
    x = 350
    title(d, x, 40, "Master craftsman", 44)
    y = label(d, accent, x + 2, 104, "Trait")
    for line in ["Antonina is a master of her people's craft. Gear", "from her faction's workshops carries her name."]:
        d.text((x, y), line, font=font(30), fill=TEXT)
        y += 42
    y = label(d, accent, x + 2, y + 22, "Where you meet them")
    for line in ["In their faction's raids and trade caravans",
                 "As a rare wanderer who asks to join your colony",
                 "Replaced about a year after one is lost"]:
        d.text((x, y), "•  " + line, font=font(30), fill=TEXT)
        y += 42
    save(im, "masters.png")


def license():
    """Three ways to learn a faction's speciality."""
    h = 600
    cols = [("Capture", sprite("Prisoner"), SEAL_RED, ["Set a captured master", "to learn speciality"]),
            ("Trade", sprite(ITEM_TEX / "MakersMark_License.png"), SHOIN, ["Buy a craft license, or", "win one in a quest"]),
            ("Hire", sprite("Trade"), TRIBE, ["Hire a master, or take in", "a wandering one"])]
    xs = [W // 6, W // 2, W * 5 // 6]
    im = card_map(W, h, [(x, 300, c[2]) for x, c in zip(xs, cols)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 40, "LEARN THEIR CRAFT", 46, anchor="ma")
    for x, (name, art, colours, lines) in zip(xs, cols):
        medallion(im, x, 245, 100, colours[3], art)
        d = ImageDraw.Draw(im)
        centred(d, x, 370, name.upper(), ImageFont.truetype(TITLE_FONT, 40), TEXT)
        y = 432
        for line in lines:
            centred(d, x, y, line, font(26), TEXT)
            y += 36
    save(im, "license.png")


def reforge():
    """Reforging: a Tona Coalition seal adds their Blade trait to a longsword at the smithy."""
    h = 550
    im = card_map(W, h, [(230, 260, EMPIRE), (W - 230, 260, TONA)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 36, "REFORGE", 46, anchor="ma")
    medallion(im, 230, 250, 110, EMPIRE[3], sprite("Longsword"), badge=("Empire", FACTIONS["empire"][2]))
    medallion(im, W // 2, 250, 84, TONA[3], sprite(ITEM_TEX / "MakersMark_Seal.png"), badge=("TownRough", FACTIONS["tona"][2]))
    medallion(im, W - 230, 250, 110, EMPIRE[3], sprite("Longsword"), badge=("Empire", FACTIONS["empire"][2]))
    d = ImageDraw.Draw(im)
    for x in (W // 2 - 150, W // 2 + 110):
        d.polygon([(x, 236), (x + 40, 250), (x, 264)], fill=MUTED)
    centred(d, 230, 384, "Steel longsword (good)", font(26, "semibold"), TEXT)
    centred(d, 230, 422, "+12% attack speed", font(26, "bold"), GOOD)
    centred(d, 230, 456, "1 of 2 trait slots", font(24), MUTED)
    centred(d, W // 2, 362, "Tona Coalition seal", font(26, "semibold"), TEXT)
    centred(d, W // 2, 398, "+ materials and work", font(24), MUTED)
    centred(d, W - 230, 384, "Steel longsword (good)", font(26, "semibold"), TEXT)
    centred(d, W - 230, 422, "+12% attack speed", font(26, "bold"), GOOD)
    centred(d, W - 230, 456, "+11% damage", font(26, "bold"), GOOD)
    centred(d, W - 230, 490, "2 of 2 trait slots", font(24), MUTED)
    save(im, "reforge.png")


COLONY = ((60, 120, 112), (14, 34, 32), (140, 220, 200), (100, 168, 156))


def tick(d, x, y, size, fill):
    """A check mark drawn as lines, since Segoe UI has no tick glyph."""
    d.line([(x, y + size * 0.55), (x + size * 0.38, y + size * 0.9), (x + size, y + size * 0.1)], fill=fill,
           width=max(3, size // 6), joint="curve")


def founding():
    """The founding quest: pick a craft and a candidate, meet three goals, host a judge, found the colony's craft."""
    h, cy, r = 640, 232, 86
    xs = [W * (2 * i + 1) // 8 for i in range(4)]
    # A new quest arrives as a PositiveEvent letter, which the game tints this blue.
    steps = [("Choose", sprite("LetterUnopened", (120, 176, 216)), COLONY),
             ("Prove", sprite("Longsword"), COLONY),
             ("Host", sprite("Empire", EMPIRE[2]), EMPIRE),
             ("Found", sprite("Longsword"), COLONY)]
    im = card_map(W, h, [(x, cy + 40, c) for x, (_, _, c) in zip(xs, steps)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 36, "FOUND YOUR OWN SPECIALITY", 46, anchor="ma")
    for i, (x, (name, art, colours)) in enumerate(zip(xs, steps)):
        badge = ("DefaultSettlement", COLONY[2]) if name == "Found" else None
        medallion(im, x, cy, r, colours[3], art, badge=badge, size=104 if name == "Choose" else None)
    d = ImageDraw.Draw(im)
    for x in xs[:-1]:
        ax = x + W // 8 - 14
        d.polygon([(ax, cy - 14), (ax + 28, cy), (ax, cy + 14)], fill=MUTED)
    for x, (name, _, _) in zip(xs, steps):
        title(d, x, cy + r + 30, name.upper(), 38, anchor="ma")
    body, y0 = font(24), cy + r + 92

    def lines(x, rows, fill=TEXT, y=y0):
        for row in rows:
            centred(d, x, y, row, body, fill)
            y += 34
        return y

    lines(xs[0], ["A quest from day one:", "pick a craft and the", "colonist to master it"])
    goals = ["Crafting 14", "12 excellent blades", "1 masterwork blade"]
    gx = xs[1] - (max(d.textlength(g, font=body) for g in goals) + 32) / 2
    for i, goal in enumerate(goals):
        tick(d, gx, y0 + i * 34 + 6, 18, GOOD)
        d.text((gx + 32, y0 + i * 34), goal, font=body, fill=TEXT)
    lines(xs[2], ["A judge visits to", "inspect the work.", "Keep them safe."])
    centred(d, xs[3], y0 - 4, "+12% damage", font(28, "bold"), GOOD)
    lines(xs[3], ["Your masters craft", "with the colony's mark"], y=y0 + 38)
    save(im, "founding.png")


ANCIENT = ((96, 84, 140), (26, 22, 44), (200, 184, 246), (146, 130, 196))


def lost():
    """A lost tradition: four fragments from a terminal, two ancient sites and a settlement, studied at a bench. The
    Ironclad Protocol is the spec's example name; its stat and effect are picked from the spec's candidates."""
    h, cy, r = 780, 220, 80
    xs = [W * (2 * i + 1) // 8 for i in range(4)]
    steps = [("Find", sprite("AncientTerminal_south"), ANCIENT, ["Hack an ancient terminal", "or open an ancient danger"]),
             ("Search", sprite("AncientComplex"), ANCIENT, ["The quest leads to two", "guarded ancient sites"]),
             ("Reclaim", sprite("TownRough", TONA[2]), TONA, ["A settlement holds the", "last piece: raid or trade"]),
             ("Study", sprite(FRAGMENT), ANCIENT, ["A researcher pieces", "the fragments together"])]
    im = card_map(W, h, [(x, cy + 40, s[2]) for x, s in zip(xs, steps)] + [(W // 2, 640, ANCIENT)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 36, "RECOVER A LOST TRADITION", 46, anchor="ma")
    for x, (name, art, colours, _) in zip(xs, steps):
        medallion(im, x, cy, r, colours[3], art)
    d = ImageDraw.Draw(im)
    for x in xs[:-1]:
        ax = x + W // 8 - 14
        d.polygon([(ax, cy - 14), (ax + 28, cy), (ax, cy + 14)], fill=MUTED)
    body = font(24)
    for i, (x, (name, _, colours, rows)) in enumerate(zip(xs, steps)):
        title(d, x, cy + r + 26, name.upper(), 38, anchor="ma")
        y = cy + r + 80
        for row in rows:
            centred(d, x, y, row, body, TEXT)
            y += 34
        if i < 3:
            tag = ["FRAGMENT 1 OF 4", "FRAGMENTS 2 AND 3", "FRAGMENT 4 OF 4"][i]
            centred(d, x, y + 6, tag, font(20, "semibold"), ANCIENT[2])

    # The reward: one named tradition, as its info card would sum it up.
    top = 520
    panel = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(panel).rounded_rectangle((150, top, W - 150, top + 220), radius=28, fill=(8, 8, 14, 170),
                                            outline=ANCIENT[3] + (200,), width=3)
    im.alpha_composite(panel)
    medallion(im, 280, top + 110, 82, ANCIENT[3], sprite("PlateArmor"), badge=("AncientRelic", ANCIENT[2]))
    d = ImageDraw.Draw(im)
    x = 410
    title(d, x, top + 30, "The Ironclad Protocol", 40)
    label(d, ANCIENT[2], x + 2, top + 86, "Armour  ·  one per world")
    d.text((x, top + 124), "+22% sharp armour", font=font(30, "bold"), fill=GOOD)
    d.text((x + 330, top + 124), "Slower wear", font=font(30, "bold"), fill=GOOD)
    d.text((x, top + 170), "Stronger than any faction's craft, on gear of any era.", font=font(24), fill=MUTED)
    save(im, "lost-tradition.png")


def lost_reach():
    """A follow-up to lost(): the recovered tradition is knowledge, not one item. Masters reforge it onto any piece in
    its category, of any era, for one ancient relic part each; crafting never adds it on its own."""
    h, cy = 640, 250
    gear = [("Medieval", "Plate armour", "PlateArmor"), ("Industrial", "Flak jacket", "FlakJacket"),
            ("Spacer", "Marine armour", "PowerArmor")]
    xs = [600, 850, 1100]
    im = card_map(W, h, [(190, cy + 40, ANCIENT)] + [(x, cy + 40, ANCIENT) for x in xs])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 36, "A TRADITION, NOT A SINGLE ITEM", 46, anchor="ma")
    medallion(im, 190, cy, 104, ANCIENT[3], sprite(FRAGMENT), badge=("AncientRelic", ANCIENT[2]))
    for x, (_, _, art) in zip(xs, gear):
        medallion(im, x, cy, 84, ANCIENT[3], sprite(art), badge=("AncientRelic", ANCIENT[2]))
    medallion(im, 405, cy + 70, 40, ANCIENT[3], sprite(RELIC_PART))
    d = ImageDraw.Draw(im)
    centred(d, 405, cy + 122, "1 RELIC PART", font(20, "semibold"), ANCIENT[2])
    centred(d, 190, cy + 128, "The Ironclad Protocol", font(26, "semibold"), TEXT)
    centred(d, 190, cy + 164, "KNOWN BY YOUR COLONY", font(20, "semibold"), ANCIENT[2])
    d.polygon([(372, cy - 20), (412, cy), (372, cy + 20)], fill=MUTED)
    for x, (era, name, _) in zip(xs, gear):
        centred(d, x, cy + 108, era.upper(), font(20, "semibold"), ANCIENT[2])
        centred(d, x, cy + 138, name, font(26, "semibold"), TEXT)
        centred(d, x, cy + 174, "+22% sharp armour", font(24, "bold"), GOOD)
    y = 500
    for line in ["Your masters reforge it onto armour of any era, for one ancient relic part each.",
                 "You choose every piece that carries it."]:
        centred(d, W // 2, y, line, font(28), TEXT)
        y += 44
    save(im, "lost-tradition-reach.png")


# --------------------------------------------------------------------------------------------------------------------
# The lost tradition roster panels: Ancient, Runic, Void and Archotech

DEFS = ROOT / "1.7" / "Defs" / "LostTraditions"
LOST_FILES = {
    "ancient": DEFS / "LostTraditionDefs.xml",
    "archotech": DEFS / "ArchotechTraditionDefs.xml",
    "runic": ROOT / "1.7" / "Ideology" / "Defs" / "LostTraditions" / "RunicTraditionDefs.xml",
    "void": ROOT / "1.7" / "Anomaly" / "Defs" / "LostTraditions" / "VoidTraditionDefs.xml",
}
# How many deeds take a Runic tag from its start to its cap when the def does not say (Source/RunicGrowth.cs).
DEED_DEFAULT = {"Kills": 50, "LongRangeKills": 30, "DaysWorn": 60, "HitsAbsorbed": 100}
WEAPONS = {"Blade", "Blunt", "Bow", "Pistol", "Rifle", "Shotgun", "Heavy"}


def lost_defs(flavour):
    """The shipped lost tradition defs of one flavour, by defName: name, category, trait, size range and the rest."""
    from xml.etree import ElementTree as ET
    bonuses = {b.findtext("defName"): b.findtext("label") for b in ET.parse(ROOT / "Defs" / "CraftBonusDefs.xml").getroot()}
    out = {}
    for e in ET.parse(LOST_FILES[flavour]).getroot():
        if not e.tag.endswith("LostTraditionDef"):
            continue
        g = lambda tag, e=e: e.findtext(tag)
        deed = g("deed") or ("Kills" if g("category") in WEAPONS else "DaysWorn")
        out[g("defName")] = dict(
            name=g("label"), category=g("category"), trait=bonuses[g("bonus")], effect=g("lostEffect"),
            low=g("minPercent") or g("startPercent"), high=g("maxPercent") or g("capPercent"), deed=deed,
            deeds=int(g("deedCount") or DEED_DEFAULT[deed]), fragments=g("fragments"), panic=g("panicChance"))
    return out


def size_range(d, sign="+"):
    return f"{sign}{d['low']}-{d['high']}%" if d["low"] != d["high"] else f"{sign}{d['low']}%"


def wrap(d, text, f, width):
    lines, line = [], ""
    for word in text.split():
        if line and d.textlength(line + " " + word, font=f) > width:
            lines.append(line)
            line = word
        else:
            line = (line + " " + word).strip()
    return lines + [line]


def paragraph(d, x, y, text, f, fill, width, gap=6):
    """Wrapped text from (x, y); returns the y below it."""
    for line in wrap(d, text, f, width):
        d.text((x, y), line, font=f, fill=fill)
        y += f.size + gap
    return y


def sheet(im, box, colours):
    """A dark rounded card behind one tradition, so its text holds against the map."""
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).rounded_rectangle(box, radius=24, fill=(8, 8, 14, 176), outline=colours[3] + (200,), width=3)
    im.alpha_composite(layer)


def tradition_card(im, x, y, w, h, colours, art, kicker, name, trait, effect, badge=None):
    """A tradition as its info card would sum it up: category, name, trait and effect beside the gear."""
    sheet(im, (x, y, x + w, y + h), colours)
    medallion(im, x + 76, y + h // 2, 52, colours[3], art, badge=badge)
    d = ImageDraw.Draw(im)
    tx, width = x + 150, w - 150 - 22
    d.text((tx, y + 16), kicker.upper(), font=font(20, "semibold"), fill=colours[2])
    d.text((tx, y + 44), name, font=font(28, "semibold"), fill=TEXT)
    d.text((tx, y + 84), trait, font=font(26, "bold"), fill=GOOD)
    end = paragraph(d, tx, y + 120, effect, font(24), MUTED, width, gap=4)
    assert end <= y + h + 4, f"{name}: text runs past the card ({end} > {y + h})"
    assert d.textlength(name, font=font(28, "semibold")) <= width, f"{name}: name too wide"


def roster(colours, title_text, subtitle, cards, card_h=184, top=118, extra=0):
    """Two columns of tradition cards under a title and a one-line subtitle. Each card is (art, kicker, name, trait,
    effect, badge). The first half of the list fills the left column. Returns the image and the y below the cards."""
    cw, gap = 580, 32
    rows = (len(cards) + 1) // 2
    bottom = top + 30 + rows * (card_h + 16)
    h = bottom + 70 + extra
    im = card_map(W, h, [(W // 4, h // 2, colours), (W * 3 // 4, h // 2, colours)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 30, title_text, 46, anchor="ma")
    centred(d, W // 2, 90, subtitle, font(26), TEXT)
    for i, card in enumerate(cards):
        col, row = divmod(i, rows)
        art, kicker, name, trait, effect, badge = card
        tradition_card(im, 40 + col * (cw + gap), top + 30 + row * (card_h + 16), cw, card_h, colours, art, kicker, name,
                       trait, effect, badge)
    return im, bottom


def lost_ancient():
    """The rewards: eight Ancient traditions, one for each gear category. Effect lines are the English Keyed values."""
    defs = lost_defs("ancient")
    pick = [("MakersMark_Lost_IroncladProtocol", "PlateArmor", "Slower wear: -30% damage taken and deterioration"),
            ("MakersMark_Lost_LastFoundryEdge", "Longsword", "Bleeding wounds: +50% bleeding"),
            ("MakersMark_Lost_HullBreakerCadence", "Mace", "EMP on hit: 2 s stun on hit"),
            ("MakersMark_Lost_WindwrightDraw", "BowRecurve", "Hunted animals rarely turn on you: rare revenge on a hit"),
            ("MakersMark_Lost_InterrogatorsLoad", "Revolver", "Wounds hurt more: +50% pain from wounds"),
            ("MakersMark_Lost_OverwatchGeometry", "BoltActionRifle", "Ignores cover: cover doesn't spoil the aim"),
            ("MakersMark_Lost_FalloutWardensHood", "AdvancedHelmet", "Gas immunity: immune to toxic gas and fallout"),
            ("MakersMark_Lost_PortersFrame", "SmokepopPack", "More carrying: +50% carrying")]
    cards = []
    for key, art, effect in pick:
        t = defs[key]
        cards.append((sprite(art), t["category"], t["name"], f"{size_range(t)} {t['trait']}", effect,
                      ("AncientRelic", ANCIENT[2])))
    im, bottom = roster(ANCIENT, "WHAT THERE IS TO FIND",
                f"{len(defs)} Ancient traditions, and a world draws two to four. Eight of them:", cards)
    d = ImageDraw.Draw(im)
    centred(d, W // 2, bottom + 8, "Each tradition's trait size is rolled once per world, within the range shown.", font(24), MUTED)
    save(im, "lost-traditions-ancient.png")


RUNIC = ((96, 104, 62), (28, 30, 18), (222, 212, 150), (152, 146, 96))
VOID = ((98, 54, 96), (30, 14, 32), (232, 156, 220), (166, 104, 156))
ARCHOTECH = ((46, 112, 128), (12, 32, 40), (132, 226, 236), (88, 168, 182))
TOLL = (238, 150, 130)  # the cost side of a Void effect, against GOOD for the benefit


def lost_runic():
    """Runic traditions: a Vow-Steel longsword grows from fresh to awakened and named, then the six traditions and what
    each counts. Numbers come from the defs and the English growth lines; "Oathbreaker" is one of the names
    MakersMark_RunicName can roll (Oath + breaker)."""
    defs = lost_defs("runic")
    vow = defs["MakersMark_Runic_VowSteel"]
    lo, hi, n = int(vow["low"]), int(vow["high"]), vow["deeds"]
    r, cy, cw, ch, top = 80, 238, 580, 118, 590
    h = top + 3 * (ch + 14) + 150
    xs = [W * (2 * i + 1) // 6 for i in range(3)]
    im = card_map(W, h, [(x, cy + 40, RUNIC) for x in xs] + [(W // 4, h - 300, RUNIC), (W * 3 // 4, h - 300, RUNIC)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 30, "RUNIC TRADITIONS", 46, anchor="ma")
    centred(d, W // 2, 90, "Needs Ideology. The trait grows with what the item goes through.", font(26), TEXT)
    stages = [("Fresh", f"+{lo}% damage", f"0 / {n} kills", "Vow-Steel (steel longsword)"),
              ("Growing", f"+{(lo + hi) // 2}% damage", f"{n // 2} / {n} kills", "Vow-Steel (steel longsword)"),
              ("Awakened", f"+{hi}% damage", "fully awakened", "Oathbreaker (steel longsword)")]
    for i, (x, (name, trait, progress, item)) in enumerate(zip(xs, stages)):
        medallion(im, x, cy, r, RUNIC[3], sprite("Longsword"))
        d = ImageDraw.Draw(im)
        title(d, x, cy + r + 24, name.upper(), 36, anchor="ma")
        centred(d, x, cy + r + 76, trait, font(28, "bold"), GOOD)
        centred(d, x, cy + r + 114, progress, font(24), MUTED)
        centred(d, x, cy + r + 148, item, font(24, "semibold"), TEXT)
    for x in xs[:-1]:
        ax = x + W // 6 - 14
        d.polygon([(ax, cy - 14), (ax + 28, cy), (ax, cy + 14)], fill=MUTED)
    centred(d, W // 2, 520, "A fully awakened item earns a name. The name changes no numbers.", font(26), TEXT)
    for i, t in enumerate(defs.values()):
        col, row = divmod(i, 3)
        x, y = 40 + col * (cw + 32), top + row * (ch + 14)
        sheet(im, (x, y, x + cw, y + ch), RUNIC)
        d = ImageDraw.Draw(im)
        d.text((x + 24, y + 12), t["name"], font=font(28, "semibold"), fill=TEXT)
        d.text((x + 24, y + 50), f"{t['category']}: +{t['low']}% to +{t['high']}% {t['trait']}", font=font(24, "bold"), fill=GOOD)
        what = {"Kills": "kills", "LongRangeKills": "long-range kills", "DaysWorn": "days worn",
                "HitsAbsorbed": "hits absorbed"}[t["deed"]]
        d.text((x + 24, y + 82), f"Fully grown after {t['deeds']} {what}", font=font(24), fill=MUTED)
    y = top + 3 * (ch + 14) + 8
    d.text((60, y), "FIRST STONE", font=font(20, "semibold"), fill=RUNIC[2])
    paragraph(d, 60, y + 28, "From an ancient danger or a relic hunt.", font(24), TEXT, 520)
    d.text((W // 2 + 20, y), "REFORGING", font=font(20, "semibold"), fill=RUNIC[2])
    paragraph(d, W // 2 + 20, y + 28, "Uses one ancient relic part.", font(24), TEXT, 520)
    save(im.crop((0, 0, W, y + 80)), "lost-traditions-runic.png")


def lost_void():
    """Void traditions: each effect beside its fixed toll. Effect and toll lines are the English Keyed values, with the
    numbers from the defs and Source/LostEffects.cs."""
    defs = lost_defs("void")
    hunger = "must be fed a kill; -3 mood while hungry"
    pull = "-5 mood for 3 days if lost once attached"
    rows = [("Lifedrain", "heals 20% of damage dealt", "Otherworldly hunger", hunger,
             ["MakersMark_Void_HungeringEdge", "MakersMark_Void_HollowChoirMaul"], "Longsword"),
            ("Agony", "up to +30% pain on hit", "Unease", "-3 mood while equipped",
             ["MakersMark_Void_WhisperingSidearm", "MakersMark_Void_WeepingSight"], "Revolver"),
            ("Marked", "target takes +15% damage for 5 s", "Otherworldly hunger", hunger,
             ["MakersMark_Void_AugurScattergun"], "Shotgun"),
            ("Regrowth", "wounds heal 200% faster", "Pull", pull,
             ["MakersMark_Void_VeinworkPlate", "MakersMark_Void_ClosingHandRobe"], "PlateArmor"),
            ("Unblinking", "unmasks hostile unseen within 12 cells", "Unease", "-3 mood while equipped",
             ["MakersMark_Void_UnlidCowl"], "AdvancedHelmet"),
            ("Shroud", "darkness never works against the wearer", "Pull", pull,
             ["MakersMark_Void_BlindwalkerHarness"], "SmokepopPack")]
    cw, ch, top = 580, 292, 124
    h = top + 3 * (ch + 16) + 120
    im = card_map(W, h, [(W // 4, h // 2, VOID), (W * 3 // 4, h // 2, VOID)])
    d = ImageDraw.Draw(im)
    title(d, W // 2, 30, "VOID TRADITIONS", 46, anchor="ma")
    centred(d, W // 2, 90, "Every effect comes with a toll. It never grows worse and sends no alert.", font(26), TEXT)
    for i, (effect, value, toll, cost, keys, art) in enumerate(rows):
        col, row = i % 2, i // 2
        x, y = 40 + col * (cw + 32), top + row * (ch + 16)
        sheet(im, (x, y, x + cw, y + ch), VOID)
        medallion(im, x + 70, y + 70, 46, VOID[3], sprite(art))
        d = ImageDraw.Draw(im)
        tx, width = x + 140, cw - 140 - 20
        d.text((tx, y + 14), effect.upper(), font=font(20, "semibold"), fill=VOID[2])
        end = paragraph(d, tx, y + 40, value, font(26, "bold"), GOOD, width, gap=4)
        d.text((tx, end + 8), "TOLL: " + toll.upper(), font=font(20, "semibold"), fill=TOLL)
        end = paragraph(d, tx, end + 34, cost, font(24, "bold"), TOLL, width, gap=4)
        end = max(end, y + 150) + 4
        for key in keys:
            t = defs[key]
            d.text((x + 24, end), t["name"], font=font(24, "semibold"), fill=TEXT)
            d.text((x + 24, end + 30), f"{t['category']}: {size_range(t)} {t['trait']}", font=font(22), fill=MUTED)
            end += 62
        assert end <= y + ch + 8, f"{effect}: text runs past the card ({end} > {y + ch})"
    y = top + 3 * (ch + 16) + 8
    d.text((60, y), "NEEDS ANOMALY", font=font(20, "semibold"), fill=VOID[2])
    paragraph(d, 60, y + 28, "With its content enabled. The first shard turns up while you study an anomaly.", font(24), TEXT, 540)
    d.text((W // 2 + 20, y), "REFORGING", font=font(20, "semibold"), fill=VOID[2])
    paragraph(d, W // 2 + 20, y + 28, "Uses up one anomaly shard.", font(24), TEXT, 520)
    save(im.crop((0, 0, W, y + 100)), "lost-traditions-void.png")


def lost_archotech():
    """Archotech traditions: psychic effects on weapons and apparel. Effect lines are the English Keyed values, with
    the numbers from the defs."""
    defs = lost_defs("archotech")
    weapons = [("MakersMark_Archotech_HaloedMarksman", "BoltActionRifle", "Psychic daze: 15% chance to daze on hit"),
               ("MakersMark_Archotech_DreadMonoedge", "Longsword", None),
               ("MakersMark_Archotech_HushedSidearm", "Revolver", None),
               ("MakersMark_Archotech_MindseekerRifle", "AssaultRifle",
                "Mindsight: cover, weather and smoke don't spoil the aim at a mind")]
    apparel = [("MakersMark_Archotech_ResonantCirclet", "AdvancedHelmet", "Psychic attunement: +25% psychic sensitivity"),
               ("MakersMark_Archotech_StillwaterCrown", "SimpleHelmet", "Calm mind: takes more to break"),
               ("MakersMark_Archotech_WardedCarapace", "ReconArmor", "Psychic ward: shrugs off drones and dazes"),
               ("MakersMark_Archotech_LullwalkerHarness", "ShieldBelt", "Soothe aura: calms colonists nearby")]
    cards = []
    for key, art, effect in weapons + apparel:
        t = defs[key]
        if effect is None:
            effect = f"Psychic panic: {round(float(t['panic']) * 100)}% chance to panic on hit"
        cards.append((sprite(art), t["category"], t["name"], f"{size_range(t)} {t['trait']}", effect, None))
    im, bottom = roster(ARCHOTECH, "ARCHOTECH TRADITIONS",
                        f"Psychic effects, no DLC. A world draws one of the {len(defs)}: weapons left, apparel right.", cards,
                        extra=190)
    d = ImageDraw.Draw(im)
    centred(d, W // 2, bottom + 8, "Mechanoids and pawns deaf to the psychic are immune to the daze and the panic.",
            font(24), MUTED)
    y = bottom + 66
    for x, yy, head, text in [(60, y, "FIRST RECORD", "Destroy an archotech device on your home map."),
                              (W // 2 + 20, y, "GUARDS", "Mechanoids guard the later sites. The one before the last holds a persona core."),
                              (60, y + 96, "REFORGING", "Uses up one persona core.")]:
        d.text((x, yy), head, font=font(20, "semibold"), fill=ARCHOTECH[2])
        paragraph(d, x, yy + 26, text, font(24), TEXT, 540)
    save(im, "lost-traditions-archotech.png")


def preview():
    """About/Preview.png: the title over three factions and their crafts, at RimWorld's 16:9 preview size."""
    pw, ph, cy = 1280, 720, 385
    keys = ["tribe", "shoin", "empire"]
    xs, lights = columns(pw, ph, keys, cy)
    xs = [215, pw // 2, pw - 215]
    lights = [(x, ly, c) for x, (_, ly, c) in zip(xs, lights)]
    im = faction_map(pw, ph, lights)
    d = ImageDraw.Draw(im)
    size = 124
    while d.textlength("MAKER'S MARK", font=ImageFont.truetype(TITLE_FONT, size)) > pw - 260:
        size -= 2
    title(d, pw // 2, 40, "MAKER'S MARK", size, anchor="ma")
    centred(d, pw // 2, 54 + size, "E V E R Y   F A C T I O N   H A S   I T S   C R A F T", font(28, "semibold"),
            (226, 220, 210))
    for x, k in zip(xs, keys):
        faction_column(im, k, x, cy, 126, name_size=34)
    path = ROOT / "About" / "Preview.png"
    im.convert("RGB").save(path, optimize=True)
    print(path)


if __name__ == "__main__":
    PANELS = {"lost-ancient": lost_ancient, "lost-runic": lost_runic,
              "lost-void": lost_void, "lost-archotech": lost_archotech}
    if sys.argv[1:] == ["preview"]:
        preview()
    elif sys.argv[1:] and sys.argv[1] in PANELS:
        PANELS[sys.argv[1]]()  # one panel, by name, to re-render only it
    else:
        speciality(); traits(); masters(); license(); reforge(); founding(); lost(); lost_reach()
        for panel in PANELS.values():
            panel()
