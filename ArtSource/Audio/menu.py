"""Cotton Candy Carousel. Two dotted quarter beats to a bar, 90 BPM."""
import numpy as np
from score import HARMONY, NOTES, SR, load_instruments, master, phrase, rng, room

# The rising E-G-A cell from Strawberry Post becomes the pickup to a skipping tune.
# Each group is eight bars of 6/8. A dot rests, a dash extends a note.
SECTIONS = [
    ('C E F G Em Am7 Dm G7',     'e-ga-g C--g.e f-aC-a b--.dg e-gb-g a--e.c d-fa-f g--.cd'),
    ('C E F G Am7 Em F G',       'e-ga-g C--gCD E-DC-a b--g.g C-E--C b-g--e a-gf-e d---.g'),
    ('F7+ G Em Am7 Dm G7 C C6',  'a--.ga b--g.d g--.eg C--a.g f--.fa g--d.b c----- ...cde'),
    ('Am7 Em F E Dm D7 Gs G',    'a-c-ea b--g.e a-f-ca g--e.g f-aD-C a--d.a g-C--a b---gd'),
    ('C E F G Em Am7 Dm G7',     'e-ga-g C--g.e f-aC-a b--gCD E-Db-g C--a.g f-aD-C b--.cd'),
    ('C E F Fm E G7 C G',        'e-ga-g C--gCD E-DC-a C---.f e-gC-g b-d--f e--c-- ...d-g'),
]


def render():
    eighth = 60 / 90 / 3
    frames = round(len(SECTIONS) * 8 * 6 * eighth * SR)
    # Keep the last note's full release and room response to wrap into bar one.
    x = np.zeros((frames + 3 * SR, 2))
    for part, (changes, tune) in enumerate(SECTIONS):
        for bar, (key, line) in enumerate(zip(changes.split(), tune.split(), strict=True)):
            assert len(line) == 6 and all(c in NOTES or c in '.-' for c in line)
            bass, *chord = HARMONY[key]
            number = part * 8 + bar

            def play(at, voice, pitch, gain, length, pan=0):
                when = (number * 6 + at) * eighth + .026 + rng.uniform(-.006, .006)
                phrase(x, when, voice, pitch, gain*rng.uniform(.94, 1.05), length*eighth,
                       pan, tail=.21 if voice in ('harp', 'piano') else .115)

            # Open on the tune alone. The ensemble joins in steps, then falls
            # back to a harp and piano duet before the last pickup.
            sparse = part == 2 or number in (0, 46, 47)
            if sparse:
                play(0, 'piano', bass+12, .42, 4.4, -.14)
                for j, note in enumerate(chord):
                    play(1+j, 'harp', note, .25, 2.6, .32)
                if part == 2 and bar in (1, 3, 5, 6):
                    play(4, 'wood', chord[1]+12, .24, .8, -.35)
                    play(5, 'wood', chord[2]+12, .20, .7, -.30)
            else:
                play(0, 'bass', bass, .77, 2.2, -.06)
                play(3, 'bass', bass+12 if key == 'E' else bass+7, .48, 1.35, -.06)
                for j, note in enumerate(chord):
                    play(2+.035*j, 'pizz', note, .23, .55, -.36+j*.08)
                    if bar % 4 != 3:
                        play(5+.025*j, 'pizz', note, .16, .40, -.29+j*.08)
                    play(.12+j*.92, 'harp' if part != 3 else 'piano', note, .20, 2.4, .29)
                if part in (1, 3, 4):
                    for k in (0, 2, 3, 5):
                        play(k, 'shake', (k+bar)%4, .037 if k%3 == 0 else .058, .54, .35)
                if part == 4 and bar % 2:
                    play(3, 'drum', 0, .11, .56, -.31)
                    play(5, 'drum', 1, .075, .50, -.31)

            for j, c in enumerate(line):
                if c in '.-':
                    continue
                hold = 1 + len(line[j+1:]) - len(line[j+1:].lstrip('-'))
                pitch = NOTES[c]
                lead = ('piano', 'wood', 'harp', 'pizz', 'piano', 'piano')[part]
                if part == 0 and bar in (2, 3, 6, 7):
                    lead = 'wood'
                if part == 3 and bar >= 4:
                    lead = 'piano'
                gain = .87 if j%3 == 0 else .70
                play(j, lead, pitch, gain, hold*.86, -.035)
                if part == 4 or (part == 0 and bar < 2 and j%3 == 0):
                    play(j+.045, 'wood', pitch, .28, hold*.62, .16)
                if part in (1, 4) and bar in (1, 5) and j == 0:
                    play(j+.07, 'bell', pitch+12, .10, 1.7, .26)

    for side in range(2):
        x[:, side] = room(x[:, side], 1.16, .132)
    x[:len(x)-frames] += x[frames:]
    master('BGM/bgm_main_menu.wav', x[:frames], -17.4, -3, loop=True)


if __name__ == '__main__':
    load_instruments()
    render()
