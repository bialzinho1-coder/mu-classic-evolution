"""Decisão #121: texturas próprias de Lorencia, geradas por código (nada do jogo original).

Cada textura é um padrão claro e sem emenda (repete nas bordas), quase neutro: o cliente
multiplica pela cor do material do cenário e aplica em projeção triplanar no mundo, então o
cenário não precisa de UV. Uso: python Tools/Textures/make_textures.py
"""
import os
import numpy as np
from PIL import Image

N = 512
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Client", "Assets", "Textures", "Lorencia")
rng = np.random.default_rng(121)


def noise(beta=2.0, size=N):
    """Ruído periódico 1/f^beta (FFT), normalizado em 0..1."""
    white = rng.standard_normal((size, size))
    f = np.fft.fftfreq(size)
    fx, fy = np.meshgrid(f, f)
    r = np.sqrt(fx ** 2 + fy ** 2)
    r[0, 0] = 1
    spec = np.fft.fft2(white) / r ** (beta / 2)
    spec[0, 0] = 0
    out = np.real(np.fft.ifft2(spec))
    return (out - out.min()) / (out.max() - out.min())


def cells(count, jitter=0.8):
    """Distâncias ao ponto mais próximo e ao segundo (Voronoi periódico) e o índice da célula."""
    g = int(np.sqrt(count))
    pts = [((i + 0.5 + (rng.random() - 0.5) * jitter) / g, (j + 0.5 + (rng.random() - 0.5) * jitter) / g)
           for i in range(g) for j in range(g)]
    y, x = np.mgrid[0:N, 0:N] / N
    d1 = np.full((N, N), 9.0); d2 = np.full((N, N), 9.0); idx = np.zeros((N, N), int)
    for k, (px, py) in enumerate(pts):
        dx = np.abs(x - px); dx = np.minimum(dx, 1 - dx)
        dy = np.abs(y - py); dy = np.minimum(dy, 1 - dy)
        d = np.sqrt(dx ** 2 + dy ** 2)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        idx = np.where(closer, k, idx)
        d1 = np.where(closer, d, d1)
    return d1, d2, idx, len(pts)


def save(name, gray, tint=(1.0, 1.0, 1.0)):
    g = np.clip(gray, 0, 1)
    rgb = np.stack([g * t for t in tint], axis=-1)
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))
    print(name, round(float(g.mean()), 2))


def grass():
    base = 0.70 + 0.30 * noise(2.2) + 0.14 * (noise(1.0) - 0.5)
    blades = noise(0.3)
    base -= 0.24 * (blades > 0.60)          # folhas mais escuras
    base += 0.14 * (blades < 0.18)          # pontas claras
    return base


def dirt():
    base = 0.80 + 0.16 * noise(2.4) + 0.08 * (noise(1.2) - 0.5)
    d1, _, idx, n = cells(400, 1.0)
    pebble = d1 < 0.009
    shade = rng.random(n)[idx]
    base = np.where(pebble, 0.62 + 0.35 * shade, base)
    return base


def cobble():
    d1, d2, idx, n = cells(64)
    edge = d2 - d1                             # 0 na junta entre pedras
    face = 0.78 + 0.20 * rng.random(n)[idx]
    bevel = np.clip(edge / 0.03, 0, 1) ** 0.6  # borda arredondada
    stone = face * (0.72 + 0.28 * bevel) + 0.10 * (noise(1.6) - 0.5)
    gap = 0.28 + 0.12 * noise(2.0)
    return np.where(edge < 0.008, gap, stone)


def blocks():
    y, x = np.mgrid[0:N, 0:N]
    rows, cols = 4, 2
    rh, cw = N // rows, N // cols
    row = y // rh
    xs = (x + (row % 2) * cw // 2) % N
    col = xs // cw
    ids = row * cols + col
    face = 0.78 + 0.2 * rng.random(rows * cols)[ids]
    ey = np.minimum(y % rh, rh - 1 - y % rh)
    ex = np.minimum(xs % cw, cw - 1 - xs % cw)
    e = np.minimum(ex, ey)
    stone = face * (0.80 + 0.20 * np.clip(e / 10, 0, 1)) + 0.14 * (noise(1.8) - 0.5)
    return np.where(e < 3, 0.40 + 0.1 * noise(2.0), stone)


def rock():
    ridged = 1 - np.abs(noise(3.2) - 0.5) * 2
    cracks = ridged > 0.965
    base = 0.72 + 0.22 * noise(2.3) + 0.08 * (noise(1.0) - 0.5)
    return np.where(cracks, base * 0.6, base)


def roof():
    y, x = np.mgrid[0:N, 0:N]
    rows, cols = 8, 8
    rh, cw = N // rows, N // cols
    row = y // rh
    xs = (x + (row % 2) * cw // 2) % N
    t = (y % rh) / rh                           # 0 no alto da telha, 1 na borda de baixo
    u = (xs % cw) / cw
    curve = np.sin(u * np.pi)                   # telha abaulada
    shade = 0.70 + 0.25 * curve - 0.25 * t ** 3
    ids = row * cols + xs // cw
    shade *= 0.88 + 0.12 * rng.random(rows * cols)[ids]
    return shade + 0.06 * (noise(1.5) - 0.5)


def wood():
    y, x = np.mgrid[0:N, 0:N]
    planks = 8
    pw = N // planks
    pid = x // pw
    grain = noise(2.0)
    stretched = np.repeat(grain[::8, :], 8, axis=0)[:N]   # veios compridos no sentido da tábua
    base = 0.74 + 0.22 * stretched + 0.10 * (rng.random(planks)[pid] - 0.5)
    seam = (x % pw) < 3
    return np.where(seam, 0.38, base)


def plaster():
    return 0.86 + 0.10 * noise(2.6) + 0.04 * (noise(0.8) - 0.5)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    save("grass", grass())
    save("dirt", dirt())
    save("cobble", cobble())
    save("blocks", blocks())
    save("rock", rock())
    save("roof", roof())
    save("wood", wood())
    save("plaster", plaster())
