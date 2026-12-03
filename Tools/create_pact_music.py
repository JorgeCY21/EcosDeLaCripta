"""Pista original de ambiente tranquilo para el pacto; PCM estéreo, bucle de 32 segundos."""
from pathlib import Path
import wave
import numpy as np

rate, duration = 44100, 32
t = np.arange(rate * duration) / rate
music = np.zeros((len(t), 2), dtype=np.float64)
rng = np.random.default_rng(2026)
chords = [(50, 57, 61, 64, 69), (47, 54, 57, 62, 66), (43, 50, 54, 57, 62), (45, 52, 57, 62, 64)]
for index, chord in enumerate(chords):
    local = (t - index * 8) % duration
    envelope = np.where(local < 16, np.sin(np.pi * local / 16) ** 2, 0)
    for j, note in enumerate(chord):
        frequency = round((440 * 2 ** ((note - 69) / 12)) * duration) / duration
        phase = rng.uniform(0, 2 * np.pi)
        tone = (np.sin(2 * np.pi * frequency * t + phase) + .12 * np.sin(4 * np.pi * frequency * t + phase)) * envelope / len(chord)
        pan = .25 + j * .125
        music[:, 0] += tone * np.sqrt(1 - pan)
        music[:, 1] += tone * np.sqrt(pan)
for index, note in enumerate((74, 73, 71, 69)):
    local = (t - index * 8 - 2) % duration
    envelope = (1 - np.exp(-local * 10)) * np.exp(-local / 2.4)
    frequency = round((440 * 2 ** ((note - 69) / 12)) * duration) / duration
    bell = .07 * np.sin(2 * np.pi * frequency * t) * envelope
    music[:, 0] += bell * .8
    music[:, 1] += bell
music *= .55 / np.max(np.abs(music))
assert np.max(np.abs(music[0] - music[-1])) < .01, 'El bucle debe ser continuo'
path = Path(__file__).resolve().parents[1] / 'Assets/Resources/PactoAlmas.wav'
with wave.open(str(path), 'wb') as output:
    output.setnchannels(2); output.setsampwidth(2); output.setframerate(rate)
    output.writeframes((music * 32767).astype('<i2').tobytes())
print(f'{path}: {duration}s, estéreo, sin clipping, bucle continuo')
