"""Cut the two CC0 location recordings listed in UnityPort/AUDIO_CREDITS.md."""
from hashlib import sha256
from pathlib import Path
import subprocess

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt

RATE = 48000
OUT = Path("output/audio-foley")


def recording(number, digest, low):
    src = Path(__file__).parent / "sources" / f"{number}.mp3"
    if sha256(src.read_bytes()).hexdigest() != digest:
        raise ValueError(f"Unexpected source for Freesound {number}")
    raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(src),
                                   "-ar", str(RATE), "-ac", "1", "-f", "f32le", "-"])
    audio = np.frombuffer(raw, dtype="<f4")
    return sosfiltfilt(butter(2, [low, 14500], fs=RATE, btype="bandpass", output="sos"), audio)


def cut(audio, start, end):
    return audio[round(start*RATE):round(end*RATE)].copy()


def write(name, audio, target, fade):
    # Keep the onset and little splashes. Round only the highest peaks.
    audio[:480] *= np.sin(np.linspace(0, np.pi/2, 480))**2
    n = round(fade*RATE)
    audio[-n:] *= np.cos(np.linspace(0, np.pi/2, n))**2
    audio *= 10**(target/20) / audio.std()
    high = np.maximum(np.abs(audio)-.52, 0)
    audio = np.clip(audio, -.52, .52) + np.sign(audio)*.36*np.tanh(high/.36)
    OUT.mkdir(parents=True, exist_ok=True)
    wavfile.write(OUT / f"snd_{name}_pour.wav", RATE, np.rint(audio*32767).astype("<i2"))
    print(name, len(audio)/RATE, "s, RMS", round(20*np.log10(audio.std()), 1), "dBFS")


if __name__ == "__main__":
    lager = recording(390157, "d607431e60ac65f32aba1b98f29b148025b24d850771f81c63d35b1a54a5c886", 108)
    # Keep the real bottle glugs and shorten the steady middle of the pour.
    # Bring up the head of foam from the same take, with no pitch or time stretch.
    beer = cut(lager, .30, 2.64)
    t = np.arange(len(beer))/RATE
    beer *= np.interp(t, [0, .42, 1.25, 1.55, 1.82], [.67, .8, 1, .76, 0])
    foam = cut(lager, 5.55, 7.89)
    foam *= np.interp(t, [0, .65, 1.62, 2.34], [0, 1.1, 4.2, 2.1])
    write("beer", beer+foam, -15.3, .45)

    whisky = recording(382285, "a99ca202defc62763fedfb5d1261c779dff09db1816ce22a10e1389ce6e577a4", 135)
    # Second glass. The cork, first glass and bottle placement stay out.
    write("spirit", cut(whisky, 7.49, 8.86), -15, .17)
