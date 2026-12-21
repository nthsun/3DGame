"""Generate original SHADOW ARENA audio using only synthesis and seeded noise."""
from pathlib import Path
import argparse
import wave
import numpy as np

TAU = 2 * np.pi
RATE = 32000
rng = np.random.default_rng(9641)


def time(seconds):
    return np.arange(round(RATE * seconds)) / RATE


def sine(t, hz):
    return np.sin(TAU * hz * t)


def sweep(t, hz, end):
    return np.sin(TAU * (hz * t + (end - hz) * t**2 / (2 * max(t[-1], .001))))


def noise(t, low, high):
    bins = np.fft.rfftfreq(len(t), 1 / RATE)
    mask = ((bins / max(low, 1))**2 / (1 + (bins / max(low, 1))**2)) / (1 + (bins / high)**4)
    filtered = np.fft.irfft(np.fft.rfft(rng.normal(size=t.size)) * mask, n=t.size)
    return filtered / max(np.std(filtered), .001)


def decay(t, speed, attack=.006):
    return np.minimum(t / attack, 1) * np.exp(-speed * t)


def save(folder, name, signal, peak, loop=False):
    if not loop:
        count = min(len(signal) // 2, int(RATE * .035))
        fade = np.linspace(1, 0, count)
        signal[-count:] *= fade
    pcm = np.round(signal / max(np.max(np.abs(signal)), .001) * peak * 32767).astype("<i2")
    with wave.open(str(folder / (name + ".wav")), "wb") as stream:
        stream.setparams((1 if pcm.ndim == 1 else 2, 2, RATE, len(pcm), "NONE", "not compressed"))
        stream.writeframes(pcm.tobytes())


def effect(name, t, f):
    n = lambda lo, hi: noise(t, lo, hi)
    env = lambda rate, attack=.006: decay(t, rate, attack)
    if name.startswith("Sword") and name.endswith("Swing"):
        return (np.sin(np.pi * t / t[-1]) ** 2) * (n(340, f) + .22 * sweep(t, 160, 500))
    if name.startswith("Sword") or name in ("RifleImpact", "Block", "Parry"):
        ring = sum(sine(t, f * r) * env(7 + i * 3) / (1 + i) for i, r in enumerate((1, 1.59, 2.29, 3.77)))
        return .55 * n(200, 4400) * env(34) + ring
    if name == "Rifle":
        return .83 * n(250, 6100) * env(32, .001) + sweep(t, 145, 39) * env(23)
    if name.startswith("Stink"):
        return n(80, f) * env(5, .035) * (.72 + .28 * sine(t, 13)) + .35 * sweep(t, 114, 49) * env(9)
    if name.startswith("Frost"):
        return .55 * n(1300, 9200) * env(7, .015) + sum(sine(t, f * j) * env(6 * j) / j for j in (1, 1.34, 1.79))
    if name.startswith("Lightning"):
        return (sweep(t, f, f * .48) * .65 + n(900, 6400)) * np.maximum(.16, sine(t, 43) ** 3) * env(8)
    if name.startswith("Slime"):
        return np.sin(TAU * f * t + 4 * sine(t, 19)) * env(9) + .33 * n(280, 1800) * env(13)
    if name.startswith(("Magic", "Shadow")):
        return sum(sweep(t, f * j, f * j * 1.22) * env(3 + j, .079) / j for j in (1, 1.5, 2.01, 3.01)) + .19 * n(825, 2750) * env(5, .065)
    if name.startswith(("Goblin", "Wolf", "Skeleton", "Kael")):
        bone = name.startswith("Skeleton")
        teeth = np.maximum(.17, sine(t, 27) if bone else .65 + .35 * sine(t, 16))
        return teeth * ((.72 if bone else .27) * n(250, 3900) + sweep(t, f, .59 * f) + .35 * sweep(t, f * 2.1, f)) * env(6)
    if name.startswith(("Foot", "Jump", "Landing")):
        return .60 * n(120, 1900) * env(20) + sweep(t, f, .45 * f) * env(17)
    return (sine(t, f) + .34 * sine(t, 1.51 * f)) * env(29)


def bed(seconds, forest, music):
    t = time(seconds)
    fundamental = 1 / seconds
    if music:
        chords = ((55, 65.41, 82.41, 110), (49, 65.41, 73.42, 98),
                  (43.65, 55, 65.41, 87.31), (51.91, 61.74, 77.78, 103.82))
        bar = seconds / len(chords)
        channels = []
        for channel in range(2):
            mix = np.zeros_like(t)
            for i, notes in enumerate(chords):
                pulse = np.maximum(0, np.cos(TAU * (t / seconds - i / 4))) ** 5
                for j, note in enumerate(notes):
                    freq = round(note * seconds) * fundamental
                    mix += pulse * (sine(t, freq) + .17 * sine(t, freq * 3)) / (5 + j)
                freq = round(notes[2 if forest else 1] * (4 if channel else 2) * seconds) * fundamental
                phrase = (t - i * bar) % seconds
                bell = np.minimum(phrase / .08, 1) * np.exp(-phrase * (5 if forest else 3))
                mix += .11 * bell * (sine(t, freq) + .33 * sine(t, freq * 2))
            channels.append(mix)
    else:
        channels = []
        for channel in range(2):
            wind = noise(t, 50 if forest else 75, 800 if forest else 390)
            gust = .68 + .22 * sine(t, fundamental) + .10 * sine(t, fundamental * 3)
            detail = noise(t, 1350, 3400) * (.10 if forest else .04)
            if forest:
                detail += .055 * sine(t, 2420) * np.maximum(0, sine(t, fundamental * (7 + channel))) ** 8
            channels.append(wind * gust + detail)
    signal = np.column_stack(channels)
    # Remove endpoint drift with a short overlap to keep decoded loops free of clicks.
    count = int(RATE * .065)
    weight = np.linspace(0, 1, count)[:, None]
    signal[-count:] = signal[-count:] * (1 - weight) + signal[:count] * weight
    return signal[count:]


CUES = {
    "SwordLightSwing": (.24, 3300), "SwordHeavySwing": (.39, 2400), "SwordLightHit": (.25, 718),
    "SwordHeavyHit": (.40, 388), "Rifle": (.33, 125), "RifleImpact": (.21, 1150),
    "StinkCast": (.51, 1100), "StinkImpact": (.58, 570), "FrostCast": (.47, 1307),
    "FrostFreeze": (.43, 1680), "LightningCast": (.33, 431), "LightningHit": (.24, 755),
    "SlimeCast": (.31, 166), "SlimeSplash": (.42, 94), "MagicCast": (.86, 177),
    "ShadowSlash": (.45, 247), "ShadowStep": (.32, 312), "ShadowBurst": (.84, 119),
    "Block": (.31, 455), "Parry": (.61, 1475), "KaelHurt": (.30, 112), "KaelDeath": (.78, 82),
    "FootLeft": (.19, 118), "FootRight": (.19, 143), "Jump": (.24, 196), "Landing": (.27, 83),
    "GoblinAttack": (.28, 239), "GoblinHurt": (.28, 271), "GoblinDeath": (.56, 182),
    "SkeletonAttack": (.31, 380), "SkeletonHurt": (.25, 415), "SkeletonDeath": (.53, 298),
    "WolfAttack": (.37, 93), "WolfHurt": (.31, 173), "WolfDeath": (.63, 119),
    "UiClick": (.12, 660), "UiEquip": (.17, 523),
}

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    output = parser.parse_args().output
    output.mkdir(parents=True, exist_ok=True)
    for cue, (length, hz) in CUES.items():
        peak = .74 if cue == "Rifle" else .55 if "Heavy" in cue or cue in ("Parry", "MagicCast") else .44
        save(output, cue, effect(cue, time(length), hz), peak)
    for region, forest in (("Village", False), ("Forest", True)):
        save(output, region + "Music", bed(20, forest, True), .30, loop=True)
        save(output, region + "Ambience", bed(12, forest, False), .23, loop=True)
