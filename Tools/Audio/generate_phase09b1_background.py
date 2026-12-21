"""Original stereo beds for the two Shadow Arena scenes, with no recorded samples."""

from pathlib import Path
import sys

import numpy as np

from generate_phase09b import RATE, TAU, noise, save, sine, time


SECONDS = 32


def phrase(t, start, length):
    phase = np.clip((t - start) / length, 0, 1)
    return np.sin(np.pi * phase) ** 2


def ambience(forest):
    t = time(SECONDS)
    channels = []
    for side in (-1, 1):
        swell = .65 + .22 * sine(t, 3 / SECONDS) + .12 * sine(t, 7 / SECONDS)
        wind = noise(t, 72, 460 if forest else 610) * swell
        if forest:
            leaves = noise(t, 680, 4600)
            for start, length, volume in [(2, 3.4, .32), (10, 3.6, .59), (19, 4.7, .42), (27, 3.1, .31)]:
                wind += leaves * phrase(t, start + side * .17, length) * volume
            shadow = (sine(t, 134 / SECONDS) + .35 * sine(t, 203 / SECONDS))
            wind += shadow * (.08 * phrase(t, 14, 3.3) + .065 * phrase(t, 23, 5))
            wind += sine(t, 65800 / SECONDS) * phrase(t, 25 + side * .1, 1.4) * .045
        else:
            gust = noise(t, 140, 1250)
            for start, length in [(1, 4.3), (11, 5.6), (21, 5.0)]:
                env = phrase(t, start + side * .12, length)
                wind += gust * env * .48
                wind += (sine(t, 9247 / SECONDS) + .35 * sine(t, 11729 / SECONDS)) * env * .11
            for start, length, hz in [(8, .82, 232), (19, 1.16, 167), (28, .76, 296)]:
                age = np.clip(t - start - side * .02, 0, length)
                creak = np.sin(TAU * (hz * age - 62 * age**2) + 1.4 * np.sin(TAU * 15 * age))
                wind += creak * phrase(t, start + side * .02, length) * .23
        channels.append(wind)
    return np.column_stack(channels)


def music(forest):
    t = time(SECONDS)
    tracks = []
    harmony = ((49, 58.27, 73.42, 87.31), (46.25, 58.27, 65.41, 92.50),
               (51.91, 61.74, 73.42, 98), (49, 61.74, 69.30, 82.41)) if forest else (
               (55, 65.41, 82.41, 110), (43.65, 55, 65.41, 87.31),
               (49, 58.27, 73.42, 98), (51.91, 61.74, 77.78, 103.82))
    notes = (293.66, 349.23, 311.13, 233.08, 261.63, 207.65) if forest else (
             261.63, 329.63, 293.66, 220.00, 196.00, 246.94)
    for side in (-1, 1):
        result = np.zeros_like(t)
        for index, chord in enumerate(harmony):
            center = index * 8 + 2
            pulse = .12 + .88 * np.maximum(0, np.cos(TAU * (t - center) / SECONDS)) ** 7
            for j, hz in enumerate(chord):
                f = round(hz * SECONDS) / SECONDS
                body = sine(t, f * 2) + .32 * sine(t, f * 3) + .18 * sine(t, f * 4)
                result += pulse * body * (.15 + .025 * side * (-1)**j) / (1 + .36 * j)
        for i, (start, hz) in enumerate(zip((.42, 3.7, 8.55, 13.0, 19.1, 25.25), notes)):
            age = (t - start - side * .015) % SECONDS
            attack = np.minimum(age / .07, 1)
            bell = attack * np.exp(-age * (2.7 if forest else 2.1))
            tone = sine(age, hz) + .27 * sine(age, 2.006 * hz) + .11 * sine(age, 2.99 * hz)
            result += (.13 if (i + side) % 2 else .19) * bell * tone
        if forest:
            result += sine(t, 3712 / SECONDS) * phrase(t, 16, 7.2) * .085
        tracks.append(result)
    return np.column_stack(tracks)


def crossfade_loop(signal):
    count = round(RATE * .065)
    weight = np.linspace(0, 1, count)[:, None]
    signal[-count:] = signal[-count:] * (1 - weight) + signal[:count] * weight
    return signal[count:]


if __name__ == "__main__":
    output = Path(sys.argv[1])
    for name, forest in (("Village", False), ("Forest", True)):
        save(output, name + "Music", crossfade_loop(music(forest)), .41, loop=True)
        save(output, name + "Ambience", crossfade_loop(ambience(forest)), .35, loop=True)
