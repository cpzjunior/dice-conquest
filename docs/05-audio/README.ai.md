# DC-05 Audio

No audio files. `ToneGenerator.Generate(start, end, seconds, waveform, amplitude)` writes 16-bit mono PCM at 44.1 kHz with a linear pitch slide, 4 ms attack and linear decay; `AudioService` synthesizes every `SoundCue` at startup and stays silent if there is no audio device. Rising slides mean good news and falling ones bad news; `Roll` repeats with random pitch and `Place` rises with the size of the pile.

`MenuTheme` is an original 16-bar march in D minor at 96 BPM (score as `Note` data), rendered by `SongRenderer` at 22.05 kHz with a low-pass filter and seamless wrap. `MusicTests` enforce the D minor pentatonic melody, nothing above MIDI 79, a 64-beat loop, notes inside the loop and a peak of 0.55. `MusicService` plays on scenes with `PlaysMenuMusic` (menus and pause) and fades during matches.
