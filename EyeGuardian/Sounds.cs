// Plays the chosen sound set (alert before a break, lock when the break screen
// appears, unlock when it ends). Sounds are synthesised once and cached.
using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using Suite.Core;
using Suite.Shared;

namespace EyeGuardian
{
    static class Sounds
    {
        static readonly Dictionary<string, byte[]> cache = new Dictionary<string, byte[]>();
        static SoundPlayer player;   // kept alive while it plays

        public static void Play(string setId, SoundKind kind)
        {
            try
            {
                var set = SoundSets.Find(setId);
                var notes = set.Get(kind);
                if (set.UsesBeep)
                {
                    var fd = new List<int>();
                    foreach (var n in notes) { fd.Add((int)n.Freq); fd.Add((int)n.LengthMs); }
                    Win32.BeepAsync(fd.ToArray());
                    return;
                }
                string key = set.Id + "|" + kind;
                if (!cache.TryGetValue(key, out var wav)) cache[key] = wav = ToneSynth.RenderWav(set.Timbre, notes);
                player?.Dispose();
                player = new SoundPlayer(new MemoryStream(wav));
                player.Play();   // async
            }
            catch { }   // a missing audio device must never break the app
        }
    }
}
