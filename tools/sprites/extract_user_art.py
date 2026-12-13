"""Extract the 8 user-provided characters (2 sheets of 4) into transparent PNGs.

Crops each quadrant, keys pure-black background to alpha with a soft ramp,
trims, normalizes to a 256x256 canvas (bottom-center anchored) and saves to
src/Vladmiro/Assets/Sprites/ (copied to output by the .csproj).

Quadrants (both sheets are 2x2):
  sheet1: TL=Entregador Supremo (boss), TR=Tandem robôs, BL=Pelotão Fantasma (boss), BR=Rei do Pedal (boss)
  sheet2: TL=Vladmiro Comum (jogador), TR=Blindada bruta, BL=Elétrica neon, BR=Catador
"""
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'src' / 'Vladmiro' / 'Assets' / 'Sprites'
SRC1 = Path('C:/Users/braga/AppData/Local/Temp/claude/9aa6718fc83ffc66/cd95e99b-b709-4c05-a933-93fa7c26d371/images/1.webp')
SRC2 = Path('C:/Users/braga/AppData/Local/Temp/claude/9aa6718fc83ffc66/cd95e99b-b709-4c05-a933-93fa7c26d371/images/2.webp')

JOBS = [
    (SRC1, (0.010, 0.040, 0.495, 0.480), 'boss_entregador.png'),
    (SRC1, (0.505, 0.070, 0.995, 0.450), 'rival_tandem.png'),
    (SRC1, (0.010, 0.520, 0.495, 0.965), 'boss_fantasmas.png'),
    (SRC1, (0.495, 0.500, 0.995, 0.995), 'boss_rei.png'),
    (SRC2, (0.030, 0.050, 0.475, 0.485), 'jogador_comum.png'),
    (SRC2, (0.530, 0.050, 0.965, 0.460), 'jogador_blindada.png'),
    (SRC2, (0.030, 0.520, 0.475, 0.965), 'jogador_eletrica.png'),
    (SRC2, (0.515, 0.500, 0.975, 0.975), 'rival_catador.png'),
]


def key_black(img: Image.Image) -> Image.Image:
    a = np.asarray(img.convert('RGB')).astype(np.float32)
    lum = a.max(axis=2)
    alpha = np.clip((lum - 16.0) / 38.0, 0.0, 1.0)
    out = np.zeros((img.height, img.width, 4), dtype=np.float32)
    out[..., :3] = a
    out[..., 3] = alpha * 255.0
    return Image.fromarray(out.astype('uint8'), 'RGBA')


def trim(img: Image.Image, pad: int = 6) -> Image.Image:
    bbox = img.getchannel('A').getbbox()
    if not bbox:
        return img
    l = max(0, bbox[0] - pad); t = max(0, bbox[1] - pad)
    r = min(img.width, bbox[2] + pad); b = min(img.height, bbox[3] + pad)
    return img.crop((l, t, r, b))


def normalize(img: Image.Image, size: int = 256) -> Image.Image:
    canvas = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    s = min(size / img.width, size / img.height)
    nw, nh = max(1, int(img.width * s)), max(1, int(img.height * s))
    resized = img.resize((nw, nh), Image.LANCZOS)
    canvas.paste(resized, ((size - nw) // 2, size - nh), resized)
    return canvas


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    cache: dict[Path, Image.Image] = {}
    for src, (x0, y0, x1, y1), name in JOBS:
        if src not in cache:
            cache[src] = Image.open(src).convert('RGB')
        im = cache[src]
        w, h = im.size
        crop = im.crop((int(x0 * w), int(y0 * h), int(x1 * w), int(y1 * h)))
        done = normalize(trim(key_black(crop)))
        done.save(OUT / name)
        print(f'{name}: {crop.size} -> 256x256 (trimmed {done.getchannel("A").getbbox()})')
    print(f'Done: 8 sprites in {OUT}')


if __name__ == '__main__':
    main()
