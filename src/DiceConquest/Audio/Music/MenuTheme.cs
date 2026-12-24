using System.Collections.Generic;

namespace DiceConquest.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, a calm march, like an army
/// that is still far away.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>Relaxed tempo (96 BPM) in D minor: Dm - Bb - F - C, with a brighter middle section
/// that starts on F.</item>
/// <item>Melody only on the D minor pentatonic scale (D F G A C): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>The bass alternates root and fifth, the step of a march; the middle section drops the
/// drum to give the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the D minor pentatonic scale (C=0, D=2, F=5, G=7, A=9).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 5, 7, 9 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Dm = (38, new[] { 50, 53, 57, 62 });
    private static readonly (int Bass, int[] Arp) Bb = (34, new[] { 46, 50, 53, 58 });
    private static readonly (int Bass, int[] Arp) F = (41, new[] { 53, 57, 60, 65 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 48, 52, 55, 60 });
    private static readonly (int Bass, int[] Arp) Gm = (43, new[] { 55, 58, 62, 67 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Dm, Bb, F, C, // A
            Dm, Bb, Gm, C, // A'
            F, C, Bb, C, // B: contrast, no kick drum
            Dm, Bb, C, Dm, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (62, 1.5f), (65, 0.5f), (69, 2f) },
            new[] { (67, 1f), (65, 1f), (62, 2f) },
            new[] { (69, 1.5f), (72, 0.5f), (69, 1f), (65, 1f) },
            new[] { (67, 3f), (0, 1f) },

            new[] { (62, 1.5f), (65, 0.5f), (69, 2f) },
            new[] { (74, 1f), (72, 1f), (69, 2f) },
            new[] { (67, 1f), (69, 0.5f), (67, 0.5f), (65, 1f), (62, 1f) },
            new[] { (60, 3f), (0, 1f) },

            new[] { (0, 1f), (72, 1f), (74, 1f), (77, 1f) },
            new[] { (79, 2f), (74, 2f) },
            new[] { (0, 1f), (77, 1f), (74, 1f), (72, 1f) },
            new[] { (67, 3f), (0, 1f) },

            new[] { (62, 1.5f), (65, 0.5f), (69, 2f) },
            new[] { (74, 1.5f), (72, 0.5f), (69, 2f) },
            new[] { (67, 1f), (65, 1f), (60, 1f), (65, 1f) },
            new[] { (62, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2f, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(96f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>A marching bass: root, fifth, root, fifth.</summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        for (var beat = 0; beat < BeatsPerBar; beat++)
        {
            notes.Add(new Note(Instrument.Bass, beat % 2 == 0 ? root : root + 7, barStart + beat, 0.7f));
        }
    }

    /// <summary>Eight eighth notes climbing and falling over the chord.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 1, 2, 3, 2, 1, 2, 1 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.4f));
        }
    }
}
