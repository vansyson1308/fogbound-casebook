"""Generate placeholder polish assets (the owner replaces the audio later).

Writes:
  UnityProject/Assets/_Fogbound/Art/Generated/ui_glow.png    radial gaslight glow (white, alpha falloff)
  UnityProject/Assets/_Fogbound/Audio/Sfx/sfx_*.wav           16-bit mono 44.1 kHz synthesized stubs

Deterministic (fixed seed) so re-running produces identical files.
Usage: python tools/make_placeholders.py
"""
from __future__ import annotations

import math
import struct
import wave
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "UnityProject" / "Assets" / "_Fogbound"
RATE = 44100
RNG = np.random.default_rng(1888)


def glow(size: int = 256) -> Image.Image:
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    c = (size - 1) / 2
    r = np.sqrt((x - c) ** 2 + (y - c) ** 2) / c
    a = np.clip(1 - r, 0, 1) ** 2.2
    rgba = np.zeros((size, size, 4), np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def env(n: int, attack: float, decay: float) -> np.ndarray:
    t = np.arange(n) / RATE
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / decay)


def lowpass(x: np.ndarray, alpha: float | np.ndarray) -> np.ndarray:
    """One-pole low-pass; alpha may vary per sample (a sweeping filter)."""
    coeff = np.broadcast_to(np.asarray(alpha, dtype=np.float64), x.shape)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += coeff[i] * (v - acc)
        y[i] = acc
    return y


def paper() -> np.ndarray:
    n = int(0.35 * RATE)
    noise = RNG.uniform(-1, 1, n)
    crackle = (RNG.uniform(0, 1, n) > 0.985) * RNG.uniform(-1, 1, n)
    x = noise - lowpass(noise, 0.15) + crackle * 0.6
    return x * env(n, 0.02, 0.12) * 0.5


def card() -> np.ndarray:
    n = int(0.28 * RATE)
    noise = RNG.uniform(-1, 1, n)
    t = np.arange(n) / n
    x = noise - lowpass(noise, 0.05 + 0.4 * t)
    return x * np.sin(np.pi * t) ** 1.5 * 0.45


def stamp() -> np.ndarray:
    n = int(0.45 * RATE)
    t = np.arange(n) / RATE
    body = np.sin(2 * math.pi * (95 - 40 * t) * t) * env(n, 0.002, 0.09)
    click = lowpass(RNG.uniform(-1, 1, n), 0.3) * env(n, 0.0005, 0.012)
    return (body * 0.9 + click * 0.6) * 0.8


def teacup() -> np.ndarray:
    n = int(0.9 * RATE)
    t = np.arange(n) / RATE
    partials = [(2350, 1.0, 0.35), (3720, 0.6, 0.22), (5480, 0.35, 0.15), (7900, 0.2, 0.08)]
    x = sum(a * np.sin(2 * math.pi * f * t) * np.exp(-t / d) for f, a, d in partials)
    return x * 0.25


def gasp() -> np.ndarray:
    n = int(0.6 * RATE)
    t = np.arange(n) / n
    noise = RNG.uniform(-1, 1, n)
    breath = lowpass(noise, 0.25) - lowpass(noise, 0.03)
    shape = np.clip(t / 0.15, 0, 1) * np.clip((1 - t) / 0.6, 0, 1)
    return breath * shape * 1.4


def write_wav(path: Path, x: np.ndarray) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    peak = float(np.max(np.abs(x))) or 1.0
    pcm = (np.clip(x / peak * 0.8, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def main() -> None:
    out = ASSETS / "Art" / "Generated" / "ui_glow.png"
    glow().save(out)
    print(f"wrote {out.relative_to(ROOT)}")
    for name, fn in [("paper", paper), ("card", card), ("stamp", stamp), ("teacup", teacup), ("gasp", gasp)]:
        p = ASSETS / "Audio" / "Sfx" / f"sfx_{name}.wav"
        write_wav(p, fn())
        print(f"wrote {p.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
