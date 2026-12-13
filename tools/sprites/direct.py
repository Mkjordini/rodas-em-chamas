from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from dataclasses import dataclass


# -----------------------------------------------------------------------------
# Palette helpers
# -----------------------------------------------------------------------------
def C(hex_color: str) -> tuple[int, int, int, int]:
    h = hex_color.lstrip('#')
    return int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255


def shade(hex_color: str, factor: float) -> tuple[int, int, int, int]:
    r, g, b, _ = C(hex_color)
    return (
        max(0, min(255, int(r * factor))),
        max(0, min(255, int(g * factor))),
        max(0, min(255, int(b * factor))),
        255,
    )


INK = C('#1B1E2A')
SKIN = C('#E3B08A')
SKIN_DARK = C('#C98A5F')
HAIR_BROWN = C('#3B2416')
WHITE = C('#FFFFFF')
BLACK = C('#0B0B10')
METAL = C('#8A93A6')
METAL_DARK = C('#3A3F4E')
METAL_LIGHT = C('#C9D2E0')


@dataclass
class Palette:
    main: str          # primary chair/bike color
    accent: str        # secondary accent
    skin: tuple = SKIN
    hair: tuple = HAIR_BROWN
    shirt: str = '#2E4A67'
    pants: str = '#232733'
    helmet: str | None = None
    glow: str | None = None


CHAIR_PALETTES = [
    Palette('#E84A3C', '#FFC94D', shirt='#2E4A67'),                    # Comum — vermelho
    Palette('#22C1DC', '#F5F5F5', shirt='#123B52', helmet='#EAF6FF'),  # Esportiva — ciano
    Palette('#3B6FE0', '#6FE3FF', shirt='#1E2A44', glow='#6FE3FF'),    # Elétrica — azul
    Palette('#6B7280', '#F59E0B', shirt='#2B2F36', helmet='#9AA3B2'),  # Blindada — cinza
    Palette('#FF6A00', '#FFD23C', shirt='#3A1510', helmet='#FF6A00', glow='#FFD23C'),  # Infernal
    Palette('#8B5CF6', '#C4B5FD', shirt='#241A3E', glow='#C4B5FD'),    # Gravitacional — roxo
    Palette('#D4AF37', '#FFF3B0', shirt='#3A2E0A', helmet='#D4AF37', glow='#FFF3B0'),  # Lendária — ouro
]

RIVAL_PALETTES = [
    Palette('#3FA34D', '#B7E4C7', shirt='#1E3A24', helmet='#3FA34D'),   # courier verde
    Palette('#F59E0B', '#3A2A10', shirt='#4A3410', helmet='#F59E0B'),   # scavenger âmbar
    Palette('#9AA3B2', '#E5E7EB', shirt='#374151', helmet='#9AA3B2'),   # gearbot prata
    Palette('#E11D63', '#FFD166', shirt='#3B1023'),                    # tandem rosa
    Palette('#7DD3FC', '#E0F2FE', shirt='#0C2B3E'),                    # phantom ciano claro
    Palette('#A78BFA', '#EDE9FE', shirt='#2E1065'),                    # specter violeta
    Palette('#DC2626', '#FECACA', shirt='#450A0A', helmet='#DC2626'),  # elite vermelho
    Palette('#374151', '#F97316', shirt='#111827', helmet='#F97316'),  # war_machine
]


# -----------------------------------------------------------------------------
# Low-level drawing on a 48x48 canvas (side view, facing right).
# Anchor: ground at y=44, big rear wheel center ~(15,35) r=9, front wheel ~(36,38) r=6.
# -----------------------------------------------------------------------------
def new_canvas(size: int = 48) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def fill(d, x, y, w, h, color):
    if isinstance(color, str):
        color = C(color)
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=color)


def wheel(d, cx, cy, r, accent, dark=False):
    """Spoked wheel with tire, rim and hub."""
    tire = C('#15161C')
    rim = C(accent) if isinstance(accent, str) else accent
    # tire disc
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=tire)
    # inner dark hole
    ir = max(2, r - 3)
    d.ellipse([cx - ir, cy - ir, cx + ir, cy + ir], fill=C('#232733'))
    # spokes
    for dx, dy in [(0, -1), (0, 1), (-1, 0), (1, 0)]:
        d.line([cx, cy, cx + dx * (ir - 1), cy + dy * (ir - 1)], fill=rim, width=1)
    # hub
    d.ellipse([cx - 2, cy - 2, cx + 2, cy + 2], fill=rim)


def person(d, pal: Palette, cx=22, helmet=True, cap=None):
    """Seated rider: head, torso (leaning forward), arms to handles, legs to pedals."""
    skin = pal.skin
    shirt = C(pal.shirt)
    shirt_d = shade(pal.shirt, 0.72)
    pants = C(pal.pants)
    hair = pal.hair

    # --- legs (thigh up-forward, shin down to pedal) ---
    fill(d, cx - 2, 28, 7, 4, pants)          # thigh
    fill(d, cx + 3, 31, 3, 7, pants)          # shin
    fill(d, cx + 5, 37, 6, 3, BLACK)          # shoe
    # rear leg hint
    fill(d, cx - 5, 30, 5, 3, shade(pal.pants, 0.8))

    # --- torso (jacket), leaning forward ---
    fill(d, cx - 5, 19, 11, 10, shirt)
    fill(d, cx - 5, 19, 11, 3, shirt_d)        # shoulder shade top
    fill(d, cx + 4, 22, 3, 6, shirt_d)         # side shade
    fill(d, cx - 2, 21, 4, 6, C(pal.accent))   # chest stripe / jersey panel

    # --- arms: upper arm down-forward, forearm to handlebar ---
    fill(d, cx + 2, 21, 8, 3, shirt)           # upper arm
    fill(d, cx + 9, 23, 7, 3, skin)            # forearm
    fill(d, cx + 15, 22, 4, 3, skin)           # hand on grip

    # --- head ---
    hx, hy = cx + 2, 7
    fill(d, hx, hy, 10, 11, skin)              # face
    fill(d, hx, hy + 8, 10, 2, SKIN_DARK)      # jaw shade
    fill(d, hx + 7, hy + 4, 2, 2, BLACK)       # eye
    if helmet:
        hc = pal.helmet or pal.accent
        fill(d, hx - 1, hy - 3, 12, 5, hc)     # helmet shell
        fill(d, hx - 1, hy + 1, 12, 2, shade(hc, 0.75))
        fill(d, hx + 8, hy + 1, 4, 3, C('#DCEFFF'))  # visor shine
    else:
        fill(d, hx - 1, hy - 2, 12, 4, hair)   # hair top
        fill(d, hx + 9, hy + 1, 3, 5, hair)    # hair back/side
        fill(d, hx - 1, hy + 1, 2, 4, hair)


def wheelchair(d, pal: Palette, cx=20):
    """Racing wheelchair: big spoked rear wheel, frame, seat, backrest, front caster."""
    main = pal.main
    main_d = shade(main, 0.72)
    accent = pal.accent

    # backrest (tall, behind rider)
    fill(d, cx - 9, 14, 4, 13, main_d)
    fill(d, cx - 9, 14, 4, 2, main)

    # seat + frame rails
    fill(d, cx - 7, 27, 15, 3, main)           # seat base
    fill(d, cx + 5, 30, 9, 3, main_d)          # front frame to caster
    fill(d, cx - 6, 30, 3, 5, main_d)          # rear strut

    # wheels: big rear spoked + small front caster
    wheel(d, cx - 3, 36, 9, accent if isinstance(accent, str) else '#FFC94D')
    d.ellipse([cx - 3 - 9, 36 - 9, cx - 3 + 9, 36 + 9], outline=INK, width=1)
    wheel(d, cx + 14, 40, 4, accent)

    # push rim accent arc hint on big wheel
    fill(d, cx - 11, 33, 3, 3, main)

    # footplate
    fill(d, cx + 8, 35, 7, 2, METAL_DARK)


def bicycle(d, pal: Palette, cx=20, tandem=False):
    """Upright bicycle: two wheels, diamond frame, rider pedaling."""
    main = pal.main
    main_d = shade(main, 0.75)

    # wheels
    wheel(d, cx - 13, 37, 7, pal.accent)
    wheel(d, cx + 16, 37, 7, pal.accent)
    d.ellipse([cx - 13 - 7, 37 - 7, cx - 13 + 7, 37 + 7], outline=INK, width=1)
    d.ellipse([cx + 16 - 7, 37 - 7, cx + 16 + 7, 37 + 7], outline=INK, width=1)

    # frame: down tube, top tube, seat tube, chain stays
    d.line([cx - 2, 27, cx + 11, 31], fill=main, width=3)     # down tube
    d.line([cx - 3, 25, cx + 12, 25], fill=main, width=3)     # top tube
    d.line([cx - 2, 27, cx - 3, 25], fill=main_d, width=3)    # seat cluster
    d.line([cx - 2, 27, cx - 13, 37], fill=main_d, width=2)   # seat stay
    d.line([cx - 2, 30, cx - 13, 37], fill=main_d, width=2)   # chain stay
    d.line([cx + 11, 31, cx + 16, 37], fill=main_d, width=2)  # fork
    d.line([cx + 12, 25, cx + 11, 31], fill=main, width=3)    # head tube

    # seat + handlebar
    fill(d, cx - 6, 23, 8, 2, BLACK)
    d.line([cx + 12, 25, cx + 14, 21], fill=METAL_DARK, width=2)
    fill(d, cx + 11, 19, 7, 2, BLACK)          # drops hint

    # crankset
    d.ellipse([cx - 4, 28, cx + 1, 33], outline=METAL_LIGHT, width=1)
    fill(d, cx - 2, 30, 2, 2, METAL_LIGHT)

    if tandem:
        # second seat / second rider hint behind
        fill(d, cx - 12, 23, 8, 2, BLACK)
        d.line([cx - 8, 25, cx - 10, 21], fill=METAL_DARK, width=2)
        fill(d, cx - 13, 19, 7, 2, BLACK)


def add_chair_extras(d, pal: Palette, chair_idx: int, cx=20):
    """Per-chair visual signatures over the base wheelchair."""
    main, accent = pal.main, pal.accent
    if chair_idx == 0:      # Comum: plain
        pass
    elif chair_idx == 1:    # Esportiva: aero fairing + stripe
        for i in range(5):
            fill(d, cx - 10 + i, 24 - i, 3, 2, accent)
        fill(d, cx - 2, 30, 10, 1, C('#FFFFFF'))
    elif chair_idx == 2:    # Elétrica: battery pack + glow bolts
        fill(d, cx - 8, 29, 8, 5, METAL_DARK)
        fill(d, cx - 6, 30, 4, 2, pal.glow or accent)
        fill(d, cx + 6, 18, 3, 6, pal.glow or accent)   # bolt
        fill(d, cx + 4, 20, 4, 2, pal.glow or accent)
    elif chair_idx == 3:    # Blindada: armor plates
        fill(d, cx - 6, 26, 14, 3, METAL)
        fill(d, cx - 6, 29, 14, 2, METAL_DARK)
        fill(d, cx + 7, 26, 3, 8, METAL_LIGHT)
        fill(d, cx - 12, 35, 4, 4, METAL_DARK)
    elif chair_idx == 4:    # Infernal: flame decals + exhaust glow
        fill(d, cx - 9, 24, 6, 3, '#FF6A00')
        fill(d, cx - 6, 23, 4, 2, '#FFD23C')
        fill(d, cx - 12, 30, 5, 2, '#FF6A00')
        fill(d, cx + 13, 33, 4, 2, '#FFD23C')
    elif chair_idx == 5:    # Gravitacional: orbit rings
        d.ellipse([cx - 15, 20, cx + 16, 42], outline=C(pal.glow or accent), width=1)
        d.ellipse([cx - 13, 23, cx + 14, 40], outline=shade(pal.glow or accent, 0.7), width=1)
        fill(d, cx + 14, 29, 3, 3, pal.glow or accent)
        fill(d, cx - 14, 30, 3, 3, pal.glow or accent)
    elif chair_idx == 6:    # Lendária: gold crown trim + gems
        fill(d, cx - 9, 13, 4, 3, '#D4AF37')
        fill(d, cx - 8, 27, 15, 1, '#FFF3B0')
        for gx in (-6, 0, 6):
            fill(d, cx + gx, 25, 2, 2, '#6FE3FF')
        fill(d, cx + 12, 24, 3, 5, '#D4AF37')


def add_rival_extras(d, pal: Palette, variant: str):
    if variant == 'courier':
        fill(d, 8, 14, 10, 8, '#3FA34D')       # delivery backpack box
        fill(d, 10, 17, 6, 2, '#B7E4C7')
    elif variant == 'scavenger':
        fill(d, 30, 28, 8, 5, METAL_DARK)      # scrap crate on rack
        fill(d, 32, 26, 4, 3, '#F59E0B')
    elif variant == 'gearbot':
        # antenna + chest gear
        d.line([26, 4, 26, 9], fill=METAL_LIGHT, width=1)
        fill(d, 25, 3, 3, 3, '#FF5252')
        for a in range(0, 360, 60):
            import math
            gx = int(24 + 5 * math.cos(math.radians(a)))
            gy = int(23 + 5 * math.sin(math.radians(a)))
            fill(d, gx, gy, 3, 3, METAL_LIGHT)
    elif variant == 'phantom':
        # translucent tail wisps
        for i, (tx, ty) in enumerate([(6, 30), (4, 26), (8, 22)]):
            fill(d, tx, ty, 4, 3, '#7DD3FC')
    elif variant == 'specter':
        fill(d, 14, 8, 12, 3, '#A78BFA')
        fill(d, 16, 6, 8, 2, '#EDE9FE')
    elif variant == 'elite':
        fill(d, 10, 18, 12, 3, '#DC2626')      # racing stripe jersey
        fill(d, 12, 21, 8, 2, '#FFFFFF')
    elif variant == 'war_machine':
        fill(d, 16, 16, 14, 8, METAL_DARK)     # armored torso plate
        fill(d, 20, 18, 6, 3, '#F97316')
        fill(d, 6, 26, 8, 6, METAL)            # side armor


def make_player(chair_idx: int) -> Image.Image:
    pal = CHAIR_PALETTES[chair_idx]
    img, d = new_canvas()
    wheelchair(d, pal, cx=21)
    person(d, pal, cx=22, helmet=chair_idx != 0)
    add_chair_extras(d, pal, chair_idx, cx=21)
    # flame trail behind rear wheel on infernal/legendary/editable accent
    if chair_idx in (4, 6):
        fill(d, 2, 38, 8, 3, '#FF6A00')
        fill(d, 0, 39, 6, 2, '#FFD23C')
    return img


def make_rival(variant: str, pal: Palette) -> Image.Image:
    img, d = new_canvas()
    if variant == 'tandem':
        bicycle(d, pal, cx=22, tandem=True)
        person(d, pal, cx=24, helmet=False, cap=None)
        # second rider (smaller, behind)
        pal2 = Palette(pal.main, pal.accent, shirt='#5B2333', hair=C('#111111'))
        person(d, pal2, cx=12, helmet=False)
    elif variant == 'gearbot':
        bicycle(d, pal, cx=21)
        # robot rider: boxy head/torso override
        person(d, pal, cx=22, helmet=True)
        fill(d, 24, 7, 10, 11, METAL)          # metal head over face
        fill(d, 29, 11, 3, 2, '#FF5252')       # visor eye
        fill(d, 17, 19, 11, 10, METAL_DARK)    # chassis torso
    elif variant in ('phantom', 'specter'):
        bicycle(d, pal, cx=21)
        person(d, pal, cx=22, helmet=False)
        # ghostly palette wash: lighten rider
        overlay = Image.new('RGBA', img.size, (125, 211, 252, 55))
        img.alpha_composite(overlay)
        d = ImageDraw.Draw(img)
    else:
        bicycle(d, pal, cx=21)
        person(d, pal, cx=22, helmet=variant in ('courier', 'scavenger', 'elite', 'war_machine'))
    add_rival_extras(d, pal, variant)
    return img


def make_boss(boss_id: str) -> Image.Image:
    """Bosses on a 64x64 canvas (scaled up versions with extra drama)."""
    img = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if boss_id == 'boss_courier_king':
        pal = Palette('#3FA34D', '#FFD166', shirt='#14532D', helmet='#3FA34D')
        # cargo trike: two front wheels + box load
        wheel(d, 14, 46, 10, pal.accent)
        wheel(d, 40, 46, 10, pal.accent)
        wheel(d, 56, 50, 6, pal.accent)
        d.ellipse([4, 36, 24, 56], outline=INK, width=1)
        fill(d, 2, 24, 22, 14, '#3FA34D')      # big delivery box
        fill(d, 5, 28, 16, 3, '#B7E4C7')
        fill(d, 5, 33, 16, 2, '#14532D')
        d.line([24, 40, 44, 34], fill=C(pal.main), width=4)
        d.line([44, 34, 52, 30], fill=C(pal.main), width=3)
        # rider with cap + satchel
        fill(d, 28, 18, 13, 14, SKIN)
        fill(d, 38, 21, 2, 2, BLACK)
        fill(d, 26, 14, 15, 5, '#3FA34D')
        fill(d, 40, 17, 5, 2, '#FFD166')
        fill(d, 27, 32, 13, 12, C(pal.shirt))
        fill(d, 38, 34, 12, 3, SKIN)
        fill(d, 28, 44, 10, 4, C('#1E3A24'))
        fill(d, 24, 30, 8, 8, '#B45309')       # satchel
    elif boss_id == 'boss_living_gear':
        # giant living gear with a cyclist fused on top
        import math
        cx, cy, r = 32, 36, 20
        for a in range(0, 360, 30):
            gx = int(cx + (r + 4) * math.cos(math.radians(a)))
            gy = int(cy + (r + 4) * math.sin(math.radians(a)))
            d.rectangle([gx - 4, gy - 4, gx + 3, gy + 3], fill=C('#F59E0B'), outline=INK)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=C('#92400E'), outline=INK, width=2)
        d.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], fill=C('#451A03'), outline=C('#F59E0B'), width=2)
        d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=C('#FDE68A'))
        # angry eye
        fill(d, cx + 2, cy - 3, 4, 3, BLACK)
        fill(d, cx + 3, cy - 2, 2, 1, WHITE)
        # rider on top holding on
        fill(d, 30, 4, 10, 9, SKIN)
        fill(d, 34, 6, 2, 2, BLACK)
        fill(d, 29, 1, 12, 4, '#F59E0B')
        fill(d, 29, 13, 12, 8, C('#374151'))
        fill(d, 38, 15, 7, 3, SKIN)
    elif boss_id == 'boss_phantom_peloton':
        # five spectral riders in formation (stylized: lead + 4 ghosts)
        pals = ['#7DD3FC', '#A78BFA', '#F9A8D4', '#6EE7B7', '#FCD34D']
        for i, col in enumerate(pals):
            ox = i * 6
            oy = (i % 2) * 5
            # mini bike
            wheel(d, 10 + ox, 48 - oy, 6, col)
            wheel(d, 30 + ox, 48 - oy, 6, col)
            d.line([16 + ox, 40 - oy, 26 + ox, 40 - oy], fill=C(col), width=2)
            # ghost rider blob
            fill(d, 16 + ox, 24 - oy, 10, 12, col)
            fill(d, 24 + ox, 20 - oy, 8, 9, col)
            fill(d, 28 + ox, 23 - oy, 2, 2, BLACK)
            # wisp tail
            fill(d, 10 + ox, 36 - oy, 6, 4, col)
        # crown of ectoplasm
        fill(d, 26, 12, 14, 4, '#E0F2FE')
    elif boss_id == 'boss_pedal_king':
        pal = Palette('#DC2626', '#FFD166', shirt='#450A0A', helmet='#DC2626')
        # throne trike / armored chariot
        wheel(d, 16, 46, 11, pal.accent)
        wheel(d, 48, 46, 11, pal.accent)
        wheel(d, 60, 52, 6, pal.accent)
        d.ellipse([5, 35, 27, 57], outline=INK, width=1)
        fill(d, 8, 30, 24, 10, '#DC2626')      # armored hull
        fill(d, 10, 32, 20, 3, '#FECACA')
        fill(d, 12, 36, 16, 3, METAL_DARK)
        # King: crown, cape, scepter-handlebar
        fill(d, 24, 8, 12, 12, SKIN)
        fill(d, 28, 11, 2, 2, BLACK)
        # crown spikes
        for i, (cxi, ch) in enumerate([(24, 6), (28, 9), (32, 6)]):
            fill(d, cxi, 8 - ch + 4, 3, ch, '#FFD166')
        fill(d, 23, 6, 14, 3, '#D4AF37')
        fill(d, 23, 20, 14, 14, C('#7F1D1D'))  # royal robe torso
        fill(d, 27, 22, 6, 10, '#FFD166')      # gold sash
        fill(d, 18, 20, 6, 16, '#DC2626')      # cape
        fill(d, 36, 24, 10, 3, SKIN)           # arm to scepter
        d.line([48, 18, 48, 34], fill=C('#FFD166'), width=2)
        fill(d, 46, 14, 5, 5, '#FF5252')       # scepter gem
    return img


# -----------------------------------------------------------------------------
# Export
# -----------------------------------------------------------------------------
def save(img: Image.Image, path: Path):
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    # 4x preview version for easy viewing / sharing
    big = img.resize((img.width * 4, img.height * 4), Image.NEAREST)
    big.save(path.with_name(path.stem + '_4x.png'))


def contact_sheet(entries: list[tuple[str, Image.Image]], out: Path, cols=4, cell=170):
    rows = (len(entries) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * cell, rows * cell), (24, 26, 36))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype('arial.ttf', 13)
    except Exception:
        font = ImageFont.load_default()
    for i, (label, img) in enumerate(entries):
        x = (i % cols) * cell
        y = (i // cols) * cell
        # checkerboard bg
        for cy in range(0, cell - 28, 16):
            for cx in range(0, cell, 16):
                if ((cx // 16) + (cy // 16)) % 2 == 0:
                    d.rectangle([x + cx, y + cy, x + cx + 15, y + cy + 15], fill=(38, 41, 56))
        # sprite centered (nearest, scaled to fit ~120px)
        scale = max(1, 120 // max(img.width, img.height))
        spr = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
        sheet.paste(spr, (x + (cell - spr.width) // 2, y + 8), spr)
        d.text((x + 8, y + cell - 22), label, fill=(255, 255, 255), font=font)
    sheet.save(out)
    return sheet


def main():
    out_dir = Path(__file__).resolve().parent / 'output'
    out_dir.mkdir(parents=True, exist_ok=True)
    entries: list[tuple[str, Image.Image]] = []

    chair_files = ['comum', 'esportiva', 'eletrica', 'blindada', 'infernal', 'gravitacional', 'lendaria']
    chair_labels = ['Comum', 'Esportiva', 'Eletrica', 'Blindada', 'Infernal', 'Gravitacional', 'Lendaria']
    for i, name in enumerate(chair_files):
        spr = make_player(i)
        save(spr, out_dir / f'jogador_{name}.png')
        entries.append((f'Jogador — {chair_labels[i]}', spr))

    rival_defs = [
        ('courier', 'Rival — Entregador'), ('scavenger', 'Rival — Catador'),
        ('gearbot', 'Rival — Engrenagem'), ('tandem', 'Rival — Tandem'),
        ('phantom', 'Rival — Fantasma'), ('specter', 'Rival — Espectro'),
        ('elite', 'Rival — Elite'), ('war_machine', 'Rival — Maquina de Guerra'),
    ]
    for (variant, label), pal in zip(rival_defs, RIVAL_PALETTES):
        spr = make_rival(variant, pal)
        save(spr, out_dir / f'rival_{variant}.png')
        entries.append((label, spr))

    boss_defs = [
        ('boss_courier_king', 'Chefe — Entregador Supremo'),
        ('boss_living_gear', 'Chefe — Engrenagem Viva'),
        ('boss_phantom_peloton', 'Chefe — Pelotao Fantasma'),
        ('boss_pedal_king', 'Chefe — Rei do Pedal'),
    ]
    for boss_id, label in boss_defs:
        spr = make_boss(boss_id)
        save(spr, out_dir / f'{boss_id}.png')
        entries.append((label, spr))

    contact_sheet(entries, out_dir / 'folha_de_contato.png', cols=5)
    print(f'OK: {len(entries)} sprites + previews 4x em {out_dir}')
    for p in sorted(out_dir.glob('*.png')):
        print(' -', p.name)


if __name__ == '__main__':
    main()
