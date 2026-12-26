using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>The text of the grown-ups' area, in English and Somali.</summary>
    public sealed class ParentText
    {
        readonly Dictionary<string, KeyValuePair<string, string>> _lines = new Dictionary<string, KeyValuePair<string, string>>();
        public readonly string Review;

        public ParentText(JsonObject o)
        {
            Review = o.Text("review");
            foreach (var pair in o.Object("lines").Values)
            {
                var j = pair.Value as JsonObject ?? throw new DataException("The line \"" + pair.Key + "\" is not an object.");
                _lines.Add(pair.Key, new KeyValuePair<string, string>(j.Text("en"), j.Text("so")));
            }
        }

        public IEnumerable<string> Ids => _lines.Keys;

        public string Get(string id, bool somali)
        {
            if (!_lines.TryGetValue(id, out var line)) throw new DataException("There is no line \"" + id + "\" in parents.json.");
            return somali ? line.Value : line.Key;
        }
    }

    /// <summary>A sum a young child cannot do yet. A wrong answer brings a new one.</summary>
    public sealed class ParentGate
    {
        readonly Random _random;
        string _typed = "";

        public ParentGate(Random random) { _random = random; New(); }

        public int A { get; private set; }
        public int B { get; private set; }
        public string Typed => _typed;
        public bool WasWrong { get; private set; }

        /// <summary>Returns true when the answer is right.</summary>
        public bool Type(int digit)
        {
            _typed += digit;
            WasWrong = false;
            var answer = (A * B).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (_typed.Length < answer.Length) return false;
            if (_typed == answer) return true;
            New();
            WasWrong = true;
            return false;
        }

        public void Rub() { if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1); }

        void New()
        {
            int a = A, b = B;
            // never the same sum twice in a row, and always two digits
            do { A = 3 + _random.Next(7); B = 4 + _random.Next(6); } while (A == a && B == b);
            _typed = "";
        }
    }

    /// <summary>What the progress page shows.</summary>
    public static class Progress
    {
        public static int Met(Profile p, ContentPack content, string group = null)
        {
            var n = 0;
            foreach (var w in content.GameWords) if ((group == null || w.Category == group) && p.Knows(w.Id)) n++;
            return n;
        }

        public static int StoriesFinished(Profile p, ContentPack content)
        {
            var n = 0;
            foreach (var s in content.Stories) if (p.Stories.TryGetValue(s.Id, out var r) && r.Finished > 0) n++;
            return n;
        }

        public static int LettersTraced(Profile p, ContentPack content)
        {
            var n = 0;
            foreach (var l in content.Letters) if (p.Letters.Contains(l.Id)) n++;
            return n;
        }

        /// <summary>Words the child missed last time, most missed first.</summary>
        public static List<Word> ToPractise(Profile p, ContentPack content, int most)
        {
            var list = content.GameWords.FindAll(w => p.Words.TryGetValue(w.Id, out var r) && r.Weak);
            list.Sort((a, b) => { var k = p.Words[b.Id].Missed.CompareTo(p.Words[a.Id].Missed); return k != 0 ? k : string.CompareOrdinal(a.Id, b.Id); });
            if (list.Count > most) list.RemoveRange(most, list.Count - most);
            return list;
        }
    }
}
