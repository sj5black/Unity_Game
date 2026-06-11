"""Generate casual placeholder WAV files for Jump Game."""
import math
import struct
import wave
from pathlib import Path

SAMPLE_RATE = 44100
OUT_DIR = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "Audio"


def clamp(v, lo=-1.0, hi=1.0):
    return max(lo, min(hi, v))


def write_wav(name, samples):
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / name
    with wave.open(str(path), "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        frames = bytearray()
        for s in samples:
            frames += struct.pack("<h", int(clamp(s) * 32767))
        wf.writeframes(frames)
    print("wrote", path)


def sine(freq, t, amp=1.0):
    return amp * math.sin(2.0 * math.pi * freq * t)


def env_adsr(t, attack, decay, sustain, release, note_len):
    if t < attack:
        return t / attack
    if t < attack + decay:
        return 1.0 - (1.0 - sustain) * ((t - attack) / decay)
    if t < note_len - release:
        return sustain
    if t < note_len:
        return sustain * (1.0 - (t - (note_len - release)) / release)
    return 0.0


def tone(freq, duration, amp=0.35, wave_fn=sine):
    n = int(SAMPLE_RATE * duration)
    out = []
    for i in range(n):
        t = i / SAMPLE_RATE
        e = env_adsr(t, 0.01, 0.08, 0.65, 0.12, duration)
        out.append(wave_fn(freq, t, amp) * e)
    return out


def mix(*tracks):
    length = max(len(t) for t in tracks)
    out = [0.0] * length
    for tr in tracks:
        for i, v in enumerate(tr):
            out[i] += v
    peak = max(abs(v) for v in out) or 1.0
    if peak > 0.95:
        out = [v * 0.95 / peak for v in out]
    return out


def silence(duration):
    return [0.0] * int(SAMPLE_RATE * duration)


def generate_bgm():
    # C major pentatonic casual loop (~8s @ 108 BPM)
    melody = [
        (523.25, 0.28), (587.33, 0.28), (659.25, 0.28), (783.99, 0.42),
        (659.25, 0.28), (587.33, 0.28), (523.25, 0.42), (392.00, 0.28),
        (440.00, 0.28), (523.25, 0.56), (440.00, 0.28), (392.00, 0.42),
        (349.23, 0.28), (392.00, 0.28), (440.00, 0.28), (523.25, 0.56),
    ]
    lead = []
    for freq, dur in melody * 2:
        lead += tone(freq, dur, amp=0.22)

    bass_notes = [(130.81, 0.56), (146.83, 0.56), (164.81, 0.56), (196.00, 0.56)] * 4
    bass = []
    for freq, dur in bass_notes:
        bass += tone(freq, dur, amp=0.14, wave_fn=lambda f, t, a: sine(f, t, a) * 0.7 + sine(f * 2, t, a * 0.2))

    # soft pad chords
    pad = []
    chords = [(261.63, 329.63, 392.00, 1.12), (220.00, 277.18, 329.63, 1.12)] * 4
    for f1, f2, f3, dur in chords:
        n = int(SAMPLE_RATE * dur)
        for i in range(n):
            t = i / SAMPLE_RATE
            e = env_adsr(t, 0.2, 0.3, 0.35, 0.5, dur)
            s = (sine(f1, t, 0.05) + sine(f2, t, 0.04) + sine(f3, t, 0.03)) * e
            pad.append(s)

    track = mix(lead, bass, pad)
    write_wav("bgm_casual.wav", track)


def generate_jump():
    samples = []
    n = int(SAMPLE_RATE * 0.18)
    for i in range(n):
        t = i / SAMPLE_RATE
        freq = 320 + 420 * (t / 0.18)
        e = (1.0 - t / 0.18) ** 1.5
        samples.append(sine(freq, t, 0.45) * e + sine(freq * 1.5, t, 0.12) * e)
    write_wav("sfx_jump.wav", samples)


def generate_land():
    samples = []
    n = int(SAMPLE_RATE * 0.12)
    for i in range(n):
        t = i / SAMPLE_RATE
        e = (1.0 - t / 0.12) ** 2
        samples.append(sine(180 - 80 * t, t, 0.35) * e + sine(90, t, 0.2) * e)
    write_wav("sfx_land.wav", samples)


def generate_footstep():
    samples = []
    n = int(SAMPLE_RATE * 0.07)
    for i in range(n):
        t = i / SAMPLE_RATE
        e = (1.0 - t / 0.07) ** 3
        noise = math.sin(t * 9000) * 0.08
        samples.append((sine(240, t, 0.12) + noise) * e)
    write_wav("sfx_footstep.wav", samples)


def generate_health_pickup():
    # Ascending rainbow chime for HP recovery.
    notes = [
        (523.25, 0.1), (659.25, 0.1), (783.99, 0.1), (1046.50, 0.18),
    ]
    lead = []
    for freq, dur in notes:
        lead += tone(freq, dur, amp=0.3)

    shimmer = []
    n = int(SAMPLE_RATE * 0.42)
    for i in range(n):
        t = i / SAMPLE_RATE
        e = (1.0 - t / 0.42) ** 1.4
        shimmer.append(
            sine(1567.98, t, 0.08) * e
            + sine(2093.00, t, 0.05) * e
            + sine(t * 6200, t, 0.03) * e
        )

    track = mix(lead, shimmer)
    write_wav("sfx_health_pickup.wav", track)


def generate_victory():
    notes = [
        (523.25, 0.18), (659.25, 0.18), (783.99, 0.18), (1046.50, 0.42),
        (987.77, 0.16), (1046.50, 0.16), (1174.66, 0.16), (1318.51, 0.65),
    ]
    lead = []
    for freq, dur in notes:
        lead += tone(freq, dur, amp=0.28)

    harmony = []
    for freq, dur in notes[:4]:
        harmony += tone(freq * 0.5, dur, amp=0.12)

    tail = tone(1046.50, 0.9, amp=0.2) + tone(1318.51, 0.9, amp=0.14)
    track = mix(lead, harmony, tail)
    write_wav("music_victory.wav", track)


if __name__ == "__main__":
    generate_bgm()
    generate_jump()
    generate_land()
    generate_footstep()
    generate_health_pickup()
    generate_victory()
    print("Done.")
