"""Makes the app's sound effects and the soft background tune.

Every sound is synthesised here, so there is nothing to licence. No voices are
made: voice lines stay silent until real recordings are added.
Run:  python3 Tools/audio/make_sounds.py   (needs numpy)
"""
import pathlib
import wave
import numpy as np

RATE = 44100
OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Sheeko/Audio"


def tone(freq, length, kind="sine", volume=0.2, to=None, harmonics=0.0):
    n = int(RATE * length)
    t = np.arange(n) / RATE
    f = freq * (to / freq) ** (t / length) if to else np.full(n, float(freq))
    phase = 2 * np.pi * np.cumsum(f) / RATE
    wave_ = np.sin(phase) if kind == "sine" else 2 / np.pi * np.arcsin(np.sin(phase))
    if harmonics:
        wave_ = wave_ + harmonics * np.sin(2 * phase)
    attack = np.minimum(1, t / 0.008)
    release = np.exp(-4.5 * t / length) * np.minimum(1, (length - t) / 0.02)
    return volume * wave_ * attack * release


def mix(length, parts, loop=False):
    out = np.zeros(int(RATE * length))
    for at, sound in parts:
        i = int(RATE * at)
        if loop:  # tails that pass the end carry on at the start, so the loop has no gap
            np.add.at(out, (i + np.arange(len(sound))) % len(out), sound)
        else:
            end = min(len(out), i + len(sound))
            out[i:end] += sound[: end - i]
    return out


def save(folder, name, samples, peak=0.7):
    path = OUT / folder
    path.mkdir(parents=True, exist_ok=True)
    samples = samples * (peak / max(1e-9, np.abs(samples).max()))
    with wave.open(str(path / f"{name}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((samples * 32767).astype("<i2").tobytes())


def chord(freqs, gap, length):
    parts = [(i * gap, tone(f, length, "triangle", 0.2, harmonics=0.15)) for i, f in enumerate(freqs)]
    return mix(gap * (len(freqs) - 1) + length, parts)


def main():
    save("Sfx", "tick", tone(520, 0.06, volume=0.2, to=600), 0.18)
    save("Sfx", "pop", tone(420, 0.11, to=700), 0.5)
    save("Sfx", "good", chord([523, 659, 784], 0.09, 0.32), 0.55)
    save("Sfx", "soft", mix(0.5, [(0, tone(330, 0.22, to=290)), (0.2, tone(392, 0.28))]), 0.4)
    save("Sfx", "yay", chord([392, 523, 659, 784, 1047], 0.1, 0.5), 0.6)
    save("Sfx", "leap", tone(260, 0.36, to=820), 0.45)
    save("Sfx", "hoof", tone(140, 0.09, to=75), 0.4)
    save("Sfx", "page", mix(0.24, [(0, tone(300, 0.1, to=420)), (0.08, tone(420, 0.14, to=520))]), 0.35)
    save("Sfx", "star", chord([784, 988, 1319], 0.07, 0.4), 0.45)

    # a five-note tune (C D F G A) over a soft drum, two verses long
    step = 0.23
    a = [262, 0, 349, 392, 0, 440, 392, 0, 349, 0, 294, 349, 0, 262, 0, 0, 294, 0, 349, 440, 0, 523, 440, 0, 392, 0, 349, 294, 0, 262, 0, 0]
    b = [349, 0, 440, 523, 0, 440, 392, 0, 440, 0, 392, 349, 0, 392, 0, 0, 294, 0, 349, 392, 0, 349, 294, 0, 262, 0, 294, 349, 0, 262, 0, 0]
    parts = []
    for i, note in enumerate(a + b):
        if note:
            parts.append((i * step, tone(note / 2, 0.75, "triangle", 0.10, harmonics=0.2)))
        if i % 8 == 0:
            parts.append((i * step, tone(95, 0.24, volume=0.22, to=55)))
        if i % 8 == 5:
            parts.append((i * step, tone(150, 0.12, volume=0.10, to=90)))
    save("Music", "camp_tune", mix(step * 64, parts, loop=True), 0.5)

    # the camp dance: 120 beats a minute, so the stickers can step on the beat. Drum and claps with the same five notes
    step = 0.25
    tune = [262, 262, 349, 392, 440, 0, 392, 349, 294, 294, 349, 392, 349, 0, 294, 262, 262, 262, 349, 392, 523, 0, 440, 392, 349, 392, 440, 349, 262, 0, 262, 0]
    parts = []
    for i in range(64):
        note = tune[i % 32]
        if note:
            parts.append((i * step, tone(note, 0.4, "triangle", 0.11, harmonics=0.2)))
        if i % 2 == 0:
            parts.append((i * step, tone(105, 0.22, volume=0.30, to=55)))
        if i % 4 == 2 or i % 8 == 7:
            parts.append((i * step, tone(210, 0.10, volume=0.16, to=120)))
        if i % 8 in (3, 5):
            parts.append((i * step, tone(165, 0.12, volume=0.13, to=95)))
    save("Music", "camp_dance", mix(step * 64, parts, loop=True), 0.55)


if __name__ == "__main__":
    main()
