"""Town miniature scores. See README.md for the sample set and render command."""
from functools import lru_cache
from pathlib import Path

import numpy as np
import pyloudnorm as pyln
import soundfile as sf
from scipy import signal

SR = 44100
OUT = Path("TuanTuanTown/Assets/_Project/Audio")
SAMPLES = Path("Builds/Samples")
rng = np.random.default_rng(412)
banks = {}


def instrument(name, pattern, mapping, cutoff):
    banks[name] = {}
    for key, pitch in mapping.items():
        path = SAMPLES / pattern.format(key)
        x, sr = sf.read(path, always_2d=True)
        assert sr == SR
        x = x.mean(axis=1)
        start = np.argmax(abs(x) > .035 * abs(x).max())
        x = x[max(0, start - 100):start + 3*SR]
        x = signal.sosfilt(signal.butter(3, [35, cutoff], fs=SR, btype='band', output='sos'), x)
        x[:100] *= np.linspace(0, 1, 100)
        banks[name][pitch] = x / np.std(x[:SR//6])


@lru_cache(None)
def tone(name, pitch):
    bank = banks[name]
    source = min(bank, key=lambda p: abs(p-pitch))
    x = bank[source]
    speed = 2**((pitch-source)/12)
    return np.interp(np.arange(0, len(x)-1, speed), np.arange(len(x)), x)


def phrase(target, when, inst, pitch, gain, duration, pan=0, tail=.12):
    """Sample-accurate starts, variable releases, small stage positions."""
    offset = round(when * SR)
    x = tone(inst, pitch)[:round((duration+tail)*SR)].copy()
    x = x[:len(target)-offset]
    n = min(len(x), round(tail*SR))
    x[-n:] *= np.cos(np.linspace(0, np.pi/2, n))**2
    dest = target[offset:offset+len(x)]
    if target.ndim == 1:
        dest += gain*x
    else:
        dest[:, 0] += gain*x*np.sqrt(1-pan)
        dest[:, 1] += gain*x*np.sqrt(1+pan)


def room(x, seconds, amount):
    """Decorrelated dark early reflections and a short diffuse tail."""
    t = np.arange(int(seconds*SR))/SR
    ir = rng.normal(size=len(t))*np.exp(-6*t/seconds)
    ir[t < .018] = 0
    ir = signal.sosfilt(signal.butter(2, 4500, fs=SR, output='sos'), ir)
    ir /= np.linalg.norm(ir)
    return x + amount*signal.oaconvolve(x, ir)[:len(x)]


def master(path, x, loudness, peak, *, loop=False):
    if not loop:
        x[:60] *= np.linspace(0, 1, 60).reshape((-1,) + (1,)*(x.ndim-1))
        x[-900:] *= np.linspace(1, 0, 900).reshape((-1,) + (1,)*(x.ndim-1))
    meter = pyln.Meter(SR, block_size=min(.4, len(x)/SR*.9))
    x *= 10**((loudness-meter.integrated_loudness(x))/20)
    # Gently round only the tallest transients.
    limit = 10**(peak/20)
    a = np.abs(x)
    x = np.sign(x)*np.where(a < limit*.7, a, limit*(.7+.3*np.tanh((a/limit-.7)/.3)))
    sf.write(OUT / path, x, SR, 'PCM_16')
    print(path, round(len(x)/SR, 2), round(meter.integrated_loudness(x), 2), 'LUFS')


# Harmony: bass note and close voicings, leaving a pocket above for the tune.
HARMONY = {
    'C': (36, 55, 60, 64), 'C6': (36, 57, 64, 67), 'E': (40, 55, 60, 64),
    'Am': (45, 57, 60, 64), 'Am7': (45, 55, 60, 64), 'Em': (40, 55, 59, 64),
    'F': (41, 57, 60, 65), 'F7+': (41, 57, 60, 64), 'Fm': (41, 56, 60, 65),
    'G': (43, 55, 59, 62), 'Gs': (43, 55, 60, 62), 'G7': (43, 53, 59, 62),
    'Dm': (38, 57, 62, 65), 'D7': (38, 57, 60, 66), 'Em7': (40, 55, 59, 62),
}
# Eighth notes. Lower case starts at C4, upper case at C5. '-' ties, '.' rests.
NOTES = dict(zip('cdefgabCDEFGAB', [60,62,64,65,67,69,71,72,74,76,77,79,81,83]))
# Strawberry Post, 4/4. Two variations, a quieter bridge, then a little parade.
DAY = [
    ('C E Am7 G F E Dm G7', 'e.g-a.g. C--g..ed c.e-ga.C b---..ag a.C-EDC. g-e-g--- f.ad-f-a g--.d-de'),
    ('C E Am7 Em F G C6 C', 'e.g-a.g. C--g..CD E-C-a.g. b-g-e--- a.C-DCa. g-b-D--d c---..eg C---....'),
    ('F7+ G Em7 Am7 Dm D7 Gs G', 'C--a..g. b--g..d. e-g-b-D. C---e--- f--a..C. D-a-d--- g--.C--. b---.cde'),
    ('Am7 Em F C Dm E F G7', 'a.C-E--C D-b-g--- a-C-a.gf e---..cd f.a-D--a g-C-E--g a.C-EDCa b---..gd'),
    ('C E Am7 Em F G C6 C', 'e.g-a.g. C--g..CD E-C-a.g. b-g-e--- a.C-EDCa g-b-D--d c--eg-C. C-------'),
]
# Moonwheel, 3/4. The opening motif returns in longer arcs on the harp.
NIGHT = [
    ('F7+ G Em Am Dm G7 C C6', 'a--g.e d--.gb g---ed c---.. f--e.d b--a.g e----- ..cdeg'),
    ('F7+ G Em7 Am7 Dm G7 C C', 'a--g.e d--gbD E--D.g C---.a f--.fa g--.de c----- ....eg'),
    ('Am Em F E Dm D7 Gs G', 'C---a. b---g. a-g-fe g---.. f--a.C D---a. g-C-D- b---.g'),
    ('F7+ G Em7 Am Dm G7 C6 C', 'a--g.e d--gbD E--D.g C--a.. f--e.d g--.de c----- ......'),
]


def music(night):
    score = NIGHT if night else DAY
    beats = 3 if night else 4
    beat = 60 / (88 if night else 112)
    x = np.zeros((int((len(score)*8*beats*beat+1.2)*SR), 2))
    for part, (chords, melody) in enumerate(score):
        for bar, (key, line) in enumerate(zip(chords.split(), melody.split(), strict=True)):
            assert len(line) == beats*2, line
            i = 8*part+bar
            end = i == len(score)*8-1
            bass, *ch = HARMONY[key]
            def play(at, inst, note, level, length, pan=0):
                t = (i*beats+at)*beat + .023 + rng.normal(0, .006)
                phrase(x, t, inst, note, level*rng.uniform(.92, 1.06), length*beat, pan,
                       .29 if night else .14)
            # Double bass walks up to a new phrase. In the waltz the left hand takes over.
            if night:
                play(0, 'piano', bass+12, .55, 2.6, -.16)
                for j, p in enumerate(ch):
                    play(.5+j*.5, 'harp', p, .31 if part != 2 else .39, 1.32, .29)
                if bar % 2 and not end:
                    play(2.5, 'harp', ch[0]+12, .22, .7, .28)
                if part in (1, 2):
                    play(1, 'pizz', ch[1], .24, .55, -.36)
                    play(2, 'pizz', ch[2], .21, .55, -.28)
            else:
                play(0, 'bass', bass, .97, 1.1, -.05)
                if not end:
                    play(2, 'bass', bass+7 if bass < 42 else bass-5, .72, .8, -.05)
                    if bar in (3, 7):
                        play(3.56, 'bass', bass+12, .39, .32)
                for j, p in enumerate(ch):
                    if part == 2 or end:
                        play(.04+j*.49, 'piano', p, .39, 2.4, -.23)
                        if not end:
                            play(2.55+.5*j, 'harp', p+12, .24, .65, .32)
                    else:
                        for k in (1, 3):
                            play(k+j*.022, 'pizz', p, .30 if k == 1 else .26, .42, -.34+j*.08)
                        play(.54+j*.5, 'piano', p, .25, 1.12, .27)
                if part != 2 and not end:
                    for k in range(8):
                        if i < 4 and k % 2 == 0:
                            continue
                        play(k*.5+(.055 if k%2 else 0), 'shake', k%4, .084 if k%2 else .043, .18, .42)
                    if part in (1, 3, 4):
                        for k in ([1, 2.56, 3] if bar%2 else [1, 3]):
                            play(k, 'drum', int(k == 1), .16, .32, -.35)
            for j, token in enumerate(line):
                if token not in NOTES:
                    continue
                n = NOTES[token]
                hold = 1 + len(line[j+1:]) - len(line[j+1:].lstrip('-'))
                at = j*.5 + (.055 if j%2 and not night else 0)
                strength = .94 if j%2 == 0 else .78
                if night:
                    play(at, 'piano' if part != 2 else 'harp', n, strength, hold*.49, -.06)
                    if hold >= 3 and bar % 2 == 0:
                        play(at+.016, 'bell', n+12, .13, 1.55, -.24)
                else:
                    lead = ['wood', 'piano', 'harp', 'pizz', 'wood'][part]
                    play(at, lead, n, strength, hold*.42, .09)
                    if part in (1, 3, 4) and j%2 == 0:
                        play(at+.012, 'wood' if part != 4 else 'piano', n, .34, hold*.39, -.1)
                    if (bar in (1, 5, 7) and j == 0) or (part == 4 and hold >= 3):
                        play(at+.016, 'bell', n+12, .16, .92, .22)
    for side in range(2):
        x[:, side] = room(x[:, side], 1.55 if night else .87, .16 if night else .105)
    master('BGM/bgm_night_moonwheel.wav' if night else 'BGM/bgm_day_strawberry.wav',
           x, -18 if night else -16.8, -2.5)

def feedback(name, length, notes, level, cutoff=4300):
    x = np.zeros(round(length*SR))
    for start, midi, gain, voice, sustain in notes:
        phrase(x, start, voice, midi, gain, sustain, tail=.145)
    x = room(x, .38, .086)
    x = signal.sosfilt(signal.butter(4, cutoff, fs=SR, output='sos'), x)
    master('SFX/sfx_'+name+'.wav', x, level, -5.5)


def effects():
    for opening in (True, False):
        a, b = (62, 69) if opening else (67, 60)
        feedback('ui_open' if opening else 'ui_close', .285,
                 [(0, a, .68, 'pizz', .031), (.051, b, .53, 'wood', .053)], -22, 3100)
    for alt in (0, 1):
        # Two soft impacts with a continuously integrated rebound, no phase resets.
        t = np.arange(round(.32*SR))/SR
        freq = (142+alt*27)+155*np.exp(-t/.023)+66*np.exp(-((t-.096)/.037)**2)
        x = np.sin(2*np.pi*np.cumsum(freq)/SR)*np.exp(-t/.061)
        x *= 1-np.exp(-t/.003)
        phrase(x, 0, 'drum', alt, .113, .062, tail=.078)
        phrase(x, .09, 'wood', 60+alt*4, .064, .035, tail=.095)
        master('SFX/sfx_land_boing'+('_2' if alt else '')+'.wav', room(x,.26,.06), -20, -6)
    # Same touch across a sale and a delivery. A muted wood attack under a harp fifth.
    coin = [(0, 72, .60, 'wood', .08), (.006, 72, .43, 'harp', .10),
            (.083, 79, .75, 'harp', .19), (.088, 79, .21, 'bell', .18)]
    feedback('coin_chime', .49, coin, -20.5)
    feedback('coin_chime_2', .74, coin+[(.206, 84, .74, 'harp', .27),
             (.211, 84, .24, 'bell', .29), (.22, 76, .35, 'wood', .22)], -19.5)
    feedback('heart_pop', .39, [(0, 69, .8, 'pizz', .06), (.009, 69, .79, 'wood', .095),
             (.068, 76, .35, 'harp', .12)], -21.5, 3600)
    feedback('achievement_chime', .97, [(0, 67, .45, 'pizz', .18), (.008, 72, .7, 'harp', .23),
             (.105, 76, .77, 'harp', .22), (.204, 79, .74, 'wood', .3),
             (.322, 86, .38, 'bell', .36), (.335, 79, .38, 'harp', .31)], -18.2)
    feedback('drop_assign', .39, [(0, 60, .5, 'pizz', .08), (.066, 67, .7, 'wood', .11),
             (.07, 67, .4, 'harp', .11)], -20)
    feedback('road_place', .21, [(0, 60, .82, 'wood', .03), (.004, 60, .34, 'pizz', .025)], -21)
    feedback('build_complete', .76, [(0, 60, .7, 'pizz', .18), (.073, 67, .6, 'pizz', .15),
             (.17, 72, .7, 'wood', .18), (.18, 76, .46, 'harp', .27)], -19)
    feedback('star_fanfare', 1.84, [(i*.133, p, .7, 'piano', .36) for i,p in
             enumerate([60,64,67,69,72,76])] + [(.94, p, .43, 'harp', .56) for p in [60,67,76,79]]
             + [(.94, 48, .7, 'piano', .6), (.95, 84, .19, 'bell', .5)], -17.6)


def load_instruments():
    instrument('piano', 'Player_dyn2_rr1_{:03d}.wav', {i: 21+2*i for i in range(14,33,2)}, 9200)
    instrument('wood', 'Marimba_hit_Outrigger_{}_loud_01.wav',
               {'G2':55, 'B2':59, 'F3':65, 'C4':72.05, 'G4':78.98, 'B4':83}, 5200)
    instrument('harp', 'KSHarp_{}_mf.wav', {'E3':51.91, 'G3':54.91, 'B3':58.86, 'D4':61.9,
               'F4':65, 'A4':68.92, 'C5':71.89, 'E5':75.89, 'G5':78.96, 'B5':82.92}, 7300)
    instrument('pizz', 'VlnEns_Pizz_{}_v1_rr1.wav', {'A2':56.92, 'B2':58.9, 'D3':62,
               'F#3':65.67, 'A3':69, 'C4':72.06, 'E4':75.86, 'G4':78.93}, 7000)
    instrument('bass', 'BKCtbss_Pizz_{}_v1_rr1.wav', {'C1':35.9,'D1':37.9,'F#1':41.72,
               'G#1':43.69,'C#2':48.93,'E2':52,'G#2':55.95}, 2500)
    instrument('bell', 'glock_medium_{}.wav', {'C5':84.12, 'G5':91.12}, 3500)
    instrument('shake', 'shake{}.wav', {i+1:i for i in range(4)}, 9500)
    instrument('drum', '{}Bongo1.wav', {'Low':0, 'High':1}, 4400)


if __name__ == '__main__':
    load_instruments()
    effects()
    music(False)
    music(True)
