import numpy as np, wave, os, math

SR = 44100
OUT = r"D:\galagame\Game\Assets\Resources\Audio"
os.makedirs(OUT, exist_ok=True)

def note(n):  # midi -> freq
    return 440.0 * (2 ** ((n - 69) / 12.0))

def env(n, a=0.01, d=0.6, s=0.0, r=0.3, dur=None):
    t = np.arange(n) / SR
    dur = dur if dur else n / SR
    e = np.ones(n)
    ai = int(a * SR)
    di = int(d * SR)
    if ai > 0:
        e[:ai] = np.linspace(0, 1, ai)
    if di > 0 and ai + di < n:
        e[ai:ai + di] = np.linspace(1, max(s, 0.0001), di)
        e[ai + di:] = max(s, 0.0001)
    ri = int(r * SR)
    if ri > 0 and ri < n:
        e[-ri:] *= np.linspace(1, 0, ri)
    return e

def piano(freq, dur, amp=0.5):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = np.sin(2 * np.pi * freq * t) * 0.6
    w += np.sin(2 * np.pi * freq * 2 * t) * 0.18
    w += np.sin(2 * np.pi * freq * 3 * t) * 0.08
    w += np.sin(2 * np.pi * freq * 4 * t) * 0.04
    e = np.exp(-t * 2.2) * 0.85 + np.exp(-t * 9) * 0.15
    ai = min(int(0.008 * SR), n)
    if ai > 0:
        e[:ai] *= np.linspace(0, 1, ai)
    ri = min(int(0.25 * SR), n)
    e[-ri:] *= np.linspace(1, 0, ri)
    return w * e * amp

def pad(freq, dur, amp=0.2):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = np.sin(2 * np.pi * freq * t) * 0.5
    w += np.sin(2 * np.pi * freq * 1.005 * t) * 0.3
    w += np.sin(2 * np.pi * freq * 2 * t) * 0.12
    e = env(n, a=0.6, d=0.4, s=0.6, r=1.0)
    return w * e * amp

def pluck(freq, dur, amp=0.3):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = np.sin(2 * np.pi * freq * t) * 0.7 + np.sin(2 * np.pi * freq * 2 * t) * 0.2
    e = np.exp(-t * 6)
    return w * e * amp

def drum(dur=0.35, amp=0.5, low=70, high=180):
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = low + (high - low) * np.exp(-t * 30)
    ph = 2 * np.pi * np.cumsum(f) / SR
    w = np.sin(ph) * np.exp(-t * 9)
    w += (np.random.rand(n) * 2 - 1) * np.exp(-t * 30) * 0.15
    return w * amp

def add(buf, sig, at):
    i = int(at * SR)
    if i >= len(buf): return
    j = min(len(buf), i + len(sig))
    buf[i:j] += sig[:j - i]

def reverb(x, wet=0.28):
    out = x.copy()
    for d, g in [(0.031, 0.5), (0.053, 0.38), (0.079, 0.3), (0.113, 0.24), (0.157, 0.18), (0.211, 0.13)]:
        k = int(d * SR)
        y = np.zeros_like(x)
        if k < len(x):
            y[k:] = x[:-k] * g
        out += y
    # simple smoothing to darken
    ker = np.ones(9) / 9.0
    out = np.convolve(out, ker, mode='same')
    return x * (1 - wet) + out * wet * 0.7

def save(name, data, peak=0.82):
    data = np.asarray(data, dtype=np.float64)
    m = np.max(np.abs(data))
    if m > 1e-9:
        data = data / m * peak
    # fade in/out 20ms
    k = int(0.02 * SR)
    if len(data) > 2 * k:
        data[:k] *= np.linspace(0, 1, k)
        data[-k:] *= np.linspace(1, 0, k)
    pcm = (data * 32767).astype(np.int16)
    path = os.path.join(OUT, name)
    with wave.open(path, 'wb') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())
    print(name, len(pcm) / SR, "s", os.path.getsize(path) // 1024, "KB")

# ---------------- scales ----------------
MAJ = [0, 2, 4, 5, 7, 9, 11]
MIN = [0, 2, 3, 5, 7, 8, 10]
PENT = [0, 2, 4, 7, 9]

def scale_notes(root, scale, octs=2):
    out = []
    for o in range(octs):
        for s in scale:
            out.append(root + s + 12 * o)
    return out

# ---------------- 1. title ----------------
def make_title():
    dur = 72.0
    buf = np.zeros(int(dur * SR))
    # chord pad Am - F - C - G  (dreamy)
    prog = [(57, [0, 4, 7]), (53, [0, 4, 7]), (48, [0, 4, 7]), (55, [0, 4, 7])]
    for rep in range(6):
        for ci, (root, iv) in enumerate(prog):
            t0 = rep * 12 + ci * 3
            for k in iv:
                add(buf, pad(note(root + k), 3.2, 0.16), t0)
            add(buf, pad(note(root - 12), 3.2, 0.12), t0)
    # melody (piano) pentatonic-ish
    mel = [76, 79, 81, 79, 76, 74, 72, 74, 76, 79, 81, 84, 81, 79, 76, 74]
    for i in range(24):
        m = mel[i % len(mel)]
        add(buf, piano(note(m), 1.6, 0.34), i * 3 + 0.5)
        add(buf, piano(note(m - 12), 1.8, 0.16), i * 3 + 0.52)
    # sparkles
    for i in range(40):
        m = 88 + MAJ[i % 7]
        add(buf, pluck(note(m), 1.2, 0.09), i * 1.8 + (i % 3) * 0.4)
    return reverb(buf, 0.34)

# ---------------- 2. daily ----------------
def make_daily():
    dur = 64.0
    buf = np.zeros(int(dur * SR))
    prog = [(48, [0, 4, 7]), (55, [0, 4, 7]), (57, [0, 4, 7]), (53, [0, 4, 7])]
    bpm = 104
    beat = 60.0 / bpm
    bars = int(dur / (beat * 4)) + 1
    for b in range(bars):
        root, iv = prog[b % 4]
        t0 = b * 4 * beat
        # bass
        add(buf, pluck(note(root - 12), beat * 1.8, 0.34), t0)
        add(buf, pluck(note(root - 12), beat * 1.6, 0.26), t0 + 2 * beat)
        # chords stabs
        for k in iv:
            add(buf, pluck(note(root + k), beat * 1.2, 0.12), t0 + 1 * beat)
            add(buf, pluck(note(root + k), beat * 1.2, 0.10), t0 + 3 * beat)
        # soft hat
        for h in range(4):
            add(buf, drum(0.08, 0.05, 3000, 6000), t0 + h * beat)
    # melody
    mel = [72, 74, 76, 79, 76, 74, 72, 69, 72, 76, 79, 81, 79, 76, 74, 72]
    for i in range(int(dur / (beat * 2))):
        m = mel[i % len(mel)]
        add(buf, piano(note(m), beat * 1.9, 0.26), i * beat * 2 + 0.02)
    return reverb(buf, 0.2)

# ---------------- 3. sui ----------------
def make_sui():
    dur = 72.0
    buf = np.zeros(int(dur * SR))
    prog = [(53, [0, 4, 7, 11]), (48, [0, 4, 7, 11]), (55, [0, 4, 7, 11]), (50, [0, 4, 7, 10])]
    for rep in range(4):
        for ci, (root, iv) in enumerate(prog):
            t0 = rep * 16 + ci * 4
            for k in iv:
                add(buf, pad(note(root + k), 4.4, 0.13), t0)
            add(buf, pad(note(root - 12), 4.4, 0.1), t0)
    # gentle music box melody
    mel = [77, 81, 84, 81, 79, 77, 76, 74, 72, 74, 76, 77, 79, 81, 79, 77]
    for i in range(36):
        add(buf, pluck(note(mel[i % len(mel)]), 2.0, 0.2), i * 2.0)
        add(buf, pluck(note(mel[i % len(mel)] - 12), 2.2, 0.09), i * 2.0 + 0.05)
    # low piano anchors
    for i in range(12):
        add(buf, piano(note(53 - 12 + (0 if i % 2 == 0 else 2)), 3.0, 0.2), i * 6)
    return reverb(buf, 0.36)

# ---------------- 4. shio ----------------
def make_shio():
    dur = 64.0
    buf = np.zeros(int(dur * SR))
    bpm = 124
    beat = 60.0 / bpm
    prog = [(50, [0, 4, 7]), (57, [0, 4, 7]), (55, [0, 4, 7]), (52, [0, 4, 7])]
    bars = int(dur / (beat * 4)) + 1
    for b in range(bars):
        root, iv = prog[b % 4]
        t0 = b * 4 * beat
        for h in range(4):
            add(buf, drum(0.14, 0.28 if h % 2 == 0 else 0.16, 90, 200), t0 + h * beat)
        add(buf, pluck(note(root - 12), beat * 1.4, 0.32), t0)
        add(buf, pluck(note(root - 12 + 7), beat * 1.2, 0.24), t0 + 2 * beat)
        for k in iv:
            add(buf, pluck(note(root + k + 12), beat * 0.9, 0.1), t0 + 1 * beat)
            add(buf, pluck(note(root + k + 12), beat * 0.9, 0.09), t0 + 3 * beat)
        for h in range(8):
            add(buf, drum(0.05, 0.045, 4000, 8000), t0 + h * beat * 0.5)
    mel = [74, 78, 81, 83, 81, 78, 76, 74, 76, 78, 81, 78, 74, 72, 74, 76]
    for i in range(int(dur / beat)):
        if i % 2 == 0:
            add(buf, piano(note(mel[(i // 2) % len(mel)] + 12), beat * 1.8, 0.2), i * beat)
    return reverb(buf, 0.18)

# ---------------- 5. festival ----------------
def make_festival():
    dur = 64.0
    buf = np.zeros(int(dur * SR))
    bpm = 112
    beat = 60.0 / bpm
    # taiko pattern
    for b in range(int(dur / (beat * 2)) + 1):
        t0 = b * beat * 2
        add(buf, drum(0.4, 0.45, 55, 130), t0)
        add(buf, drum(0.3, 0.28, 70, 150), t0 + beat)
        add(buf, drum(0.2, 0.18, 120, 260), t0 + beat * 1.5)
    # shinobue-like melody
    mel = [69, 72, 74, 76, 74, 72, 69, 67, 69, 72, 76, 79, 76, 74, 72, 69]
    for i in range(int(dur / (beat * 1.5))):
        m = mel[i % len(mel)]
        n = int(beat * 1.4 * SR)
        t = np.arange(n) / SR
        w = np.sin(2 * np.pi * note(m) * t) + 0.3 * np.sin(2 * np.pi * note(m) * 2 * t)
        e = env(n, a=0.06, d=0.2, s=0.5, r=0.3)
        add(buf, w * e * 0.16, i * beat * 1.5)
    # bells
    for i in range(32):
        add(buf, pluck(note(84 + PENT[i % 5]), 0.9, 0.08), i * 2.0)
    return reverb(buf, 0.2)

# ---------------- 6. sad ----------------
def make_sad():
    dur = 76.0
    buf = np.zeros(int(dur * SR))
    prog = [(45, [0, 3, 7]), (41, [0, 3, 7]), (48, [0, 4, 7]), (43, [0, 4, 7])]
    for rep in range(5):
        for ci, (root, iv) in enumerate(prog):
            t0 = rep * 16 + ci * 4
            for k in iv:
                add(buf, pad(note(root + k), 5.0, 0.11), t0)
            add(buf, pad(note(root - 12), 5.0, 0.1), t0)
    mel = [72, 71, 69, 67, 69, 71, 72, 67, 65, 67, 69, 67]
    for i in range(24):
        add(buf, piano(note(mel[i % len(mel)]), 3.0, 0.24), i * 3.2)
    return reverb(buf, 0.4)

# ---------------- 7. sakura (emotional) ----------------
def make_sakura():
    dur = 80.0
    buf = np.zeros(int(dur * SR))
    prog = [(48, [0, 4, 7, 11]), (55, [0, 4, 7, 11]), (53, [0, 4, 7, 11]), (50, [0, 3, 7, 10])]
    for rep in range(4):
        for ci, (root, iv) in enumerate(prog):
            t0 = rep * 20 + ci * 5
            for k in iv:
                add(buf, pad(note(root + k), 5.6, 0.12), t0)
            add(buf, pad(note(root - 12), 5.6, 0.11), t0)
    mel = [79, 76, 74, 72, 74, 76, 79, 81, 79, 76, 74, 76]
    for i in range(32):
        add(buf, piano(note(mel[i % len(mel)] + 12), 2.6, 0.2), i * 2.5)
        add(buf, piano(note(mel[i % len(mel)]), 2.8, 0.12), i * 2.5 + 0.1)
    for i in range(20):
        add(buf, pluck(note(84 + MAJ[i % 7]), 1.6, 0.07), i * 3.6)
    return reverb(buf, 0.42)

# ---------------- 8. tension ----------------
def make_tension():
    dur = 60.0
    buf = np.zeros(int(dur * SR))
    t = np.arange(int(dur * SR)) / SR
    # low drone
    drone = np.sin(2 * np.pi * 55 * t) * 0.16 + np.sin(2 * np.pi * 55.6 * t) * 0.1
    buf += drone * (0.6 + 0.4 * np.sin(2 * np.pi * 0.05 * t))
    # sparse piano
    notes = [60, 63, 65, 58, 60, 63, 51, 55]
    for i in range(30):
        add(buf, piano(note(notes[i % len(notes)] + 12), 2.4, 0.2), i * 1.9)
    # heartbeat-ish
    for i in range(30):
        add(buf, drum(0.16, 0.2, 45, 90), i * 2.0)
        add(buf, drum(0.14, 0.13, 45, 90), i * 2.0 + 0.22)
    return reverb(buf, 0.3)

# ---------------- SE ----------------
def make_se():
    # click
    n = int(0.09 * SR); t = np.arange(n) / SR
    w = np.sin(2 * np.pi * 1200 * t) * np.exp(-t * 60) * 0.5
    save("click.wav", w)
    # select
    buf = np.zeros(int(0.5 * SR))
    add(buf, piano(note(84), 0.5, 0.4), 0)
    add(buf, piano(note(91), 0.5, 0.3), 0.06)
    save("select.wav", reverb(buf, 0.2))
    # heartbeat
    buf = np.zeros(int(1.2 * SR))
    add(buf, drum(0.2, 0.5, 40, 80), 0)
    add(buf, drum(0.18, 0.32, 40, 80), 0.26)
    save("heartbeat.wav", buf)
    # chime
    buf = np.zeros(int(2.2 * SR))
    for k in [0, 7, 12, 19]:
        add(buf, pluck(note(76 + k), 2.0, 0.16), k * 0.01)
    save("chime.wav", reverb(buf, 0.4))
    # door / page
    n = int(0.25 * SR); t = np.arange(n) / SR
    noise = np.random.rand(n) * 2 - 1
    w = noise * np.exp(-t * 18) * 0.35
    save("page.wav", w)

save("title.wav", make_title())
save("daily.wav", make_daily())
save("sui.wav", make_sui())
save("shio.wav", make_shio())
save("festival.wav", make_festival())
save("sad.wav", make_sad())
save("sakura.wav", make_sakura())
save("tension.wav", make_tension())
make_se()
print("ALL DONE")
