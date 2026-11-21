"""Generate quiet, worn industrial textures for the console (room vibe)."""
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = r"D:/Unit/gameNTO/Assets/Models/Textures"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def fft_noise(size, blur, seed):
    """Seamless isotropic noise via filtered FFT."""
    r = np.random.default_rng(seed)
    white = r.normal(size=(size, size)).astype(np.float32)
    F = np.fft.fft2(white)
    fy = np.fft.fftfreq(size)[:, None]
    fx = np.fft.fftfreq(size)[None, :]
    filt = np.exp(-(fx ** 2 + fy ** 2) * (blur ** 2) * (size ** 2) * 0.08)
    out = np.real(np.fft.ifft2(F * filt))
    out -= out.min()
    out /= max(out.max(), 1e-6)
    return out


def finish(arr, name):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name))


def scratches(img, n, alpha, color, length):
    d = ImageDraw.Draw(img, "RGBA")
    S = img.size[0]
    for _ in range(n):
        x, y = rng.integers(0, S, 2)
        ang = rng.random() * math.tau
        ln = rng.integers(length // 3, length)
        d.line((x, y, x + math.cos(ang) * ln, y + math.sin(ang) * ln),
               fill=color + (alpha,), width=1)


def paint(name, base, grime, rust_amt, seed, S=512):
    n1 = fft_noise(S, 1.1, seed)
    n2 = fft_noise(S, 3.0, seed + 1)
    a = np.zeros((S, S, 3), np.float32)
    a[:] = base
    a *= (0.93 + 0.10 * n1[..., None])
    a += (n2[..., None] - 0.5) * 5.0

    # soft drip shadows
    drips = np.zeros((S, S), np.float32)
    for _ in range(14):
        x = rng.integers(0, S)
        w = rng.integers(3, 12)
        top = rng.integers(0, S // 2)
        ln = rng.integers(S // 3, S)
        y0, y1 = top, min(S, top + ln)
        fall = np.linspace(0.35, 0.0, y1 - y0)[:, None]
        x0, x1 = max(0, x - w), min(S, x + w)
        drips[y0:y1, x0:x1] += fall * 0.4
    a *= (1.0 - np.clip(drips, 0, 1)[..., None] * grime * 0.22)

    blot = fft_noise(S, 2.2, seed + 2)
    mask = np.clip((blot - 0.55) * 3.0, 0, 1) * grime
    a *= (1.0 - mask[..., None] * 0.18)

    rn = fft_noise(S, 0.7, seed + 3)
    rm = np.clip((rn - 0.90) * 10.0, 0, 1) * rust_amt
    rust = np.array([88, 56, 36], np.float32)
    a = a * (1 - rm[..., None]) + rust * rm[..., None]

    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")
    scratches(img, 3, 8, (20, 20, 18), 20)
    finish(np.asarray(img.convert("RGB"), np.float32), name)


paint("paint.png", np.array([62, 68, 55], np.float32), 1.0, 0.55, 11)
paint("paint_dark.png", np.array([38, 42, 34], np.float32), 1.0, 0.35, 21)

# metal
S = 512
a = np.zeros((S, S, 3), np.float32)
a[:] = (72, 74, 70)
a *= (0.92 + 0.12 * fft_noise(S, 1.2, 31)[..., None])
rn = fft_noise(S, 0.6, 32)
rm = np.clip((rn - 0.93) * 12.0, 0, 1) * 0.5
a = a * (1 - rm[..., None]) + np.array([86, 54, 34], np.float32) * rm[..., None]
img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")
scratches(img, 10, 12, (170, 168, 160), 24)
finish(np.asarray(img.convert("RGB"), np.float32), "metal.png")

# bakelite
a = np.zeros((S, S, 3), np.float32)
a[:] = (17, 17, 18)
a += (fft_noise(S, 1.0, 41)[..., None] - 0.5) * 6
img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")
scratches(img, 14, 18, (110, 110, 108), 22)
finish(np.asarray(img.convert("RGB"), np.float32), "bakelite.png")

# red paint
a = np.zeros((S, S, 3), np.float32)
a[:] = (86, 29, 24)
a *= (0.90 + 0.14 * fft_noise(S, 1.3, 51)[..., None])
img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA")
scratches(img, 16, 20, (180, 170, 155), 26)
finish(np.asarray(img.convert("RGB"), np.float32), "red.png")

# aged dial (kept for future use)
S2 = 512
img = Image.new("RGB", (S2, S2), (196, 188, 158))
arr = np.asarray(img, np.float32)
arr *= (0.90 + 0.12 * fft_noise(S2, 2.0, 61)[..., None])
img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
d = ImageDraw.Draw(img)
cx = cy = S2 / 2
R = S2 * 0.40
d.ellipse((cx - R, cy - R, cx + R, cy + R), outline=(60, 55, 45), width=5)
for i in range(41):
    ang = math.radians(225 - i * 6.75)
    r1 = R * 0.80
    r2 = R * 0.92 if i % 5 == 0 else R * 0.87
    d.line((cx + math.cos(ang) * r1, cy - math.sin(ang) * r1,
            cx + math.cos(ang) * r2, cy - math.sin(ang) * r2),
           fill=(40, 35, 28) if i % 5 == 0 else (80, 72, 58), width=4 if i % 5 == 0 else 2)
d.arc((cx - R * 0.74, cy - R * 0.74, cx + R * 0.74, cy + R * 0.74),
      start=-20, end=40, fill=(130, 38, 30), width=8)
img.filter(ImageFilter.GaussianBlur(0.6)).save(os.path.join(OUT, "dial.png"))

print("textures:", sorted(os.listdir(OUT)))
