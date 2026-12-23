"""
Synthesises the winter update's sounds, background loops and two pieces of music, in the same way as make_sfx.py: no samples
and no outside recordings. Python 3.8+, standard library only (it takes a minute or two).

    py tools/audio/make_winter_audio.py             # everything
    py tools/audio/make_winter_audio.py token wind_loop music_yard

The music is new arrangements of carols that are long out of copyright: "Jingle Bells" (James Pierpont, 1857), "Silent Night"
(Franz Xaver Gruber, 1818), "Deck the Halls" (Welsh, 16th century) and "Good King Wenceslas" (13th-century tune).
"""
import math
import os
import random
import struct
import sys
import wave

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sfx import OUT, RATE, bell, biquad, decay_env, env, finish, marimba, mix_into, noise, note, silence, tone  # noqa: E402


def thud(freq, seconds, tau=0.05):
    return tone(freq, seconds, decay=tau, glide_to=freq * 0.6)


# ================================================================ helpers

def helper_chirp(rng):
    """A cheerful little "oh!": two quick rising notes in a small voice."""
    out = tone(620, 0.09, attack=0.01, glide_to=820, wave_kind="triangle", decay=0.08)
    mix_into(out, tone(900, 0.14, attack=0.01, glide_to=1240, wave_kind="triangle", decay=0.09), at=0.1)
    return finish(biquad(out, "lowpass", 3800), 0.42)


def helper_upset(rng):
    """A wobbly squeak, going up in alarm and back down."""
    out = tone(560, 0.2, attack=0.01, glide_to=980, vibrato=(19, 0.05), wave_kind="triangle")
    mix_into(out, tone(960, 0.26, attack=0.005, glide_to=430, vibrato=(16, 0.06), wave_kind="triangle", decay=0.2), at=0.19)
    return finish(biquad(out, "lowpass", 3400), 0.4)


def coal_bell(rng):
    """The warning bell over the furnace: two flat strikes of a cracked bell."""
    out = silence(0.9)
    for at in (0.0, 0.2):
        mix_into(out, bell(note("A4"), 0.6, decay=0.22, bright=0.7), at=at)
        mix_into(out, bell(note("A4") * 1.03, 0.6, decay=0.18, bright=0.4), at=at, gain=0.5)
    return finish(out, 0.5)


# ================================================================ doors, bells, paper, animals

def creak(rng, seconds, low, high):
    out = []
    ph = 0
    for i in range(int(seconds * RATE)):
        t = i / RATE
        f = low + (high - low) * (0.5 + 0.5 * math.sin(t * 9 + math.sin(t * 23)))
        ph += f / RATE
        out.append(math.exp(-(ph % 1) * 9) * (0.6 + 0.4 * rng.random()))
    return biquad(out, "bandpass", 900, 1.6)


def doors_open(rng):
    out = env(creak(rng, 0.8, 28, 60), [(0, 0), (0.1, 1), (0.6, 0.8), (0.8, 0)])
    mix_into(out, thud(75, 0.35, 0.09), at=0.72, gain=1.4)
    mix_into(out, env(biquad(noise(1.1, rng), "bandpass", 700, 0.8, freq_to=350), [(0, 0), (0.35, 0.6), (1.1, 0)]), at=0.3, gain=0.6)
    return finish(out, 0.5)


def door_creak(rng):
    out = env(creak(rng, 0.45, 45, 95), [(0, 0), (0.05, 1), (0.35, 0.7), (0.45, 0)])
    mix_into(out, thud(120, 0.2, 0.04), at=0.42, gain=1.2)
    return finish(out, 0.4)


def yard_bell(rng):
    out = silence(1.8)
    for at, g in ((0, 1), (0.34, 0.85), (0.68, 0.9)):
        mix_into(out, bell(note("D5"), 1.1, decay=0.5, bright=0.9), at=at, gain=g)
    return finish(out, 0.6)


def tavern_bell(rng):
    out = silence(0.9)
    for at in (0, 0.11):
        mix_into(out, bell(note("E6"), 0.8, decay=0.3), at=at)
    return finish(out, 0.5)


def paper(rng):
    src = biquad(noise(0.3, rng), "highpass", 1800)
    out = [v * (0.25 + 0.75 * abs(math.sin(i / RATE * 55 + 3 * math.sin(i / RATE * 17)))) for i, v in enumerate(src)]
    return finish(env(out, [(0, 0), (0.03, 1), (0.13, 0.3), (0.18, 0.8), (0.3, 0)]), 0.28)


def deer(rng):
    """A reindeer's contented snort, and munching."""
    snort = env(biquad(noise(0.4, rng), "bandpass", 380, 1.1, freq_to=210), [(0, 0), (0.04, 1), (0.16, 0.6), (0.4, 0)])
    buzz = tone(88, 0.36, glide_to=62, wave_kind="square", vibrato=(24, 0.08))
    mix_into(snort, env(biquad(buzz, "lowpass", 600), [(0, 0), (0.05, 0.7), (0.36, 0)]), gain=0.5)
    for k in range(4):
        mix_into(snort, decay_env(biquad(noise(0.09, rng), "bandpass", rng.uniform(1500, 2600), 1.4), 0.022), at=0.5 + k * 0.17, gain=0.7)
    return finish(snort, 0.5)


def knock(rng):
    out = silence(0.75)
    for at, g in ((0, 0.9), (0.17, 0.75), (0.36, 1)):
        mix_into(out, thud(210, 0.16, 0.035), at=at, gain=g)
        mix_into(out, decay_env(biquad(noise(0.06, rng), "bandpass", 1100, 1.5), 0.012), at=at, gain=0.7 * g)
    return finish(out, 0.5)


def ho_ho(rng):
    """Three big round chuckles from deep in an armchair."""
    out = silence(1.25)
    for k, (at, f) in enumerate(((0, 138), (0.36, 128), (0.72, 112))):
        voice = tone(f, 0.3, glide_to=f * 0.8, wave_kind="square", vibrato=(6, 0.02))
        vowel = biquad(voice, "bandpass", 430, 2.2)
        mix_into(vowel, biquad(voice, "bandpass", 820, 4), gain=0.5)
        mix_into(vowel, biquad(noise(0.3, rng), "bandpass", 700, 1), gain=0.08)
        mix_into(out, env(vowel, [(0, 0), (0.05, 1), (0.18, 0.7), (0.3, 0)]), at=at, gain=1 - 0.1 * k)
    return finish(biquad(out, "lowpass", 1900), 0.5)


def yeti_hum(rng):
    """A large, shy "mm-hmm?": two soft low notes, the second going up."""
    out = silence(0.95)
    for at, a, b, n in ((0, 150, 132, 0.34), (0.38, 140, 205, 0.5)):
        voice = tone(a, n, glide_to=b, wave_kind="triangle", vibrato=(7, 0.025))
        mix_into(voice, tone(a * 2, n, glide_to=b * 2), gain=0.3)
        mix_into(out, env(voice, [(0, 0), (0.08, 1), (n - 0.12, 0.8), (n, 0)]), at=at)
    return finish(biquad(out, "lowpass", 900), 0.5)


def sleigh_bells(rng):
    """Four shakes of a strap of little bells."""
    out = silence(1.5)
    for k in range(4):
        for _ in range(7):
            f = rng.uniform(3300, 5200)
            mix_into(out, bell(f, 0.22, decay=0.06, bright=0.4), at=k * 0.3 + rng.uniform(0, 0.035), gain=(1, 0.55, 0.8, 0.5)[k] * rng.uniform(0.4, 1))
    return finish(out, 0.3)


def oven_bell(rng):
    return finish(bell(note("B5"), 1.0, decay=0.4), 0.45)


def pipe_icing(rng):
    """A little squeeze of the icing bag."""
    out = env(tone(430, 0.16, glide_to=760, wave_kind="triangle"), [(0, 0), (0.03, 1), (0.16, 0)])
    mix_into(out, env(biquad(noise(0.16, rng), "bandpass", 1500, 2, freq_to=2600), [(0, 0), (0.04, 0.6), (0.16, 0)]), gain=0.5)
    return finish(out, 0.35)


# ================================================================ snow and sledding

def snow_crunch(rng, seconds, bright):
    """Packed snow giving way: a cluster of tiny grains, not one hiss."""
    out = silence(seconds)
    t = 0
    while t < seconds * 0.8:
        grain = decay_env(biquad(noise(0.02, rng), "bandpass", rng.uniform(bright * 0.6, bright * 1.5), 1.2), 0.005)
        mix_into(out, grain, at=t, gain=rng.uniform(0.3, 1.0) * (1 - t / seconds))
        t += rng.uniform(0.003, 0.010)
    mix_into(out, decay_env(biquad(noise(seconds, rng), "lowpass", 500), 0.04), gain=0.5)
    return out


def snow_step(variant):
    def make(rng):
        return finish(snow_crunch(rng, 0.19 + 0.02 * variant, 1900 + 260 * variant), 0.34)
    return make


def snow_roll(rng):
    return finish(snow_crunch(rng, 0.4, 1300), 0.36)


def snow_throw(rng):
    return finish(env(biquad(noise(0.22, rng), "bandpass", 700, 1.2, freq_to=2600), [(0, 0), (0.08, 1), (0.22, 0)]), 0.4)


def snow_hit(rng):
    out = decay_env(biquad(noise(0.25, rng), "lowpass", 2600), 0.045)
    mix_into(out, tone(240, 0.16, decay=0.05, glide_to=150), gain=0.9)
    mix_into(out, marimba(note("G5"), 0.25, decay=0.09), gain=0.55)
    return finish(out, 0.6)


def snow_thud(rng):
    out = decay_env(biquad(noise(0.35, rng), "lowpass", 1100), 0.07)
    mix_into(out, thud(95, 0.25, 0.07), gain=1.0)
    mix_into(out, snow_crunch(rng, 0.3, 1500), at=0.02, gain=0.7)
    return finish(out, 0.55)


def sled_jump(rng):
    out = env(biquad(noise(0.5, rng), "bandpass", 500, 0.9, freq_to=2200), [(0, 0), (0.1, 1), (0.5, 0)])
    mix_into(out, thud(130, 0.12, 0.03), gain=1.0)
    for k, n in enumerate(("G5", "C6", "E6")):
        mix_into(out, bell(note(n), 0.35, decay=0.14), at=0.05 + k * 0.06, gain=0.35)
    return finish(out, 0.55)


def sled_boost(rng):
    out = env(biquad(noise(0.6, rng), "bandpass", 380, 1.0, freq_to=3400), [(0, 0), (0.18, 1), (0.6, 0)])
    mix_into(out, tone(180, 0.4, glide_to=420, attack=0.02, decay=0.25, wave_kind="triangle"), gain=0.5)
    return finish(out, 0.5)


def gate(rng):
    out = marimba(note("C6"), 0.22, decay=0.09)
    mix_into(out, marimba(note("G6"), 0.25, decay=0.09), at=0.06)
    return finish(out, 0.4)


def token(rng):
    out = silence(0.45)
    for k, n in enumerate(("E6", "A6")):
        mix_into(out, bell(note(n), 0.35, decay=0.13), at=k * 0.07)
    return finish(out, 0.45)


# ================================================================ the tavern

def sip(rng):
    out = env(biquad(noise(0.5, rng), "bandpass", 900, 3, freq_to=2100), [(0, 0), (0.08, 0.7), (0.4, 1), (0.5, 0)])
    out = [v * (0.55 + 0.45 * math.sin(i / RATE * 2 * math.pi * 27)) for i, v in enumerate(out)]
    mix_into(out, tone(300, 0.1, glide_to=190, decay=0.04), at=0.6, gain=0.6)  # gulp
    mix_into(out, env(tone(430, 0.4, glide_to=300, wave_kind="triangle"), [(0, 0), (0.06, 0.4), (0.4, 0)]), at=0.8, gain=0.5)  # ahh
    return finish(out, 0.4)


def burp(rng):
    out = []
    ph = 0
    for i in range(int(0.75 * RATE)):
        t = i / RATE
        f = 92 + 26 * math.sin(t * 7) + 9 * math.sin(t * 61) + rng.uniform(-3, 3)
        ph += f / RATE
        out.append(1 - 2 * (ph % 1))
    out = biquad(biquad(out, "bandpass", 420, 0.9), "lowpass", 1200)
    return finish(env(out, [(0, 0), (0.04, 1), (0.5, 0.8), (0.75, 0)]), 0.5)


def giggle(rng):
    out = silence(0.8)
    for k in range(5):
        f = 860 - k * 45
        mix_into(out, env(tone(f, 0.1, glide_to=f * 0.8, wave_kind="triangle", vibrato=(30, 0.03)), [(0, 0), (0.015, 1), (0.1, 0)]), at=k * 0.125, gain=1 - k * 0.12)
    return finish(biquad(out, "lowpass", 3200), 0.4)


def sparkle(rng):
    out = silence(0.9)
    for k in range(9):
        mix_into(out, bell(note(rng.choice(("C7", "E7", "G7", "A6", "D7"))), 0.4, decay=0.12), at=k * 0.055, gain=0.4 + 0.6 * rng.random())
    return finish(out, 0.35)


# ================================================================ loops (each fades its end into its start, so the join can't be heard)

def level(samples, peak):
    """Sets a loop's loudness without the fades finish() adds: a loop's ends must meet."""
    top = max(abs(v) for v in samples) or 1.0
    return [v * peak / top for v in samples]


def seamless(samples, fade):
    """Cross-fades the last `fade` seconds into the beginning and drops them."""
    n = int(fade * RATE)
    head, body, tail = samples[:n], samples[n:-n], samples[-n:]
    return [t * math.cos(i / n * math.pi / 2) + h * math.sin(i / n * math.pi / 2) for i, (h, t) in enumerate(zip(head, tail))] + body


def wind_loop(rng):
    seconds = 13
    low = biquad(noise(seconds, rng), "bandpass", 330, 1.4)
    high = biquad(noise(seconds, rng), "bandpass", 900, 6)
    out = []
    for i in range(len(low)):
        t = i / RATE
        gust = 0.55 + 0.3 * math.sin(t * 0.9) + 0.15 * math.sin(t * 2.3 + 1)
        whistle = max(0, math.sin(t * 0.61 + 0.7)) ** 3
        out.append(low[i] * gust + high[i] * whistle * 1.1)
    return level(seamless(out, 1.5), 0.5)


def slide_loop(rng):
    out = biquad(noise(4, rng), "bandpass", 1500, 0.7)
    hiss = biquad(noise(4, rng), "highpass", 4200)
    return level(seamless([a * (0.8 + 0.2 * math.sin(i / RATE * 31)) + 0.35 * h for i, (a, h) in enumerate(zip(out, hiss))], 0.5), 0.42)


def crowd_loop(rng):
    """A full taproom heard as a murmur: a dozen babbling voices, no words, with a clink and a laugh now and then."""
    seconds = 15
    out = silence(seconds)
    for _ in range(13):
        t = rng.uniform(0, 1.5)
        pitch = rng.uniform(150, 360)
        while t < seconds - 0.6:
            for _ in range(rng.randint(3, 9)):  # a phrase of syllables
                d = rng.uniform(0.08, 0.19)
                f = pitch * rng.uniform(0.85, 1.25)
                syllable = tone(f, d, glide_to=f * rng.uniform(0.8, 1.15), wave_kind="square")
                syllable = biquad(syllable, "bandpass", rng.uniform(450, 1500), 1.8)
                if t + d < seconds:
                    mix_into(out, env(syllable, [(0, 0), (d * 0.3, 1), (d, 0)]), at=t, gain=rng.uniform(0.25, 0.7))
                t += d * rng.uniform(0.95, 1.4)
            t += rng.uniform(0.6, 2.6)
    for _ in range(7):
        mix_into(out, bell(rng.uniform(2100, 3100), 0.25, decay=0.06), at=rng.uniform(0.5, seconds - 1), gain=0.6)
    for at in (4.2, 10.6):
        for k in range(6):
            mix_into(out, env(tone(300 - k * 14, 0.11, glide_to=230, wave_kind="triangle"), [(0, 0), (0.02, 1), (0.11, 0)]), at=at + k * 0.15, gain=0.8)
    return level(seamless(biquad(out[:int(seconds * RATE)], "lowpass", 2300), 1.2), 0.42)


# ================================================================ music

SILENT = [("G4", 1.5), ("A4", .5), ("G4", 1), ("E4", 3), ("G4", 1.5), ("A4", .5), ("G4", 1), ("E4", 3), ("D5", 2), ("D5", 1), ("B4", 3), ("C5", 2), ("C5", 1), ("G4", 3),
          ("A4", 2), ("A4", 1), ("C5", 1.5), ("B4", .5), ("A4", 1), ("G4", 1.5), ("A4", .5), ("G4", 1), ("E4", 3),
          ("A4", 2), ("A4", 1), ("C5", 1.5), ("B4", .5), ("A4", 1), ("G4", 1.5), ("A4", .5), ("G4", 1), ("E4", 3),
          ("D5", 2), ("D5", 1), ("F5", 1.5), ("D5", .5), ("B4", 1), ("C5", 3), ("E5", 3), ("C5", 1.5), ("G4", .5), ("E4", 1), ("G4", 1.5), ("F4", .5), ("D4", 1), ("C4", 6)]
SILENT_BASS = "C C C C G G C C F F C C F F C C G G C C C G C C".split()
JINGLE = [("E5", 1), ("E5", 1), ("E5", 2), ("E5", 1), ("E5", 1), ("E5", 2), ("E5", 1), ("G5", 1), ("C5", 1.5), ("D5", .5), ("E5", 4),
          ("F5", 1), ("F5", 1), ("F5", 1.5), ("F5", .5), ("F5", 1), ("E5", 1), ("E5", 1), ("E5", .5), ("E5", .5), ("E5", 1), ("D5", 1), ("D5", 1), ("E5", 1), ("D5", 2), ("G5", 2),
          ("E5", 1), ("E5", 1), ("E5", 2), ("E5", 1), ("E5", 1), ("E5", 2), ("E5", 1), ("G5", 1), ("C5", 1.5), ("D5", .5), ("E5", 4),
          ("F5", 1), ("F5", 1), ("F5", 1.5), ("F5", .5), ("F5", 1), ("E5", 1), ("E5", 1), ("E5", .5), ("E5", .5), ("G5", 1), ("G5", 1), ("F5", 1), ("D5", 1), ("C5", 4)]
JINGLE_BASS = "C C C C F C D G C C C C F C G C".split()
DECK = [("G5", 1.5), ("F5", .5), ("E5", 1), ("D5", 1), ("C5", 1), ("D5", 1), ("E5", 1), ("C5", 1), ("D5", .5), ("E5", .5), ("F5", .5), ("D5", .5), ("E5", 1.5), ("D5", .5), ("C5", 1), ("B4", 1), ("C5", 2)]
DECK_B = [("D5", 1.5), ("E5", .5), ("F5", 1), ("D5", 1), ("E5", 1.5), ("F5", .5), ("G5", 1), ("D5", 1), ("E5", .5), ("F#5", .5), ("G5", 1), ("A5", .5), ("B5", .5), ("C6", 1), ("B5", 1), ("A5", 1), ("G5", 2)]
DECK_C = [("G5", 1.5), ("F5", .5), ("E5", 1), ("D5", 1), ("C5", 1), ("D5", 1), ("E5", 1), ("C5", 1), ("A5", .5), ("A5", .5), ("A5", .5), ("A5", .5), ("G5", 1.5), ("F5", .5), ("E5", 1), ("D5", 1), ("C5", 2)]
WENCES = [("C5", 1), ("C5", 1), ("C5", 1), ("D5", 1), ("C5", 1), ("C5", 1), ("G4", 2), ("A4", 1), ("G4", 1), ("A4", 1), ("B4", 1), ("C5", 2), ("C5", 2)]
WENCES_B = [("G5", 1), ("F5", 1), ("E5", 1), ("D5", 1), ("E5", 1), ("D5", 1), ("C5", 2), ("A4", 1), ("G4", 1), ("A4", 1), ("B4", 1), ("C5", 2), ("C5", 2)]


def play(out, tune, start, beat, voice, gain):
    at = start
    for name, beats in tune:
        mix_into(out, voice(note(name), beats * beat), at=at, gain=gain)
        at += beats * beat
    return at


def comb(f, seconds):
    """One tooth of a music box: a quick pluck, a long glassy ring, a click of the mechanism."""
    s = tone(f, 1.5, decay=0.5, attack=0.001)
    mix_into(s, tone(f * 2.005, 1.1, decay=0.3, attack=0.001), gain=0.35)
    mix_into(s, tone(f * 5.4, 0.3, decay=0.05, attack=0.0005), gain=0.16)
    return s


def wrap(out, seconds):
    """Notes still ringing when the loop comes round carry on under its beginning."""
    n = int(seconds * RATE)
    body, rest = out[:n], out[n:]
    for i, v in enumerate(rest[:n]):
        body[i] += v
    return body


def music_yard(rng):
    """A music box out in the snow: Silent Night, then a slow Jingle Bells, over soft held chords."""
    beat3, beat4 = 0.56, 0.42
    out = []
    chords = {"C": ("C4", "E4", "G4"), "G": ("B3", "D4", "G4"), "F": ("C4", "F4", "A4"), "D": ("C4", "D4", "F#4")}

    def pad(root, at, seconds):
        for n in chords[root]:
            v = tone(note(n) / 2, seconds + 0.5, vibrato=(4.2, 0.003))
            mix_into(out, env(v, [(0, 0), (0.5, 1), (seconds, 0.8), (seconds + 0.5, 0)]), at=at, gain=0.09)

    def arpeggio(root, at, step, order):
        for k, i in enumerate(order):
            mix_into(out, comb(note(chords[root][i]), 1), at=at + k * step, gain=0.24)

    up = lambda f, s: comb(f * 2, s)
    end = play(out, SILENT, 0, beat3, up, 0.8)
    for k, r in enumerate(SILENT_BASS):
        pad(r, k * 3 * beat3, 3 * beat3)
        arpeggio(r, k * 3 * beat3, beat3, (0, 1, 2))
    start = end
    end = play(out, JINGLE, start, beat4, comb, 0.75)
    for k, r in enumerate(JINGLE_BASS):
        pad(r, start + k * 4 * beat4, 4 * beat4)
        arpeggio(r, start + k * 4 * beat4, beat4, (0, 2, 1, 2))
    return level(biquad(wrap(out, end), "lowpass", 7000), 0.55)


def music_tavern(rng):
    """A squeezebox jig for the Tipsy Reindeer: Deck the Halls and Good King Wenceslas, with a stamping foot."""
    beat = 0.27

    def reed(f, seconds):
        length = seconds * 0.92
        out = tone(f, length, wave_kind="square", vibrato=(5.5, 0.004))
        mix_into(out, tone(f * 1.006, length, wave_kind="square"), gain=0.8)
        mix_into(out, tone(f / 2, length, wave_kind="triangle"), gain=0.5)
        return env(biquad(out, "lowpass", 2400), [(0, 0), (0.02, 1), (max(0.03, length - 0.03), 0.8), (length, 0)])

    out = []
    at = 0
    for tune in (DECK, DECK, DECK_B, DECK_C, WENCES, WENCES, WENCES_B, DECK, DECK_C):
        beats = sum(b for _, b in tune)
        play(out, tune, at, beat, reed, 0.34)
        bars = int(round(beats / 2))
        for k in range(bars):  # oom-pah
            t = at + k * 2 * beat
            root = ("C3", "C3", "G2", "C3")[k % 4]
            mix_into(out, env(tone(note(root), beat, wave_kind="triangle"), [(0, 0), (0.01, 1), (beat, 0)]), at=t, gain=0.55)
            for n in ("E4", "G4") if k % 4 != 2 else ("D4", "G4"):
                mix_into(out, reed(note(n), beat * 0.6), at=t + beat, gain=0.13)
            mix_into(out, thud(70, 0.16, 0.05), at=t, gain=0.6)                                        # stamp
            mix_into(out, decay_env(biquad(noise(0.07, rng), "highpass", 5200), 0.014), at=t + beat, gain=0.22)  # tambourine
        at += beats * beat
    return level(wrap(out, at), 0.5)


SOUNDS = {f.__name__: f for f in (
    helper_chirp, helper_upset, coal_bell, doors_open, door_creak, yard_bell, tavern_bell, paper, deer, knock, ho_ho, yeti_hum, sleigh_bells, oven_bell, pipe_icing, snow_roll, snow_throw, snow_hit, snow_thud,
    sled_jump, sled_boost, gate, token, sip, burp, giggle, sparkle, wind_loop, slide_loop, crowd_loop, music_yard, music_tavern)}
SOUNDS.update({f"snow_step_{n}": snow_step(n) for n in range(1, 5)})
HALF_RATE = {"wind_loop", "crowd_loop", "music_yard", "music_tavern"}  # long ones: 22 kHz is plenty and halves the file


def write(name, samples):
    rate = RATE
    if name in HALF_RATE:
        samples = biquad(samples, "lowpass", 9500)[::2]
        rate = RATE // 2
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, v)) * 32767)) for v in samples))
    print(f"{name}.wav  {len(samples) / rate:.2f} s  {os.path.getsize(path) // 1024} KB")


if __name__ == "__main__":
    for name in sys.argv[1:] or SOUNDS:
        write(name, SOUNDS[name](random.Random(name)))
