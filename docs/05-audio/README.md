| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio: sounds and music without audio files

The game ships no `.wav` or `.mp3` files. Every sound is **synthesized in code** when the
game starts and handed to MonoGame as a `SoundEffect`.

## How a sound is made

Sound is a list of numbers (*samples*), tens of thousands per second, describing how the
speaker moves. `ToneGenerator` writes those numbers:

1. **Oscillator:** a repeating wave. A *square* wave sounds buzzy (the classic arcade); a
   *triangle* wave sounds soft, closer to a flute.
2. **Pitch slide:** the frequency moves from a start to an end value. Rising sounds happy,
   falling sounds like a loss.
3. **Envelope:** how loud the sound is over time. A 4 ms rise avoids clicks; the linear
   fade-out gives the "blip".
4. **16-bit PCM:** each sample becomes a number between -32768 and 32767, the format
   MonoGame plays.

Worked example: `ToneGenerator.Generate(392f, 784f, 0.22f, Waveform.Triangle, 0.4f)` is 220 ms
long, so it has `44100 x 0.22 = 9702` samples, and its pitch goes up one octave (392 Hz to
784 Hz): the sound of a conquered territory.

## The sounds of the war

| Cue | Recipe | Feel |
|---|---|---|
| `Place` | Triangle, 300 → 240 Hz, 50 ms | A die on the table; higher as the pile grows |
| `Select` | Triangle, 440 → 520 Hz, 60 ms | Ready |
| `Roll` | Soft square, 210 → 150 Hz, 35 ms | Repeated with small pitch changes: a rattle |
| `Conquer` | Triangle, 392 → 784 Hz, 220 ms | One octave up: it worked |
| `Repelled` | Triangle, 260 → 130 Hz, 220 ms | One octave down: it did not |
| `Eliminated` | Triangle, 520 → 130 Hz, 500 ms | Someone left the war |
| `YourTurn` | Triangle, 523 → 659 Hz, 180 ms | A polite call, not an alarm |
| `Victory`, `Defeat` | Long rise, long fall | The end of the match |
| `Star` | Short rise, higher for each star | Stars appearing one by one |

## The music

`Audio/Music/` holds a tiny synthesizer:

- `Song` and `Note` describe music as data (pitch, start, length, instrument).
- `MenuTheme` is the score: a calm march of 16 bars at 96 BPM in D minor, with a middle section
  that starts on F and has no drums.
- The bass alternates root and fifth on every beat, the step of a march.
- `SongRenderer` turns the score into samples and softens them with a low-pass filter.

### Rules that keep it pleasant for hours

| Rule | Why | Checked by |
|---|---|---|
| Melody only on D F G A C (D minor pentatonic) | No dissonant notes | `MusicTests` |
| Nothing above G5 (784 Hz) | High pitches tire the ear | `MusicTests` |
| A loop of exactly 64 beats | It never stumbles | `MusicTests` |
| Every note ends inside the loop | No note is cut | `MusicTests` |
| Peak level 0.55 | Never louder than the game | `MusicTests` |
| Triangle waves, rests, a section without drums | The ear gets breaks | — |

`MusicService` plays it on menus and in the pause menu, fades it out during matches and resumes
where it stopped.

Previous: [4. Campaign and balance](../04-campaign/README.md) · Back to the [README](../../README.md)
