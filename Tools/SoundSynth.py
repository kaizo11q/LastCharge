"""Procedural sound effects and music for Last Charge (all original, generated from math)."""
import numpy as np
from scipy import signal
from scipy.io import wavfile
import os, sys

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def env(n, a=0.005, d=0.1, s=0.0, r=0.1, dur=None):
    """ADSR envelope of length n samples."""
    total = n / SR
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    s_n = max(0, n - a_n - d_n - r_n)
    e = np.concatenate([
        np.linspace(0, 1, a_n, endpoint=False),
        np.linspace(1, s, d_n, endpoint=False),
        np.full(s_n, s),
        np.linspace(s, 0, r_n),
    ])
    return np.pad(e, (0, max(0, n - len(e))))[:n]


def exp_env(n, tau):
    return np.exp(-np.arange(n) / SR / tau)


def sweep_phase(f0, f1, dur, curve="exp"):
    t = t_axis(dur)
    if curve == "exp":
        f = f0 * (f1 / f0) ** (t / dur)
    else:
        f = f0 + (f1 - f0) * t / dur
    return 2 * np.pi * np.cumsum(f) / SR


def saw(phase):
    return 2 * ((phase / (2 * np.pi)) % 1.0) - 1


def square(phase, duty=0.5):
    return np.where((phase / (2 * np.pi)) % 1.0 < duty, 1.0, -1.0)


def tri(phase):
    return 2 * np.abs(saw(phase)) - 1


def lp(x, fc, order=2):
    b, a = signal.butter(order, min(fc, SR * 0.45) / (SR / 2), "low")
    return signal.lfilter(b, a, x)


def hp(x, fc, order=2):
    b, a = signal.butter(order, fc / (SR / 2), "high")
    return signal.lfilter(b, a, x)


def bp(x, lo, hi, order=2):
    b, a = signal.butter(order, [lo / (SR / 2), min(hi, SR * 0.45) / (SR / 2)], "band")
    return signal.lfilter(b, a, x)


def sweep_lp(x, f0, f1):
    """Time-varying low-pass via short blocks (cheap but fine for SFX)."""
    out = np.zeros_like(x)
    block = 256
    n_blocks = int(np.ceil(len(x) / block))
    zi = None
    for i in range(n_blocks):
        frac = i / max(1, n_blocks - 1)
        fc = f0 * (f1 / f0) ** frac
        b, a = signal.butter(2, min(fc, SR * 0.45) / (SR / 2), "low")
        if zi is None:
            zi = signal.lfilter_zi(b, a) * 0
        seg = x[i * block:(i + 1) * block]
        y, zi = signal.lfilter(b, a, seg, zi=zi)
        out[i * block:(i + 1) * block] = y
    return out


def noise(n):
    return rng.uniform(-1, 1, n)


def reverb(x, mix=0.25, decay=0.5, size=1.0):
    """Small Schroeder reverb."""
    combs = [int(SR * d * size) for d in (0.0297, 0.0371, 0.0411, 0.0437)]
    tail = int(SR * 1.5)
    y = np.pad(x, (0, tail))
    wet = np.zeros_like(y)
    for d in combs:
        g = decay ** (d / (SR * 0.03))
        b = np.zeros(d + 1); b[0] = 1
        a = np.zeros(d + 1); a[0] = 1; a[d] = -g * 0.84
        wet += signal.lfilter(b, a, y)
    for d in (int(SR * 0.005), int(SR * 0.0017)):
        g = 0.7
        b = np.zeros(d + 1); b[0] = -g; b[d] = 1
        a = np.zeros(d + 1); a[0] = 1; a[d] = -g
        wet = signal.lfilter(b, a, wet)
    wet /= len(combs)
    return y * (1 - mix) + wet * mix


def delay(x, time, fb=0.35, mix=0.3, tail=1.0):
    d = int(SR * time)
    y = np.pad(x, (0, int(SR * tail)))
    b = np.zeros(d + 1); b[0] = 1
    a = np.zeros(d + 1); a[0] = 1; a[d] = -fb
    wet = signal.lfilter(b, a, np.concatenate([np.zeros(d), y[:-d]]))
    return y + wet * mix


def trim_tail(x, thresh=1e-4):
    idx = np.where(np.abs(x) > thresh)[0]
    return x[: idx[-1] + 1] if len(idx) else x


def save(name, x, peak=0.89, fade=0.01):
    x = np.asarray(x, dtype=np.float64)
    x = hp(x, 20)                      # remove DC offset
    x = trim_tail(x)
    fi = int(SR * 0.003)               # tiny fade-in: no click at the start
    x[:fi] *= np.linspace(0, 1, fi)
    f = int(SR * fade)
    if len(x) > 2 * f:
        x[-f:] *= np.linspace(1, 0, f)
    m = np.max(np.abs(x)) or 1
    x = x / m * peak
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))
    print(f"{name}: {len(x) / SR:.2f}s")


def save_loop(name, x, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    x = x - np.mean(x)                 # remove DC offset (keeps the loop seamless)
    m = np.max(np.abs(x)) or 1
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x / m * peak * 32767).astype(np.int16))
    print(f"{name} (loop): {len(x) / SR:.2f}s")


def note(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


# ======================================================================
# SOUND EFFECTS
# ======================================================================

def sfx_dash():
    dur = 0.32
    n = int(SR * dur)
    x = noise(n)
    # band-pass that sweeps up then down = air whoosh
    out = np.zeros(n)
    block = 256
    for i in range(0, n, block):
        frac = i / n
        center = 600 + 3200 * np.sin(np.pi * frac) ** 1.5
        seg = bp(x[max(0, i - 512):i + block], center * 0.6, center * 1.6)[-min(block, n - i):]
        out[i:i + block] = seg
    e = env(n, a=0.02, d=0.12, s=0.35, r=0.18)
    zap = np.sin(sweep_phase(300, 900, dur)) * exp_env(n, 0.05) * 0.25
    return reverb(out * e + zap, mix=0.15)


def sfx_jump():
    dur = 0.18
    n = int(SR * dur)
    x = 0.6 * np.sin(sweep_phase(220, 520, dur)) + 0.2 * tri(sweep_phase(440, 1040, dur))
    return x * env(n, a=0.003, d=0.05, s=0.5, r=0.12)


def sfx_explosion():
    dur = 0.9
    n = int(SR * dur)
    boom = np.sin(sweep_phase(110, 35, dur)) * exp_env(n, 0.18)
    crack = sweep_lp(noise(n), 8000, 300) * exp_env(n, 0.22)
    crackle = (rng.random(n) > 0.997) * rng.uniform(-1, 1, n)
    crackle = hp(crackle, 2000) * exp_env(n, 0.3) * 3
    zap = saw(sweep_phase(1400, 120, 0.25)) * exp_env(int(SR * 0.25), 0.06)
    zap = np.pad(lp(zap, 3000), (0, n - len(zap)))
    x = boom * 1.0 + crack * 0.8 + crackle * 0.5 + zap * 0.35
    x = np.tanh(x * 1.8)
    return reverb(x, mix=0.2, size=1.3)


def sfx_player_hit():
    dur = 0.35
    n = int(SR * dur)
    buzz = square(sweep_phase(520, 90, dur), 0.3)
    buzz = lp(buzz, 2500) * exp_env(n, 0.12)
    static = bp(noise(n), 1500, 6000) * exp_env(n, 0.06)
    thud = np.sin(sweep_phase(160, 60, dur)) * exp_env(n, 0.08)
    am = 0.6 + 0.4 * square(2 * np.pi * 30 * t_axis(dur))
    return np.tanh((buzz * am * 0.8 + static * 0.5 + thud) * 1.5)


def sfx_core_pickup():
    # quick rising arpeggio with bell-ish partials
    notes = [76, 81, 88]  # E5 A5 E6
    step = 0.06
    total = int(SR * (step * len(notes) + 0.5))
    x = np.zeros(total)
    for i, m in enumerate(notes):
        f = note(m)
        d = 0.45
        n = int(SR * d)
        t = t_axis(d)
        tone = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 2.0 * t) + 0.12 * np.sin(2 * np.pi * f * 3.01 * t)
        tone *= exp_env(n, 0.12) * env(n, a=0.002, d=0.0, s=1.0, r=0.05)
        s = int(SR * step * i)
        x[s:s + n] += tone[: total - s]
    shimmer = np.sin(sweep_phase(1200, 4000, 0.35)) * exp_env(int(SR * 0.35), 0.1) * 0.15
    x[: len(shimmer)] += shimmer
    return reverb(x, mix=0.3)


def sfx_shield_block():
    dur = 0.7
    n = int(SR * dur)
    t = t_axis(dur)
    partials = [(520, 1.0), (1311, 0.6), (2120, 0.45), (3390, 0.3), (4700, 0.2)]
    x = sum(a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * exp_env(n, 0.25 / (1 + k * 0.6))
            for k, (f, a) in enumerate(partials))
    hit = bp(noise(n), 2000, 8000) * exp_env(n, 0.015)
    wobble = 1 + 0.15 * np.sin(2 * np.pi * 9 * t)
    return reverb((x * wobble + hit * 0.8) * 0.8, mix=0.3)


def sfx_rage_activate():
    dur = 1.4
    n = int(SR * dur)
    t = t_axis(dur)
    ph = sweep_phase(55, 220, dur * 0.7)
    ph = np.concatenate([ph, ph[-1] + 2 * np.pi * 220 * np.arange(1, n - len(ph) + 1) / SR])
    body = sum(saw(ph * k + d) / k for k, d in ((1, 0), (1.005, 1), (2, 2), (2.01, 3)))
    body = sweep_lp(body, 300, 4500)
    roar = sweep_lp(noise(n), 500, 5000) * 0.6
    e = env(n, a=0.5, d=0.3, s=0.7, r=0.5)
    burst_n = int(SR * 0.5)
    burst = np.zeros(n)
    s = int(SR * 0.75)
    burst[s:s + burst_n] = (np.sin(sweep_phase(90, 40, 0.5)) + sweep_lp(noise(burst_n), 6000, 400)) * exp_env(burst_n, 0.15)
    x = np.tanh((body * 0.6 + roar * 0.5) * e * 1.6 + burst * 1.2)
    return reverb(x, mix=0.25, size=1.4)


def sfx_rage_loop():
    # seamless 2s loop: every frequency completes whole cycles in the loop length
    dur = 2.0
    n = int(SR * dur)
    t = t_axis(dur)
    hum = (np.sin(2 * np.pi * 55 * t) + 0.5 * np.sin(2 * np.pi * 110 * t) +
           0.3 * saw(2 * np.pi * 165 * t))
    hum = lp(np.tile(hum, 3), 900)[n:2 * n]
    pulse = 0.75 + 0.25 * np.sin(2 * np.pi * 4 * t)
    fire = lp(hp(np.tile(noise(n), 3), 300), 3500)[n:2 * n]
    flicker = 0.7 + 0.3 * np.sin(2 * np.pi * 7 * t) * np.sin(2 * np.pi * 3 * t)
    crackle = (rng.random(n) > 0.998) * rng.uniform(-1, 1, n)
    crackle = np.tile(crackle, 3)
    crackle = hp(crackle, 3000)[n:2 * n] * 4
    x = hum * pulse * 0.6 + fire * flicker * 0.5 + crackle * 0.4
    return x


def sfx_beep():
    dur = 0.16
    n = int(SR * dur)
    t = t_axis(dur)
    x = np.sin(2 * np.pi * 880 * t) + 0.2 * square(2 * np.pi * 880 * t)
    return lp(x, 5000) * env(n, a=0.003, d=0.02, s=0.8, r=0.08)


def sfx_go():
    dur = 0.55
    n = int(SR * dur)
    t = t_axis(dur)
    x = (np.sin(2 * np.pi * 1320 * t) + 0.5 * np.sin(2 * np.pi * 1760 * t) + 0.3 * saw(2 * np.pi * 660 * t))
    x = lp(x, 6000) * env(n, a=0.003, d=0.08, s=0.6, r=0.3)
    return reverb(x, mix=0.25)


def chord_sting(notes, dur, step=0.07, wave="saw", decay=0.35, bright=4000):
    total = int(SR * (dur + step * len(notes)))
    x = np.zeros(total)
    for i, m in enumerate(notes):
        f = note(m)
        n = int(SR * dur)
        t = t_axis(dur)
        if wave == "saw":
            tone = saw(2 * np.pi * f * t) + saw(2 * np.pi * f * 1.004 * t)
            tone = lp(tone, bright)
        else:
            tone = np.sin(2 * np.pi * f * t) + 0.3 * np.sin(4 * np.pi * f * t)
        tone *= exp_env(n, decay) * env(n, a=0.004, d=0, s=1, r=0.1)
        s = int(SR * step * i)
        x[s:s + n] += tone[: total - s]
    return x


def sfx_trial_complete():
    x = chord_sting([69, 73, 76, 81], 0.9, step=0.08, decay=0.4)
    return reverb(x, mix=0.3)


def sfx_door():
    dur = 1.0
    n = int(SR * dur)
    hiss = bp(noise(n), 800, 7000) * env(n, a=0.05, d=0.3, s=0.3, r=0.5)
    clunk_n = int(SR * 0.25)
    clunk = (np.sin(sweep_phase(140, 50, 0.25)) + 0.5 * lp(noise(clunk_n), 1500)) * exp_env(clunk_n, 0.06)
    x = hiss * 0.5
    x[:clunk_n] += clunk
    servo = lp(square(sweep_phase(180, 260, dur), 0.4), 1200) * env(n, a=0.05, d=0.2, s=0.2, r=0.4) * 0.15
    return reverb(x + servo, mix=0.2)


def sfx_win():
    a = chord_sting([69, 73, 76], 0.5, step=0.1, decay=0.25)
    b = chord_sting([74, 78, 81], 0.5, step=0.1, decay=0.25)
    c = chord_sting([69, 76, 81, 85, 88], 1.8, step=0.06, decay=0.8)
    x = np.zeros(int(SR * 3.2))
    for s, part in ((0.0, a), (0.45, b), (0.9, c)):
        i = int(SR * s)
        x[i:i + len(part)] += part[: len(x) - i]
    return reverb(x, mix=0.35, size=1.3)


def sfx_lose():
    # power-down: pitch falls like a dying battery
    dur = 1.8
    n = int(SR * dur)
    ph = sweep_phase(440, 55, dur)
    x = saw(ph) + saw(ph * 1.5) * 0.5 + np.sin(ph * 0.5)
    x = sweep_lp(x, 4000, 200) * env(n, a=0.01, d=0.2, s=0.8, r=0.6)
    stutter = 1 - 0.5 * (np.sin(2 * np.pi * np.cumsum(np.linspace(6, 2, n)) / SR) > 0.6)
    return reverb(x * stutter, mix=0.3)


def sfx_low_battery():
    one = sfx_beep_at(1046, 0.09)
    gap = np.zeros(int(SR * 0.06))
    return np.concatenate([one, gap, one])


def sfx_beep_at(freq, dur):
    n = int(SR * dur)
    t = t_axis(dur)
    x = square(2 * np.pi * freq * t, 0.5)
    return lp(x, 3500) * env(n, a=0.002, d=0.01, s=0.8, r=0.03)


def sfx_click():
    dur = 0.06
    n = int(SR * dur)
    t = t_axis(dur)
    x = np.sin(2 * np.pi * 1800 * t) * exp_env(n, 0.012) + hp(noise(n), 4000) * exp_env(n, 0.004) * 0.5
    return x


def sfx_drone_hum():
    # seamless 1s loop: motor buzz + propeller chop
    dur = 1.0
    n = int(SR * dur)
    t = t_axis(dur)
    motor = saw(2 * np.pi * 140 * t) + 0.6 * saw(2 * np.pi * 141 * t) + 0.4 * np.sin(2 * np.pi * 70 * t)
    motor = lp(np.tile(motor, 3), 1400)[n:2 * n]
    chop = 0.65 + 0.35 * np.sin(2 * np.pi * 28 * t)
    air = lp(hp(np.tile(noise(n), 3), 400), 2500)[n:2 * n] * 0.35
    return (motor * 0.6 + air) * chop


# ======================================================================
# MUSIC
# ======================================================================

def kick(dur=0.35):
    n = int(SR * dur)
    return np.tanh(np.sin(sweep_phase(150, 42, dur)) * exp_env(n, 0.12) * 2.0) + lp(noise(n), 3000) * exp_env(n, 0.004) * 0.3


def snare(dur=0.25):
    n = int(SR * dur)
    t = t_axis(dur)
    tone = np.sin(2 * np.pi * 185 * t) * exp_env(n, 0.04)
    body = bp(noise(n), 1200, 8000) * exp_env(n, 0.07)
    return tone * 0.5 + body


def hat(dur=0.06, open_=False):
    n = int(SR * (0.25 if open_ else dur))
    return hp(noise(n), 7000) * exp_env(n, 0.09 if open_ else 0.015)


def add(buf, sig, pos, gain=1.0):
    i = int(pos * SR)
    if i >= len(buf):
        return
    end = min(len(buf), i + len(sig))
    buf[i:end] += sig[: end - i] * gain


def wrap_tail(full, loop_len):
    """Fold the reverb/delay tail back onto the start so the loop is seamless."""
    out = full[:loop_len].copy()
    tail = full[loop_len:]
    while len(tail):
        k = min(len(tail), loop_len)
        out[:k] += tail[:k]
        tail = tail[k:]
    return out


def music_game():
    bpm = 120
    beat = 60 / bpm
    bars = 16
    loop_len = int(SR * bars * 4 * beat)
    pad_len = loop_len + SR * 3
    drums = np.zeros(pad_len)
    bass = np.zeros(pad_len)
    arp = np.zeros(pad_len)
    pad = np.zeros(pad_len)

    # A minor: Am  F  C  G  (each 2 bars), played twice
    chords = [(57, [57, 60, 64]), (53, [53, 57, 60]), (48, [48, 52, 55]), (55, [55, 59, 62])]
    for bar in range(bars):
        root, tones = chords[(bar // 2) % 4]
        t0 = bar * 4 * beat
        section_b = bar >= 8
        # drums
        for b in range(4):
            add(drums, kick(), t0 + b * beat, 1.0)
            if b in (1, 3):
                add(drums, snare(), t0 + b * beat, 0.55 if section_b else 0.4)
            for h in range(2):
                add(drums, hat(open_=(h == 1 and b == 3)), t0 + b * beat + h * beat / 2, 0.15)
            if section_b:
                add(drums, hat(), t0 + b * beat + beat / 4, 0.07)
                add(drums, hat(), t0 + b * beat + 3 * beat / 4, 0.07)
        # bass: driving 8th notes with octave jumps
        for i in range(8):
            f = note(root - 12 + (12 if i % 4 == 3 else 0))
            d = beat / 2 * 0.9
            n = int(SR * d)
            ph = 2 * np.pi * f * t_axis(d)
            tone = saw(ph) + 0.5 * square(ph * 0.5)
            tone = sweep_lp(tone, 1800, 250) * env(n, a=0.003, d=0.1, s=0.6, r=0.05)
            add(bass, tone, t0 + i * beat / 2, 0.55)
        # arp: 16th notes over chord tones (only in second half, and quieter in first)
        pattern = [0, 1, 2, 1, 0, 2, 1, 2]
        for i in range(16):
            m = tones[pattern[i % 8]] + 12 + (12 if i % 8 == 6 else 0)
            d = beat / 4 * 0.8
            n = int(SR * d)
            ph = 2 * np.pi * note(m) * t_axis(d)
            tone = lp(square(ph, 0.25), 3500) * exp_env(n, 0.06)
            add(arp, tone, t0 + i * beat / 4, 0.22 if section_b else 0.12)
        # pad: detuned saws, held for 2 bars
        if bar % 2 == 0:
            d = 8 * beat
            n = int(SR * d)
            t = t_axis(d)
            tone = sum(saw(2 * np.pi * note(m) * dt * t) for m in tones for dt in (0.997, 1.003))
            tone = lp(tone, 1400) * env(n, a=0.6, d=0.5, s=0.8, r=1.2)
            add(pad, tone, t0, 0.08)

    arp = delay(arp, beat * 0.75, fb=0.35, mix=0.35, tail=0)[:pad_len]
    pad = reverb(pad, mix=0.5, size=1.5)[:pad_len]
    mix = drums * 0.9 + bass * 0.9 + arp + pad
    mix = np.tanh(mix * 1.1)
    return wrap_tail(mix, loop_len)


def music_menu():
    # slow, dark ambient: Am - F - Dm - E, 6 s per chord
    chord_len = 6.0
    chords = [[45, 57, 60, 64], [41, 53, 57, 60], [38, 50, 53, 57], [40, 52, 56, 59]]
    loop_len = int(SR * chord_len * len(chords))
    buf = np.zeros(loop_len + SR * 6)
    bells = np.zeros_like(buf)
    for i, tones in enumerate(chords):
        t0 = i * chord_len
        d = chord_len + 2.0
        n = int(SR * d)
        t = t_axis(d)
        tone = np.zeros(n)
        for m in tones:
            for dt in (0.996, 1.0, 1.004):
                tone += saw(2 * np.pi * note(m) * dt * t + rng.uniform(0, 6))
        lfo = 900 + 500 * np.sin(2 * np.pi * 0.12 * t)
        tone = lp(tone, 1100) * (0.8 + 0.2 * lfo / 1400)
        tone *= env(n, a=1.8, d=0.5, s=0.85, r=2.2)
        add(buf, tone, t0, 0.07)
        # slow bell melody
        for k, m in enumerate([tones[1] + 12, tones[2] + 12, tones[3] + 12, tones[2] + 24]):
            bd = 2.5
            bn = int(SR * bd)
            bt = t_axis(bd)
            f = note(m)
            bell = (np.sin(2 * np.pi * f * bt) + 0.4 * np.sin(2 * np.pi * f * 2.76 * bt) * exp_env(bn, 0.3))
            bell *= exp_env(bn, 0.7)
            add(bells, bell, t0 + k * 1.5, 0.12)
    bells = delay(bells, 0.75, fb=0.45, mix=0.4, tail=0)[:len(buf)]
    mix = reverb(buf + bells, mix=0.45, size=1.8)
    return wrap_tail(mix, loop_len)


if __name__ == "__main__":
    save("Dash", sfx_dash())
    save("Jump", sfx_jump(), peak=0.6)
    save("DroneExplode", sfx_explosion())
    save("PlayerHit", sfx_player_hit())
    save("CorePickup", sfx_core_pickup())
    save("ShieldBlock", sfx_shield_block())
    save("RageActivate", sfx_rage_activate())
    save_loop("RageLoop", sfx_rage_loop(), peak=0.7)
    save("CountdownBeep", sfx_beep(), peak=0.7)
    save("Go", sfx_go())
    save("TrialComplete", sfx_trial_complete())
    save("DoorOpen", sfx_door())
    save("Win", sfx_win())
    save("Lose", sfx_lose())
    save("LowBattery", sfx_low_battery(), peak=0.6)
    save("UIClick", sfx_click(), peak=0.6)
    save_loop("DroneHum", sfx_drone_hum(), peak=0.7)
    save_loop("MusicGame", music_game(), peak=0.8)
    save_loop("MusicMenu", music_menu(), peak=0.8)
