"""Synthesize ice, shaker and billiards effects. See pours.py for the CC0 recordings.

From the project root, run python tools/audio/foley.py (NumPy and SciPy).
Output is mono PCM16, 48 kHz. Only ball_roll is a loop.
"""

from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, sosfilt


SR = 48000
TAU = 2 * np.pi
OUT = Path("output/audio-foley")


def times(length):
    return np.arange(round(length * SR)) / SR


def band(rng, t, lo, hi):
    sos = butter(2, [lo, hi], btype="bandpass", fs=SR, output="sos")
    x = sosfilt(sos, rng.normal(size=t.size))
    return x / x.std()


def add(x, start, event):
    i = round(start * SR)
    x[i:i + len(event)] += event[:len(x) - i]


def modes(t, resonances, pitch=1):
    return sum(gain * np.sin(TAU * pitch * hz * t) * np.exp(-t / decay)
               for hz, gain, decay in resonances)


def room(rng, x):
    # A small wood-lined room, with a few strong early reflections.
    t = times(.23)
    ir = band(rng, t, 250, 6400) * np.minimum(1, t * 45) * np.exp(-t / .039)
    ir *= .17 / np.linalg.norm(ir)
    for delay, gain in [(.0046, .13), (.0093, -.11), (.016, .07), (.021, -.055)]:
        ir[round(delay * SR)] += gain
    return x + fftconvolve(x, ir)[:len(x)]


def ice(rng, shaker):
    x = np.zeros_like(times(1.61 if shaker else 1.10))
    u = times(.51)
    if shaker:
        # Each reversal sends the ice into the other half of the tin.
        bursts = [.091, .259, .418, .568, .71, .859, 1.007,
                  1.154, 1.33]
        vessel = [(535, .29, .017), (1042, .21, .008), (2577, .17, .013),
                  (4219, .16, .016), (7322, .13, .01)]
    else:
        bursts = [.042, .238, .359, .527]
        vessel = [(904, .26, .013), (2275, .26, .097), (2300, .22, .071),
                  (5115, .15, .055), (8363, .14, .035)]
    for k, at in enumerate(bursts):
        gain = rng.uniform(.82, 1.09) * (.71 if shaker and k % 2 else 1)
        pitch = (1.12 if k % 2 else 1) if shaker else 1 - k * .021
        if shaker:
            whoosh = np.interp(u, [0, .046, .082, .096, .135, .18],
                               [0, .24, .83, 1, .31, 0])
            add(x, at - .09, gain * whoosh * (.19 * band(rng, u, 230, 1340)
                                               + .32 * band(rng, u, 3300, 14200)))
        for j in range(17 if shaker else 5):
            dt = 0 if j == 0 else rng.uniform(-.031 if shaker else .003, .093)
            click = modes(u, [(1220, .42, .007), (3150, .26, .011),
                              (6445, .27, .006)], rng.uniform(.73, 1.31))
            transient = .45 * band(rng, u, 550, 12200) * np.exp(-u / .0021)
            ring = modes(u, vessel, pitch)
            add(x, at + dt, gain * np.exp(-abs(dt) / .042) * (click + ring + transient))
    return x


def hit(rng):
    t = times(.2)
    # Short impulse exciting two nearly identical hard resin shells.
    shell = [(1235, .33, .003), (2522, .38, .0033), (4098, .24, .0025),
             (6111, .19, .0024), (8994, .11, .0018)]
    x = modes(t, shell) + .78 * modes(t, shell, 1.032)
    x += .72 * band(rng, t, 520, 12900) * np.exp(-t / .0014)
    x += .22 * band(rng, t, 1250, 5300) * np.exp(-t / .0053)
    # The slate and rail return a lower, softer thump.
    add(x, .00082, modes(t, [(354, .37, .008), (787, .43, .005)]))
    return x


def roll(rng):
    t = times(4)
    # Periodic spectral bands avoid a seam or a repeated fade on the felt.
    f = np.fft.rfftfreq(len(t), 1 / SR)

    def texture(center, spread):
        magnitude = np.exp(-.5 * ((f - center) / spread)**2)
        magnitude[0] = 0
        y = np.fft.irfft(magnitude * np.exp(1j * TAU * rng.random(len(f))))
        return y / y.std()

    pressure = 1 + .16 * texture(6, .5) + .067 * texture(19, 5)
    roughness = .58 * texture(275, 62) + .37 * texture(475, 121)
    roughness += .27 * texture(935, 281) + .082 * texture(2040, 590)
    return pressure * roughness + .34 * texture(127, 32)


def render(name, seed, generator, *args):
    rng = np.random.default_rng(seed)
    x = generator(rng, *args)
    if generator != roll:
        x = room(rng, x)
        x[:4] *= np.linspace(0, 1, 4)
        x[-960:] *= np.linspace(1, 0, 960)
    # Round off isolated peaks for more consistent perceived volume.
    x = np.tanh(x * 1.85 / np.max(np.abs(x))) * .88
    pcm = np.rint(32767 * x).astype(np.int16)
    wavfile.write(OUT / f"snd_{name}.wav", SR, pcm)
    print(f"{name:12} {len(x)/SR:.2f}s  RMS {10*np.log10(np.mean(x*x)):.1f} dBFS")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    render("shaker", 8003, ice, True)
    render("ice", 8005, ice, False)
    render("ball_hit", 8006, hit)
    render("ball_roll", 8007, roll)
