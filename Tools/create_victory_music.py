"""Almas libres: melodía original en re mayor, 108 BPM, para celebrar el desenlace."""
from pathlib import Path
import wave
import numpy as np

rate, tempo, beats = 44100, 108, 32
beat = 60 / tempo
length = round(rate * beat * beats)
duration = length / rate
t = np.arange(length) / rate
mix = np.zeros((length, 2), dtype=np.float64)

def note(midi, start, sustain, volume, pan=.5, bright=False):
    local = (t - start * beat) % duration
    life = sustain * beat
    envelope = np.minimum(local / .025, 1) * np.minimum(np.maximum(life - local, 0) / .15, 1)
    envelope *= np.exp(-local / (life * .8)) * (local < life)
    frequency = 440 * 2 ** ((midi - 69) / 12)
    tone = np.sin(2 * np.pi * frequency * local)
    tone += (.28 if bright else .12) * np.sin(4 * np.pi * frequency * local)
    tone += .05 * np.sin(6 * np.pi * frequency * local)
    signal = volume * tone * envelope
    mix[:, 0] += signal * np.sqrt(1 - pan)
    mix[:, 1] += signal * np.sqrt(pan)

# I - IV - V - I: acordes mayores, pulso ligero y resolución luminosa en la tónica.
chords = [(62, 66, 69), (67, 71, 74), (69, 73, 76), (62, 66, 69)]
basses = [50, 43, 45, 50]
for bar, chord in enumerate(chords):
    for step in range(16):
        note(chord[step % 3], bar * 8 + step * .5, .85, .07, .25 + (step % 3) * .25, True)
    for step in range(4):
        note(basses[bar], bar * 8 + step * 2, 1.8, .095, .5)
    for pitch in chord:
        note(pitch - 12, bar * 8, 7.8, .04)

melody = [(74,0,1),(78,1,1),(81,2,1.8),(78,4,1),(76,5,1),(74,6,1.8),
          (79,8,1),(83,9,1),(86,10,1.8),(83,12,1),(81,13,1),(79,14,1.8),
          (81,16,1),(85,17,1),(88,18,1.8),(86,20,1),(85,21,1),(81,22,1.8),
          (78,24,1),(81,25,1),(86,26,2.8),(81,29,1),(78,30,1),(74,31,.85)]
for pitch, start, sustain in melody:
    note(pitch, start, sustain, .16, .52, True)
mix *= .66 / np.max(np.abs(mix))
assert np.max(np.abs(mix[0] - mix[-1])) < .01, 'El bucle debe ser continuo'
path = Path(__file__).resolve().parents[1] / 'Assets/Resources/AlmasLibres.wav'
with wave.open(str(path), 'wb') as output:
    output.setnchannels(2); output.setsampwidth(2); output.setframerate(rate)
    output.writeframes((mix * 32767).astype('<i2').tobytes())
print(f'{path}: {duration:.2f}s, estéreo, re mayor, {tempo} BPM, sin clipping')
