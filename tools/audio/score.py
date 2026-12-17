"""Render the two original Cushion Challenge loops. Python, numpy, scipy, ffmpeg."""
from pathlib import Path
import subprocess
import numpy as np
from numpy import pi, sin, exp
from scipy.signal import butter, sosfilt, fftconvolve

SR = 48000
OUT = Path("output/audio-music")
# Root, four electric piano voices, and a short melodic answer in MIDI notes.
# The last note of each bass phrase leads back into the following root.
RIVER = [
    (41, 52, 57, 60, 67, (76, 72, 69, 67)),  # Fmaj9
    (40, 50, 55, 60, 64, (67, 72, 74)),
    (38, 53, 57, 60, 64, (76, 77, 76, 72)),
    (36, 52, 55, 59, 62, (71, 67)),
    (34, 53, 57, 60, 62, (69, 72, 77, 81)),
    (33, 52, 55, 60, 64, (79, 76, 72)),
    (31, 50, 53, 57, 58, (74, 69, 70, 67)),
    (36, 52, 55, 58, 62, (64, 67, 69, 70)),
]
FELT = [
    (38, 53, 60, 64, 69, (69, 72, 76, 74, 69)),  # Dm9
    (43, 53, 59, 64, 69, (71, 69, 67)),
    (36, 52, 59, 62, 67, (64, 67, 71, 72, 74)),
    (33, 55, 58, 61, 64, (76, 73, 70, 69)),
    (38, 53, 57, 60, 64, (69, 72, 76, 77, 81)),
    (43, 53, 59, 62, 64, (79, 76, 74)),
    (36, 52, 57, 62, 67, (72, 69, 67, 64)),
    (33, 55, 58, 61, 64, (64, 67, 70, 73)),
]
BRIDGE = [
    (34, 53, 57, 60, 62, (77, 74, 72)),
    (39, 55, 61, 65, 69, (79, 77, 73)),
    (33, 52, 55, 60, 64, (76, 72, 67, 69)),
    (38, 54, 60, 64, 71, (71, 69, 66)),
    (31, 50, 53, 57, 58, (67, 70, 74, 77)),
    (36, 52, 58, 62, 69, (76, 74, 72)),
    (41, 52, 57, 60, 67, (69, 72, 76, 79)),
    (33, 52, 55, 58, 61, (76, 73, 70)),
]


def filter_audio(y, hz, kind="lowpass"):
    return sosfilt(butter(2, hz, kind, fs=SR, output="sos"), y)


def tone(voice, note, seconds):
    t = np.arange(round((seconds + .65) * SR)) / SR
    p = 2 * pi * 440 * 2 ** ((note - 69) / 12) * t
    if voice == "bass":
        p += .32 * (1 - exp(-80*t))
        y = sin(p) + .48*sin(2*p)*exp(-3*t) + .23*sin(3*p)*exp(-6*t)
        y += .13*sin(5*p)*exp(-14*t) + .14*sin(7*p)*exp(-32*t)
        attack, decay, release = .004, .74, .028
    elif voice == "keys":
        # Bell tine and a pair of very slightly detuned reeds.
        y = sin(p + 1.2*exp(-5*t)*sin(2.002*p)) + .55*sin(.998*p)
        y += .21*sin(2*p)*exp(-2*t) + .11*sin(5.03*p)*exp(-9*t)
        attack, decay, release = .007, 1.12, .115
    elif voice == "glass":
        y = sin(p) + .27*sin(3.98*p)*exp(-6*t) + .10*sin(7.88*p)*exp(-16*t)
        y *= .94 + .06*sin(2*pi*4.3*t)
        attack, decay, release = .008, 1.75, .13
    elif voice == "lead":
        p += .13*sin(2*pi*5*t)*(1-exp(-4*t)) - .42*(1-exp(-55*t))
        y = sin(p + .54*sin(p)*exp(-6*t)) + .24*sin(2*p) + .10*sin(3*p)
        y += .15*sin(1.004*p)
        attack, decay, release = .013, 1.65, .052
    else:
        y = sin(p) + .55*sin(1.006*p) + .37*sin(1.995*p)
        attack, decay, release = .19, .4, .15
    return y * (1-exp(-t/attack)) * exp(-decay*t - np.maximum(t-seconds, 0)/release)


def drums(rng):
    t = np.arange(round(SR*.56))/SR
    noise = rng.normal(size=len(t))
    stick = filter_audio(noise, [950, 7500], "bandpass")
    metal = filter_audio(noise, 7500, "highpass")
    kick = sin(2*pi*(54*t + 2.4*(1-exp(-50*t))))*exp(-12*t)
    rim = (.56*sin(2*pi*392*t) + .47*sin(2*pi*913*t) + stick)*exp(-52*t)
    snare = .75*sin(2*pi*187*t)*exp(-24*t) + stick*exp(-19*t)
    return dict(kick=kick, rim=rim, snare=snare, hat=metal*exp(-35*t),
                open=metal*exp(-11*t), brush=stick*exp(-10*t)*np.sin(25*t))


def render(match):
    rng = np.random.default_rng(219 if match else 135)
    main = FELT if match else RIVER
    score = main*2 + BRIDGE + main + BRIDGE + main if match else main + BRIDGE + main
    beat = 60 / (108 if match else 80)
    size = round(len(score)*4*beat*SR)
    mix = np.zeros((2, size), np.float32)
    send = np.zeros(size, np.float32)
    kit = drums(rng)

    def place(wave, start, gain, pan=0., space=.1):
        # Wrap tails to the first bar, including events just before beat one.
        idx = round((start*beat + rng.uniform(-.006, .006))*SR) % size
        wave = wave.astype(np.float32) * (gain*rng.uniform(.93, 1.07))
        for begin, part in [(idx, wave[:size-idx]), (0, wave[size-idx:])]:
            sl = slice(begin, begin+len(part))
            mix[0, sl] += part*np.sqrt(1-pan)
            mix[1, sl] += part*np.sqrt(1+pan)
            send[sl] += part*space

    for bar, (root, *line) in enumerate(score):
        chord, phrase = line[:-1], line[-1]
        b, section, row = bar*4, bar//8, bar%8
        sparse = section == (4 if match else 0)
        stabs = [(0, .70), (1.57, .32), (2.57, .82)] if match else [(0, 2.25), (2.6, .95)]
        if row%2 and match:
            stabs = [(.58, .83), (2, .36), (3.56, .34)]
        for pos, length in stabs:
            for j, key in enumerate(chord):
                place(tone("keys", key, length*beat), b+pos+.012*j,
                      .084 if pos == 0 else .061, -.42+.25*j, .26)
        if sparse or not match or section == 2:
            for i in [0, 2, 3]:
                place(tone("pad", chord[i], 3.7*beat), b, .039, .5-i*.31, .37)
        bass = [(0, 0, .87), (1.57, 7, .34), (2, 12, .49), (2.8, 7, .58)]
        if not match:
            bass = [(0, 0, 1.84), (2.58, 7 if row%2 else 12, .75)]
        if row%2:
            bass.append((3.56, score[(bar+1)%len(score)][0]-1-root, .35))
        for pos, interval, length in bass:
            place(tone("bass", root+interval, length*beat), b+pos, .32 if pos==0 else .245, 0, .025)

        if not sparse or match or row >= 4:
            for pulse in range(4):
                pos = b+pulse
                if pulse in (0, 2):
                    place(kit["kick"], pos, .44 if match else .31, 0, .025)
                elif not sparse:
                    place(kit["rim" if (not match or section==2) else "snare"],
                          pos+.02, .20, -.12, .24)
                if match and pulse == 1 and not sparse:
                    place(kit["kick"], pos+.57, .28, 0, .02)
                place(kit["hat"], pos, .043, -.4)
                place(kit["open" if pulse==3 and row%2 else "hat"], pos+.57,
                      .078 if match else .046, .38)
                if (pulse+row)%2:
                    place(kit["brush"], pos+.31, .051, .48)
            if row in (3, 7):
                for n in range(3):
                    place(kit["rim"], b+3.25+.24*n, .09+.035*n, -.25+.27*n, .26)

        if section in ([1, 4] if match else [1]):
            # Leave space between the A sections for a high answering figure.
            for j, i in enumerate([1, 2, 3, 0]):
                place(tone("glass", chord[i]+12, .45), b+.59+j*.73, .088, .24, .52)
        if not (match and section == 1 and row%2==0):
            offsets = ([.58, 1, 1.58, 2.58, 3] if match else [.08, 1.6, 2, 2.58, 3.1])
            if row%2:
                offsets = [.0, .58, 1.57, 2.08, 2.58]
            if section in (3, 5) and row%2 == 0:
                phrase = phrase[1:] + phrase[:1]
            if section in (1, 4):
                phrase = phrase[:2]
            for j, note in enumerate(phrase):
                length = .92 if j+1==len(phrase) else (offsets[j+1]-offsets[j])*.76
                place(tone("lead" if match and section not in (1, 4) else "glass", note, length*beat),
                      b+offsets[j], .146 if match else .17, .07, .37 if match else .52)

    # Stereo room with synthetic, band-limited reflections and a dotted echo.
    t = np.arange(SR*2)/SR
    for ch in range(2):
        ir = filter_audio(rng.normal(size=len(t)), [300, 4200], "bandpass")
        ir *= exp(-t*(5.1 if match else 3.8)) * (t>.018)
        ir /= np.linalg.norm(ir)
        ir[round(beat*SR*(.75 if ch else 1.5))] += .43
        wet = fftconvolve(send, ir.astype(np.float32))
        mix[ch] += wet[:size]
        mix[ch, :len(wet)-size] += wet[size:]
        # Seed the high pass from the previous lap so the first sample is in phase.
        mix[ch] = filter_audio(np.r_[mix[ch, -SR:], mix[ch]], 31, "highpass")[SR:]
    # Gentle saturation on the sum and enough headroom for Vorbis overshoot.
    mix = .84*np.tanh(mix*(1.25 if match else 1.41))
    edge = np.sin(np.linspace(0, pi/2, SR//200))**2
    mix[:, :len(edge)] *= edge
    mix[:, -len(edge):] *= edge[::-1]
    name = "bgm_blue_felt" if match else "bgm_riverside"
    OUT.mkdir(exist_ok=True, parents=True)
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(SR),
                    "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "6",
                    "-fflags", "+bitexact", str(OUT/(name+".ogg"))],
                   input=mix.T.astype("<f4").tobytes(), check=True)
    print(name, size, size/SR)


if __name__ == "__main__":
    render(False)
    render(True)
