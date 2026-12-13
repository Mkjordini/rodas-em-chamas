"""Integrate the 4 corrected chair sprites (transparent PNGs from user zip)
into src/Vladmiro/Assets/Sprites/ as 256x256 bottom-center anchored PNGs,
matching the 8 sprites already integrated by extract_user_art.py."""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'tools' / 'sprites' / 'input_corrigidos'
OUT = ROOT / 'src' / 'Vladmiro' / 'Assets' / 'Sprites'

JOBS = [
    ('Vladmiro-esportiva-5-dedos.png', 'jogador_esportiva.png'),
    ('Vladmiro-infernal-5-dedos.png', 'jogador_infernal.png'),
    ('Vladmiro-gravitacional-5-dedos.png', 'jogador_gravitacional.png'),
    ('Vladmiro-lendaria-5-dedos.png', 'jogador_lendaria.png'),
]


def trim(img: Image.Image, thr: int = 10, pad: int = 6) -> Image.Image:
    # Source PNGs carry near-invisible alpha noise at the edges; threshold it
    # out so the character fills the canvas like the earlier sprites.
    import numpy as np
    a = np.array(img.getchannel('A'))
    ys, xs = np.where(a > thr)
    if len(xs) == 0:
        return img
    l = max(0, xs.min() - pad); t = max(0, ys.min() - pad)
    r = min(img.width, xs.max() + 1 + pad); b = min(img.height, ys.max() + 1 + pad)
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
    for src_name, out_name in JOBS:
        src = SRC / src_name
        im = Image.open(src).convert('RGBA')
        done = normalize(trim(im))
        done.save(OUT / out_name)
        done.save(ROOT / 'tools' / 'sprites' / 'output' / out_name)
        done.resize((1024, 1024), Image.LANCZOS).save(
            ROOT / 'tools' / 'sprites' / 'output' / out_name.replace('.png', '_4x.png'))
        print(f'{out_name}: {im.size} -> 256x256 bbox={done.getchannel("A").getbbox()}')


if __name__ == '__main__':
    main()
