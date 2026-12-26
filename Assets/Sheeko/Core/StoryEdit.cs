using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>The changes the story editor can make. They keep a story loadable: times and stars go when what they point at goes.</summary>
    public static class StoryEdit
    {
        public const string NewSomali = "Qor halkan.", NewEnglish = "Write here.";

        public static Story New(string id, ContentPack pack)
        {
            if (!GoodId(id)) throw new DataException("Use only the letters a to z, numbers and _ in the file name.");
            if (pack.Stories.Exists(x => x.Id == id)) throw new DataException("There is already a story called \"" + id + "\".");
            var s = new Story
            {
                Id = id, TitleSomali = "Sheeko cusub", TitleEnglish = "New story", Origin = "original", Source = "Write who wrote it, or where it comes from.",
                Review = ContentPack.NeedsReview, Cover = pack.GameWords[0].Art, Sticker = pack.Stickers[0].Id
            };
            s.Practise.Add(pack.GameWords[0].Id);
            AddPage(s, 0);
            return s;
        }

        public static bool GoodId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (var c in id) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }

        public static StoryPage AddPage(Story s, int at)
        {
            var p = new StoryPage { Sky = at > 0 ? s.Pages[at - 1].Sky : "day", English = NewEnglish, Audio = FreeAudio(s), Emotion = "", StarX = StoryPage.UsualStarX, StarY = StoryPage.UsualStarY };
            SetText(p, NewSomali);
            s.Pages.Insert(at, p);
            return p;
        }

        // pages keep their recording when they move, so numbers may be out of order but are never used twice
        static string FreeAudio(Story s)
        {
            for (var n = 1; ; n++)
            {
                var name = "story_" + s.Id + "_" + n.ToString("00");
                if (!s.Pages.Exists(p => p.Audio == name)) return name;
            }
        }

        public static void MovePage(Story s, int from, int to)
        {
            if (to < 0 || to >= s.Pages.Count) return;
            var p = s.Pages[from];
            s.Pages.RemoveAt(from);
            s.Pages.Insert(to, p);
        }

        public static void SetText(StoryPage p, string somali)
        {
            somali = somali.Replace('\n', ' ').Replace('\r', ' ');
            if (somali == p.Somali) return;
            p.Somali = somali;
            var tokens = somali.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            // the times belong to the old words
            if (p.WordStarts != null && p.WordStarts.Length != tokens.Length) p.WordStarts = null;
            p.Tokens = tokens;
        }

        public static PageObject AddObject(StoryPage p, Word word)
        {
            var o = new PageObject { Word = word, Art = word.Art, X = 520, Y = 280, Width = 240, Height = 240 };
            p.Objects.Add(o);
            if (p.Star == null) p.Star = word.Id;
            return o;
        }

        public static void RemoveObject(StoryPage p, PageObject o)
        {
            p.Objects.Remove(o);
            if (p.Star == o.Word.Id && !p.Objects.Exists(x => x.Word == o.Word)) p.Star = p.Objects.Count > 0 ? p.Objects[0].Word.Id : null;
            ForgetThought(p);
        }

        static void ForgetThought(StoryPage p)
        {
            if (p.Thinks == null || p.Objects.Exists(x => x.Word.Id == p.Thinks)) return;
            p.Thinks = null;
            p.Thoughts.Clear();
        }

        public static void SetWord(StoryPage p, PageObject o, Word word)
        {
            if (o.Word == word) return;
            var hadStar = p.Star == o.Word.Id;
            o.Word = word;
            o.Art = word.Art;
            if (hadStar && !p.Objects.Exists(x => x.Word.Id == p.Star)) p.Star = word.Id;
            ForgetThought(p);
        }

        /// <summary>Keeps a picture on the page, above the text, and large enough to tap.</summary>
        public static void Place(PageObject o, float x, float y, float w, float h)
        {
            o.Width = Limit(w, 96, 1000);
            o.Height = Limit(h, 96, 800);
            o.X = Limit(x, 0, 1280 - o.Width);
            o.Y = Limit(y, 0, 548 - o.Height * 0.6f);
        }

        static float Limit(float v, float min, float max) => Math.Max(min, Math.Min((float)Math.Floor(max), (float)Math.Round(v)));
    }
}
