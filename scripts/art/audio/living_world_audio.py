"""Procedural PLACEHOLDER audio for the Living World spec (adaptive music, 3D ambience, weather, 24 SFX).

    python scripts/art/audio/living_world_audio.py Assets/Dravio/Audio/LivingWorld

Everything is synthesised from oscillators and noise with numpy (helpers from
scripts/art/environment/ambience_audio.py): no samples, no third-party material.
These files only make the systems audible and testable. They are NOT final sound design:
a composer must write the four stems and a sound designer must replace the SFX/ambience,
keeping the same file names. Every generated name is listed in PLACEHOLDERS.txt.

Music: 4 stems, 84 BPM, 8 bars (22.86 s), G major / E minor pentatonic, same chord loop
(G - Em - C(add9) - D), seamless (notes wrap circularly). 22.05 kHz mono 16-bit WAV.
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "environment"))
import ambience_audio as A  # noqa: E402

SR = A.SR
BPM = 84
BEAT = 60.0 / BPM
BARS = 8
LOOP_N = int(round(BARS * 4 * BEAT * SR))
AMB_SECONDS = 16.0
SEED = 8484

# G major pentatonic: G A B D E
def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12.0)

PENTA = [55, 57, 59, 62, 64, 67, 69, 71, 74, 76, 79, 81, 83, 86, 88]  # G3..E6
CHORDS = [[43, 55, 59, 62], [40, 52, 55, 59], [36, 48, 55, 62], [38, 50, 54, 57]]  # G, Em, Cadd9, D (2 bars each)


def tone(f, dur, partials, decay, attack=0.004, vib=0.0, rng=None):
    n = int(dur * SR)
    t = np.arange(n) / SR
    ph_mod = vib * np.sin(2 * np.pi * 5.2 * t) if vib else 0.0
    x = np.zeros(n)
    for ratio, amp, dk in partials:
        x += amp * np.sin(2 * np.pi * f * ratio * t + ph_mod * ratio) * np.exp(-t / (decay * dk))
    return x * A.env(n, attack, min(0.25, dur * 0.4))


def pluck(f, dur):
    return tone(f, dur, [(1, 1, 1), (2, .45, .6), (3, .22, .4), (4, .1, .3)], 0.55)


def flute(f, dur):
    n = int(dur * SR)
    x = tone(f, dur, [(1, 1, 3), (2, .18, 3), (3, .06, 3)], 3.0, attack=0.06, vib=0.004)
    breath = A.band(np.pad(np.random.default_rng(int(f)).normal(size=n), 400), f, f * 3)[400:-400] * 0.03
    return (x + breath) * A.env(n, 0.06, dur * 0.5)


def marimba(f, dur):
    return tone(f, dur, [(1, 1, 1), (4, .35, .18), (10, .08, .06)], 0.45, attack=0.002)


def celesta(f, dur):
    return tone(f, dur, [(1, 1, 1), (2.0, .3, .5), (3.01, .25, .35), (5.4, .08, .2)], 0.9, attack=0.002)


def bowed(f, dur):
    n = int(dur * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for k in range(1, 9):
        x += (1.0 / k) * np.sin(2 * np.pi * f * k * t + 0.003 * k * np.sin(2 * np.pi * 4.6 * t))
    return A.band(np.pad(x, 600), 60, 1800)[600:-600] * A.env(n, 0.35, dur * 0.45, curve=1.5)


def pad(freqs, dur, lo, hi, rng):
    n = int(dur * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for f in freqs:
        for d in (-0.15, 0.15):
            x += np.sin(2 * np.pi * (f + d) * t + rng.uniform(0, 6.28))
    return A.band(np.pad(x, 600), lo, hi)[600:-600] * A.env(n, 0.8, 0.9, curve=1.2)


def place(buf, ev, beat, gain):
    A.add_circular(buf, ev * gain, int(round(beat * BEAT * SR)))


def melody(rng, low, high, density):
    """Shared-ish phrase: a pentatonic walk, resting in bar 8 (the breath)."""
    notes = []
    idx = rng.integers(low, high)
    beat = 0.0
    while beat < (BARS - 1) * 4:
        if rng.uniform() < density:
            idx = int(np.clip(idx + rng.choice([-2, -1, 1, 2]), low, high))
            length = rng.choice([1.0, 1.0, 1.5, 2.0])
            notes.append((beat, PENTA[idx], length))
            beat += length
        else:
            beat += 1.0
    return notes


def stem_meadow(rng):
    buf = np.zeros(LOOP_N)
    for bar in range(BARS):
        ch = CHORDS[(bar // 2) % 4]
        for i, b in enumerate([0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5]):
            note = ch[[0, 2, 1, 3, 2, 1, 3, 2][i]] + 12
            place(buf, pluck(hz(note), 1.4), bar * 4 + b, 0.18)
    for beat, note, length in melody(rng, 3, 9, 0.55):
        place(buf, flute(hz(note + 12), length * BEAT * 1.1), beat, 0.22)
    return buf


def stem_aquatic(rng):
    buf = np.zeros(LOOP_N)
    for bar in range(BARS):
        ch = CHORDS[(bar // 2) % 4]
        place(buf, pad([hz(m + 12) for m in ch[1:]], 2 * 4 * BEAT if bar % 2 == 0 else 0.01, 150, 2200, rng), bar * 4, 0.05 if bar % 2 == 0 else 0)
    for beat, note, length in melody(rng, 5, 12, 0.7):
        place(buf, marimba(hz(note), 1.2), beat, 0.25)
        if rng.uniform() < 0.3:
            place(buf, celesta(hz(note + 12), 1.6), beat + 0.5, 0.06)
    return buf


def stem_sky(rng):
    buf = np.zeros(LOOP_N)
    for beat, note, length in melody(rng, 8, 14, 0.45):
        place(buf, celesta(hz(note), 2.2), beat, 0.22)
    for bar in range(0, BARS, 2):
        ch = CHORDS[(bar // 2) % 4]
        for k, m in enumerate(ch[1:]):
            place(buf, pluck(hz(m + 24), 2.0) * 0.6, bar * 4 + k * 0.33, 0.12)
    return buf


def stem_ruined(rng):
    buf = np.zeros(LOOP_N)
    for bar in range(0, BARS, 2):
        ch = CHORDS[(bar // 2) % 4]
        place(buf, bowed(hz(ch[0]), 2 * 4 * BEAT * 0.95), bar * 4, 0.16)
        place(buf, bowed(hz(ch[2]), 2 * 4 * BEAT * 0.9), bar * 4 + 0.5, 0.07)
    air = A.shaped_noise(LOOP_N, rng, 200, 900, slope=-1.5) * 0.02 * A.periodic_lfo(LOOP_N, rng, depth=0.7)
    return buf + air


STEMS = {
    "Stem_Meadow": stem_meadow,
    "Stem_AquaticAbyss": stem_aquatic,
    "Stem_SkyAstral": stem_sky,
    "Stem_RuinedPlateau": stem_ruined,
}


# ------------------------------------------------------------------ ambience
def amb_lotus(rng, n):
    bed = A.shaped_noise(n, rng, 500, 5000, slope=-1.0) * 0.08 * A.periodic_lfo(n, rng, depth=0.4)
    for _ in range(60):
        d = rng.uniform(0.02, 0.05)
        m = int(d * SR)
        tt = np.arange(m) / SR
        b = np.sin(2 * np.pi * np.cumsum(rng.uniform(700, 1800) * (1 + tt / d)) / SR) * np.exp(-tt / (d * 0.3))
        A.add_circular(bed, b * rng.uniform(0.05, 0.15), int(rng.uniform(0, n)))
    return bed


def amb_cascades(rng, n):
    return (A.shaped_noise(n, rng, 80, 6000, slope=-0.8) * 0.22 + A.shaped_noise(n, rng, 60, 400, slope=-2) * 0.12) * A.periodic_lfo(n, rng, depth=0.2)


def amb_crystal(rng, n):
    t = np.arange(n) / SR
    cycles = lambda f: round(f * AMB_SECONDS) / AMB_SECONDS  # whole cycles per loop
    x = np.zeros(n)
    for f, a in ((98, 1), (147, .6), (196, .4), (293.7, .2)):
        x += a * np.sin(2 * np.pi * cycles(f) * t) * (0.6 + 0.4 * np.sin(2 * np.pi * cycles(0.25 + f / 1000) * t))
    return x * 0.05 + A.shaped_noise(n, rng, 2000, 7000) * 0.006


def amb_windmill(rng, n):
    wind = A.shaped_noise(n, rng, 150, 2500, slope=-1.2) * 0.12 * A.periodic_lfo(n, rng, depth=0.6)
    period = AMB_SECONDS / 8
    for k in range(8):
        m = int(0.35 * SR)
        tt = np.arange(m) / SR
        f = 220 + 60 * np.sin(2 * np.pi * 3 * tt)
        creak = np.sin(2 * np.pi * np.cumsum(f) / SR) * (rng.normal(size=m) * 0.3 + 1) * np.hanning(m)
        A.add_circular(wind, A.band(np.pad(creak, 300), 150, 1400)[300:-300] * 0.05, int(k * period * SR))
    return wind


def amb_cherry(rng, n):
    leaves = A.shaped_noise(n, rng, 1500, 8000, slope=-0.6) * 0.04 * A.periodic_lfo(n, rng, depth=0.8)
    for _ in range(5):
        A.add_circular(leaves, A.bird_song(rng) * 0.08, int(rng.uniform(0, n)))
    return leaves


def amb_sunshower(rng, n):
    rain = A.shaped_noise(n, rng, 2500, 9000, slope=-0.5) * 0.05
    for _ in range(500):
        m = int(0.01 * SR)
        drop = rng.normal(size=m) * np.exp(-np.arange(m) / (0.002 * SR))
        A.add_circular(rain, drop * rng.uniform(0.02, 0.08), int(rng.uniform(0, n)))
    return rain


def amb_breeze(rng, n):
    return A.shaped_noise(n, rng, 200, 3500, slope=-1.1) * 0.12 * A.periodic_lfo(n, rng, cycles=(1, 2, 4), depth=0.8)


AMBIENCE = {
    "AMB_LotusWaterfall": amb_lotus, "AMB_AquaticCascades": amb_cascades, "AMB_CrystalHum": amb_crystal,
    "AMB_WindmillCreak": amb_windmill, "AMB_CherryLeaves": amb_cherry,
}
WEATHER = {"AMB_Weather_Sunshower": amb_sunshower, "AMB_Weather_PetalBreeze": amb_breeze}


# ---------------------------------------------------------------------- SFX
def chord_bell(notes, dur, step=0.06):
    n = int(dur * SR)
    out = np.zeros(n)
    for i, m in enumerate(notes):
        e = celesta(hz(m), dur - i * step)
        s = int(i * step * SR)
        out[s:s + len(e)] += e
    return out


def creature(rng, f0, f1, dur, rough=0.15):
    n = int(dur * SR)
    t = np.linspace(0, 1, n)
    f = f0 + (f1 - f0) * np.sin(np.pi * t) ** 0.7
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph)
    x *= 1 + rough * np.sin(2 * np.pi * 28 * t * dur)
    return x * np.hanning(n)


def sfx(name, rng):
    if name == "SFX_Egg_Wiggle":
        x = tone(rng.uniform(380, 460), .18, [(1, 1, 1), (2.7, .4, .4)], .05)
        x[:int(.05 * SR)] += A.noise_burst(rng, .05, 600, 3000) * .3
    elif name == "SFX_Egg_Hatch":
        crack = np.concatenate([A.noise_burst(rng, .06, 1500, 8000) * .8 for _ in range(3)])
        x = np.zeros(int(1.8 * SR)); x[:len(crack)] += crack
        bell = chord_bell([67, 71, 74, 79], 1.5); x[int(.2 * SR):int(.2 * SR) + len(bell)] += bell * .6
    elif name == "SFX_Dragon_PetPurr":
        n = int(rng.uniform(.7, .9) * SR); t = np.arange(n) / SR
        x = A.band(np.pad(rng.normal(size=n), 400), 80, 600)[400:-400] * (0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(22, 27) * t)) * np.hanning(n)
        x += creature(rng, 700, 900, n / SR) * 0.15
    elif name == "SFX_Dragon_Eat":
        x = np.zeros(int(.6 * SR))
        for k in range(3):
            b = A.noise_burst(rng, .05, 1200, 6000) * rng.uniform(.5, 1)
            s = int((.04 + k * rng.uniform(.11, .14)) * SR); x[s:s + len(b)] += b
        g = tone(180, .12, [(1, 1, 1)], .05); s = int(.45 * SR); x[s:s + len(g)] += g * .5
    elif name == "SFX_Dragon_LevelUp":
        x = chord_bell([67, 69, 71, 74, 76, 79, 83], 1.6, step=.09) * .8
    elif name == "SFX_Dragon_EmberPuff":
        x = A.noise_burst(rng, .35, 250, 2500, attack=.01, release=.3) * np.exp(-np.arange(int(.35 * SR)) / (.12 * SR))
    elif name == "SFX_Dragon_Splash":
        x = A.sfx_splash(rng)
    elif name == "SFX_Dragon_Greet":
        a = creature(rng, rng.uniform(1100, 1300), rng.uniform(1500, 1700), .18)
        b = creature(rng, rng.uniform(700, 800), rng.uniform(900, 1000), .2)
        x = np.zeros(int(.6 * SR)); x[:len(a)] += a; s = int(.28 * SR); x[s:s + len(b)] += b
    elif name == "SFX_Plot_Select":
        x = tone(rng.uniform(300, 360), .2, [(1, 1, 1), (2.3, .5, .4), (4.1, .2, .2)], .06)
    elif name == "SFX_Habitat_Build":
        x = tone(90, .5, [(1, 1, 1), (1.5, .4, .5)], .12) + np.pad(A.sfx_rustle(rng, .4, 900, 5000, 2), (0, int(.1 * SR)))
    elif name == "SFX_Habitat_Upgrade":
        x = np.zeros(int(1.6 * SR))
        for k in range(3):
            h = tone(260, .15, [(1, 1, 1), (2.4, .5, .4)], .05); s = int(k * .2 * SR); x[s:s + len(h)] += h
        c = chord_bell([67, 71, 74], 1.0); x[int(.6 * SR):int(.6 * SR) + len(c)] += c * .6
    elif name == "SFX_Harvest_Pop":
        x = tone(rng.uniform(700, 820), .12, [(1, 1, 1), (2, .3, .5)], .03, attack=.001) + A.noise_burst(rng, .12, 2000, 7000) * .15
    elif name == "SFX_Veil_Dissolve":
        n = int(1.9 * SR)
        x = A.band(np.pad(rng.normal(size=n), 600), 300, 4000)[600:-600] * np.hanning(n) * .35
        c = chord_bell([55, 62, 67, 71, 74, 79], 1.7, step=.12); x[:len(c)] += c * .5
    elif name == "SFX_SunGate_Awaken":
        x = tone(73.4, 1.9, [(1, 1, 1), (2.01, .5, .7), (3.2, .25, .5)], .9, attack=.05)
        c = chord_bell([79, 83, 86], 1.4); x[int(.4 * SR):int(.4 * SR) + len(c)] += c * .6
    elif name == "SFX_Skill_Basic":
        x = A.noise_burst(rng, .22, 800, 6000, attack=.03, release=.12) * np.linspace(.3, 1, int(.22 * SR)) + np.pad(tone(160, .1, [(1, 1, 1)], .04), (int(.12 * SR), 0))[:int(.22 * SR)] * .5
    elif name == "SFX_Skill_Shield":
        x = chord_bell([76, 83, 88], 1.4, step=.04)
    elif name == "SFX_Skill_Heal":
        x = chord_bell([74, 79, 81, 86], 1.5, step=.15) * .6 + np.pad(A.sfx_rustle(rng, 1.2, 400, 2500, 2) * .4, (0, int(.3 * SR)))
    elif name == "SFX_Skill_Astral":
        x = np.zeros(int(1.6 * SR))
        for k in range(7):
            b = celesta(hz(rng.choice([86, 88, 91, 93])), .7); s = int(k * .13 * SR); x[s:s + len(b)] += b * .4
    elif name == "SFX_UI_WoodClick":
        x = tone(rng.uniform(520, 620), .09, [(1, 1, 1), (2.6, .3, .3)], .02, attack=.001)
    elif name == "SFX_UI_PageFlip":
        x = A.sfx_rustle(rng, .4, 1500, 7000, 2)
    elif name == "SFX_UI_ModalOpen":
        x = np.concatenate([A.noise_burst(rng, .2, 400, 2500) * .4, tone(420, .15, [(1, 1, 1), (2.4, .4, .3)], .04)])
    elif name == "SFX_UI_QuestClaim":
        x = np.zeros(int(1.0 * SR))
        for k in range(4):
            c = tone(rng.uniform(2200, 2800), .15, [(1, 1, 1), (2.7, .4, .4)], .05); s = int(k * .06 * SR); x[s:s + len(c)] += c * .4
        b = celesta(hz(rng.choice([79, 83, 86])), .7); x[int(.25 * SR):int(.25 * SR) + len(b)] += b * .6
    elif name == "SFX_UI_PlayerLevelUp":
        x = np.zeros(int(1.95 * SR))
        for k, ch in enumerate([[55, 59, 62, 67], [57, 62, 66, 69], [59, 62, 67, 71, 79]]):
            for m in ch:
                e = pluck(hz(m + 12), 1.2 if k < 2 else 1.3); s = int(k * .32 * SR); x[s:s + len(e)] += e * .3
    elif name == "SFX_UI_LockedTap":
        x = tone(rng.uniform(150, 175), .16, [(1, 1, 1), (2.2, .3, .3)], .05)
    else:
        raise KeyError(name)
    return A.limit(x / (np.max(np.abs(x)) + 1e-9) * 0.7, -3.0)


# id -> variants, mirrors Assets/Dravio/Scripts/Audio/SanctuarySfxCatalog.cs
SFX = [("SFX_Egg_Wiggle", 3), ("SFX_Egg_Hatch", 1), ("SFX_Dragon_PetPurr", 4), ("SFX_Dragon_Eat", 4),
       ("SFX_Dragon_LevelUp", 1), ("SFX_Dragon_EmberPuff", 3), ("SFX_Dragon_Splash", 3), ("SFX_Dragon_Greet", 3),
       ("SFX_Plot_Select", 3), ("SFX_Habitat_Build", 1), ("SFX_Habitat_Upgrade", 1), ("SFX_Harvest_Pop", 4),
       ("SFX_Veil_Dissolve", 1), ("SFX_SunGate_Awaken", 1), ("SFX_Skill_Basic", 4), ("SFX_Skill_Shield", 1),
       ("SFX_Skill_Heal", 1), ("SFX_Skill_Astral", 1), ("SFX_UI_WoodClick", 4), ("SFX_UI_PageFlip", 3),
       ("SFX_UI_ModalOpen", 1), ("SFX_UI_QuestClaim", 3), ("SFX_UI_PlayerLevelUp", 1), ("SFX_UI_LockedTap", 3)]


def variant_name(sfx_id, count, i):
    return sfx_id if count <= 1 else sfx_id + "_" + chr(ord("A") + i)


def generate(out_dir):
    manifest = os.path.join(out_dir, "PLACEHOLDERS.txt")
    pending = set()
    if os.path.isfile(manifest):
        with open(manifest, encoding="utf-8") as previous:
            pending = {line.strip() for line in previous if not line.startswith("#")}

    def needs_placeholder(sub, name):
        return name in pending or not os.path.exists(os.path.join(out_dir, sub, name + ".wav"))

    names = []
    for sub in ("Music", "Ambience", "Weather", "SFX"):
        os.makedirs(os.path.join(out_dir, sub), exist_ok=True)
    for i, (name, fn) in enumerate(STEMS.items()):
        if not needs_placeholder("Music", name):
            continue
        x = fn(np.random.default_rng(SEED + i))
        A.write_wav(os.path.join(out_dir, "Music", name + ".wav"), A.limit(A.to_rms(x, -22.0), -1.0))
        names.append(name)
    amb_n = int(AMB_SECONDS * SR)
    for i, (name, fn) in enumerate(list(AMBIENCE.items()) + list(WEATHER.items())):
        sub = "Weather" if name in WEATHER else "Ambience"
        if not needs_placeholder(sub, name):
            continue
        x = fn(np.random.default_rng(SEED + 100 + i), amb_n)
        A.write_wav(os.path.join(out_dir, sub, name + ".wav"), A.limit(A.to_rms(x, -26.0), -1.0))
        names.append(name)
    for j, (sfx_id, count) in enumerate(SFX):
        for i in range(count):
            clip = variant_name(sfx_id, count, i)
            if not needs_placeholder("SFX", clip):
                continue
            x = sfx(sfx_id, np.random.default_rng(SEED + 1000 + j * 10 + i))
            assert len(x) / SR < 2.0, clip + " must stay under 2 s"
            A.write_wav(os.path.join(out_dir, "SFX", clip + ".wav"), x)
            names.append(clip)
    with open(os.path.join(out_dir, "PLACEHOLDERS.txt"), "w", encoding="utf-8") as f:
        f.write("# Procedural placeholders from scripts/art/audio/living_world_audio.py.\n"
                "# Delete a line when the real file with that name replaces it, then run\n"
                "# Dravio > Công cụ > Audio > Build Living World Audio Bank.\n")
        for n in names:
            f.write(n + "\n")
    return names


if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(2)
    made = generate(sys.argv[1])
    print("wrote %d clips to %s" % (len(made), sys.argv[1]))
