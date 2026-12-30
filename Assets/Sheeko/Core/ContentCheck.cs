using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    public enum IssueKind { Error, Warning, NeedsReview }

    public sealed class Issue
    {
        public IssueKind Kind;
        public string Where, What;
        public override string ToString() => Kind + "  " + Where + ": " + What;
    }

    /// <summary>Finds problems in the content that the loader allows. Missing recordings and unreviewed text are expected until release.</summary>
    public static class ContentCheck
    {
        static readonly string[] Skies = { "day", "dusk", "night" };
        static readonly string[] Reactions = { "hop", "stretch", "spin", "loop", "glow", "wave" };

        public static List<Issue> Run(ContentPack pack, Func<string, bool> hasArt, Func<string, bool> hasAudio)
        {
            var issues = new List<Issue>();
            void Add(IssueKind kind, string where, string what) => issues.Add(new Issue { Kind = kind, Where = where, What = what });
            void Line(string where, string somali, string english, string audio, string review)
            {
                if (somali.Trim().Length == 0) Add(IssueKind.Error, where, "the Somali text is empty");
                if (english.Trim().Length == 0) Add(IssueKind.Error, where, "the English text is empty");
                var odd = OddLetter(somali);
                if (odd != '\0') Add(IssueKind.Error, where, "'" + odd + "' is not used in standard Somali spelling");
                if (!hasAudio(audio)) Add(IssueKind.Warning, where, "no recording yet: " + audio);
                if (review != "approved") Add(IssueKind.NeedsReview, where, "\"" + somali + "\"");
            }

            foreach (var w in pack.Words)
            {
                Line("word " + w.Id, w.Somali, w.English, w.Audio, w.Review);
                if (!hasArt(w.Art)) Add(IssueKind.Error, "word " + w.Id, "missing picture " + w.Art);
                if (Array.IndexOf(Reactions, w.React) < 0) Add(IssueKind.Error, "word " + w.Id, "unknown reaction " + w.React);
            }
            foreach (var g in pack.Groups)
            {
                Line("group " + g.Id, g.Somali, g.English, g.Audio, g.Review);
                if (!hasArt(g.Art)) Add(IssueKind.Error, "group " + g.Id, "missing picture " + g.Art);
            }
            foreach (var l in pack.Letters) Line("letter " + l.Id, l.Text, l.Sound, l.Audio, l.Review);
            foreach (var id in pack.Parents.Ids)
                foreach (var somali in new[] { false, true })
                    if (pack.Parents.Get(id, somali).Trim().Length == 0) Add(IssueKind.Error, "parents.json " + id, "the " + (somali ? "Somali" : "English") + " text is empty");
            if (pack.Parents.Review != "approved") Add(IssueKind.NeedsReview, "parents.json", "the grown-ups' area in Somali");
            foreach (var p in pack.Phrases) Line("phrase " + p.Id, p.Somali, p.English, p.Audio, p.Review);
            foreach (var s in pack.Stickers) if (!hasArt(s.Art)) Add(IssueKind.Error, "sticker " + s.Id, "missing picture " + s.Art);
            foreach (var s in pack.Stories)
            {
                var where = "story " + s.Id;
                if (s.Origin != "traditional" && s.Origin != "adapted" && s.Origin != "original") Add(IssueKind.Error, where, "origin must be traditional, adapted or original");
                if (s.Source.Trim().Length == 0) Add(IssueKind.Error, where, "the source is empty");
                if (s.Pages.Count < 8 || s.Pages.Count > 12) Add(IssueKind.Warning, where, "has " + s.Pages.Count + " pages; the plan is 8 to 12");
                if (!hasArt(s.Cover)) Add(IssueKind.Error, where, "missing picture " + s.Cover);
                if (OddLetter(s.TitleSomali) != '\0') Add(IssueKind.Error, where, "the title has a letter that is not used in standard Somali spelling");
                for (var i = 0; i < s.Pages.Count; i++)
                {
                    var page = s.Pages[i];
                    var at = where + " page " + (i + 1);
                    Line(at, page.Somali, page.English, page.Audio, s.Review);
                    if (Array.IndexOf(Skies, page.Sky) < 0) Add(IssueKind.Error, at, "unknown sky " + page.Sky);
                    if (hasAudio(page.Audio) && page.WordStarts == null) Add(IssueKind.Warning, at, "the recording has no word timing");
                    foreach (var w in page.Thoughts) if (!hasArt(w.Art)) Add(IssueKind.Error, at, "missing picture " + w.Art);
                    foreach (var o in page.Objects)
                    {
                        if (!hasArt(o.Art)) Add(IssueKind.Error, at, "missing picture " + o.Art);
                        if (o.Width < 96 || o.Height < 96) Add(IssueKind.Error, at, o.Word.Id + " is too small to tap");
                        // the text panel covers the stage from y = 548
                        if (o.X < 0 || o.Y < 0 || o.X + o.Width > 1280 || o.Y + o.Height * 0.6f > 548) Add(IssueKind.Error, at, o.Word.Id + " is off the page or behind the text");
                    }
                    var over = CoversStar(page);
                    if (over != null) Add(IssueKind.Warning, at, "a touch on the star reaches " + over.Word.Id + " instead of " + page.Star);
                }
            }
            return issues;
        }

        /// <summary>A later picture that would catch a finger on the star, or null. A small child touches the star itself.</summary>
        static PageObject CoversStar(StoryPage page)
        {
            const float half = 12, edge = 10; // most of the star, and how far around a picture a touch still counts
            var star = page.Objects.FindIndex(o => o.Word.Id == page.Star);
            if (star < 0) return null;
            var s = page.Objects[star];
            float x = s.X + s.Width * page.StarX, y = s.Y + s.Height * page.StarY;
            for (var i = star + 1; i < page.Objects.Count; i++)
            {
                var o = page.Objects[i];
                if (o.Word.Id != page.Star && o.X - edge < x + half && x - half < o.X + o.Width + edge && o.Y - edge < y + half && y - half < o.Y + o.Height + edge) return o;
            }
            return null;
        }

        // Somali is written without p, v and z
        static char OddLetter(string s)
        {
            foreach (var c in s)
            {
                var l = char.ToLowerInvariant(c);
                if (char.IsLetter(l) && (l > 'z' || l < 'a' || l == 'p' || l == 'v' || l == 'z')) return c;
            }
            return '\0';
        }
    }

    public static class RecordingScript
    {
        /// <summary>A CSV for the voice actor: file name, Somali line, English meaning, emotion, review state.</summary>
        public static string Csv(ContentPack pack)
        {
            var sb = new System.Text.StringBuilder("File name,Somali line,English meaning,Emotion,Review\n");
            void Row(string audio, string so, string en, string emotion, string review)
            {
                sb.Append(audio).Append(".wav,").Append(Cell(so)).Append(',').Append(Cell(en)).Append(',').Append(Cell(emotion)).Append(',').Append(Cell(review)).Append('\n');
            }
            foreach (var p in pack.Phrases) Row(p.Audio, p.Somali, p.English, p.Emotion, p.Review);
            foreach (var s in pack.Stories) foreach (var page in s.Pages) Row(page.Audio, page.Somali, page.English, page.Emotion, s.Review);
            foreach (var g in pack.Groups) Row(g.Audio, g.Somali, g.English, "warm", g.Review);
            foreach (var l in pack.Letters) Row(l.Audio, l.Text, "the sound of the letter, not its name: " + l.Sound, "clear, short", l.Review);
            foreach (var w in pack.Words) Row(w.Audio, w.Somali, w.English, "clear, warm, a little slow", w.Review);
            return sb.ToString();
        }

        static string Cell(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
