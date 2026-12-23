"""Genera los sonidos del cuerpo (respiración, latido, roce) en assets/sounds/body/. Síntesis propia, sin muestras ajenas."""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "assets" / "sounds" / "body"


def noise(seconds, low, high, envelope, gain, rng):
    """Ruido filtrado paso banda (dos filtros de un polo) con envolvente."""
    count = int(seconds * RATE)
    a_low = 1 - math.exp(-2 * math.pi * high / RATE)
    a_high = 1 - math.exp(-2 * math.pi * low / RATE)
    slow = smooth = 0.0
    out = []
    for i in range(count):
        smooth += a_low * (rng.uniform(-1, 1) - smooth)
        slow += a_high * (smooth - slow)
        out.append((smooth - slow) * envelope(i / count) * gain)
    return out


def thump(seconds, pitch, gain):
    count = int(seconds * RATE)
    return [math.sin(2 * math.pi * pitch * i / RATE) * math.exp(-i / count * 6)
            * min(1.0, i / 200) * gain for i in range(count)]


def save(name, samples):
    peak = max(abs(s) for s in samples) or 1.0
    frames = bytearray()
    for s in samples:
        value = int(s / peak * 0.8 * 32767)
        frames += struct.pack("<hh", value, value)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as out:
        out.setnchannels(2)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(bytes(frames))


def main():
    rng = random.Random(7)
    OUT.mkdir(parents=True, exist_ok=True)
    swell = lambda t: math.sin(math.pi * t) ** 2
    save("breath-in", noise(0.55, 500, 2600, swell, 1.0, rng))
    save("breath-out", noise(0.7, 250, 1500, lambda t: math.sin(math.pi * t ** 0.6) ** 2, 1.0, rng))
    save("heartbeat", thump(0.14, 55, 1.0) + [0.0] * int(0.1 * RATE) + thump(0.12, 48, 0.7))
    save("rustle", noise(0.18, 900, 5000, lambda t: swell(t) * (0.6 + 0.4 * math.sin(40 * t)), 1.0, rng))


if __name__ == "__main__":
    main()
