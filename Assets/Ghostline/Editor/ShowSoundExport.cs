using System;
using System.IO;
using UnityEngine;

namespace Ghostline.EditorTools
{
    public static partial class TowerBuilder
    {
        /// Writes the concert sounds as WAV files, to listen to them without playing the game. Batch: -executeMethod ...ExportShowSound -to <folder>
        public static void ExportShowSound()
        {
            var a = Environment.GetCommandLineArgs(); string dir = a[Array.IndexOf(a, "-to") + 1];
            Directory.CreateDirectory(dir);
            void Save(string name, float[] d)
            {
                using var w = new BinaryWriter(File.Create(Path.Combine(dir, name + ".wav")));
                int rate = ShowSound.Rate, bytes = d.Length * 2;
                w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(bytes);
                foreach (var x in d) w.Write((short)(Mathf.Clamp(x, -1, 1) * 32767));
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Save("1_song", ShowSound.Song()); Save("2_pause", ShowSound.Pause()); Save("3_cheer", ShowSound.Cheer()); Save("4_applause", ShowSound.Applause());
            Save("5_chant", ShowSound.Chant()); Save("6_chatter", ShowSound.Chatter()); Save("7_roar", ShowSound.Roar()); Save("8_screams", ShowSound.Screams()); Save("9_panic", ShowSound.Panic());
            Debug.Log($"[Ghostline] Concert sound written to {dir} in {watch.ElapsedMilliseconds} ms");
        }
    }
}
