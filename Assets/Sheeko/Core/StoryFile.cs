using System;
using System.Collections.Generic;
using System.Text;

namespace Sheeko.Core
{
    /// <summary>Writes a story back to its file, one page on each line, so changes are easy to read in git.</summary>
    public static class StoryFile
    {
        public static string Write(Story s)
        {
            var sb = new StringBuilder("{\n");
            void Line(string key, object value) => sb.Append("  ").Append(Json.Write(key)).Append(": ").Append(Json.Write(value)).Append(",\n");
            Line("version", ContentPack.FormatVersion);
            Line("id", s.Id);
            Line("titleSo", s.TitleSomali);
            Line("titleEn", s.TitleEnglish);
            Line("origin", s.Origin);
            Line("source", s.Source);
            Line("review", s.Review);
            Line("cover", s.Cover);
            Line("sticker", s.Sticker);
            Line("practise", s.Practise);
            sb.Append("  \"pages\": [\n");
            for (var i = 0; i < s.Pages.Count; i++) sb.Append("    ").Append(Json.Write(Page(s.Pages[i]))).Append(i < s.Pages.Count - 1 ? ",\n" : "\n");
            return sb.Append("  ]\n}\n").ToString();
        }

        static JsonObject Page(StoryPage p)
        {
            var o = new JsonObject().Set("sky", p.Sky).Set("so", p.Somali).Set("en", p.English).Set("audio", p.Audio).Set("emotion", p.Emotion);
            if (p.Star != null)
            {
                o.Set("star", p.Star);
                if (p.StarX != StoryPage.UsualStarX) o.Set("starX", Tidy(p.StarX));
                if (p.StarY != StoryPage.UsualStarY) o.Set("starY", Tidy(p.StarY));
            }
            if (p.WordStarts != null) o.Set("wordStarts", Array.ConvertAll(p.WordStarts, Tidy));
            if (p.Thinks != null) o.Set("thinks", p.Thinks).Set("thoughts", p.Thoughts.ConvertAll(w => w.Id)).Set("bubbleX", Tidy(p.BubbleX)).Set("bubbleY", Tidy(p.BubbleY));
            var objects = new List<object>();
            foreach (var x in p.Objects)
            {
                var j = new JsonObject().Set("word", x.Word.Id).Set("x", Tidy(x.X)).Set("y", Tidy(x.Y)).Set("w", Tidy(x.Width)).Set("h", Tidy(x.Height));
                if (x.Art != x.Word.Art) j.Set("art", x.Art);
                if (x.Flip) j.Set("flip", true);
                objects.Add(j);
            }
            return o.Set("objects", objects);
        }

        static double Tidy(float v) => Math.Round(v, 3);
    }

    /// <summary>Collects the time of each word while someone taps along with a recording.</summary>
    public sealed class WordTimer
    {
        const float Smallest = 0.02f;
        readonly float[] _starts;

        public WordTimer(int words) { _starts = new float[words]; }

        public int Marked { get; private set; }
        public bool Done => Marked == _starts.Length;
        public float[] Starts => Done ? (float[])_starts.Clone() : throw new InvalidOperationException("Not every word has a time yet.");

        public void Mark(float seconds)
        {
            if (Done) return;
            // times must rise, or the reader would skip a word
            var least = Marked == 0 ? 0 : _starts[Marked - 1] + Smallest;
            _starts[Marked++] = Math.Max(least, seconds);
        }

        public void Undo() { if (Marked > 0) Marked--; }
    }
}
