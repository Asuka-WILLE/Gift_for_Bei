"""Remaster the field recordings from the pre-audio project revision."""
import subprocess
import io
import numpy as np
import soundfile as sf
from scipy import signal
from score import SR, OUT, master


def original(name):
    path = OUT/'Ambience'/('amb_'+name+'.wav')
    data = subprocess.check_output(['git', 'show', '6d2ab36:'+path.as_posix()])
    x, sr = sf.read(io.BytesIO(data))
    assert sr == SR
    return x


def shape(x, hi):
    sos = signal.butter(2, [65, hi], 'band', fs=SR, output='sos')
    return signal.sosfilt(sos, x, axis=0)


birds = original('day_birds')
for suffix, start, end in [('', 7.86, 9.62), ('_2', 13.8, 15.63), ('_3', 20.94, 22.95)]:
    x = shape(birds[round(start*SR):round(end*SR)], 4800)
    x[:11025] *= np.linspace(0, 1, 11025)[:,None]**2
    x[-16000:] *= np.linspace(1, 0, 16000)[:,None]**2
    master('Ambience/amb_day_birds'+suffix+'.wav', x, -22, -7)

# Circular splice: the last frame before the seam is the original predecessor
# of the new first frame. Equal power preserves the noise floor across the join.
for name, cutoff in [('rain_soft', 6200), ('night_crickets', 5100), ('wind_playful', 7400)]:
    x = shape(original(name), cutoff)
    n = int(.86*SR)
    theta = np.linspace(0, np.pi/2, n)[:,None]
    x[-n:] = np.cos(theta)*x[-n:] + np.sin(theta)*x[:n]
    sf.write(OUT/'Ambience'/('amb_'+name+'.wav'), x[n:], SR, 'PCM_16')
