using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    public sealed class Word
    {
        public string Id, Somali, English, Category, Art, Audio, React, Regional, Review;
        public bool InGames;
        /// <summary>A group this word could belong to as well, so sorting never asks to choose between the two. Empty for most words.</summary>
        public string NotWith;
        /// <summary>Words with the same look have nearly the same outline, such as a cup and a glass. Empty for most words.</summary>
        public string Look;
    }

    public sealed class Phrase
    {
        public string Id, Somali, English, Audio, Emotion, Review;
    }

    public sealed class Sticker
    {
        public string Id, Art;
        /// <summary>How wide it is in the camp, on the 1280 x 720 stage.</summary>
        public float Size;
        /// <summary>Flies may be put in the sky. Still ones, such as a tree, do not dance.</summary>
        public bool Flies, Still;
    }

    /// <summary>A group of words, such as the animals.</summary>
    public sealed class WordGroup
    {
        public string Id, Somali, English, Art, Audio, Review;
    }

    /// <summary>One letter of the Somali alphabet, with a word that has it.</summary>
    public sealed class Letter
    {
        public string Id, Text, Sound, Audio, Review;
        public Word Word;
        /// <summary>The lines to trace, in writing order, as points in a box 160 high and Width wide.</summary>
        public List<Point[]> Strokes;
        public float Width;
    }

    /// <summary>Stars to join in order. The points sit on the 200 x 200 drawing of the word.</summary>
    public sealed class StarPicture
    {
        public Word Word;
        public Point[] Points;
    }

    /// <summary>The text of the content files.</summary>
    public sealed class ContentFiles
    {
        public string Words, Phrases, Stickers, Letters, StarPictures, Parents;
        public readonly List<string> Stories = new List<string>();
    }

    /// <summary>Something on a story page that can be tapped. Positions use the 1280 x 720 stage, from the top left.</summary>
    public sealed class PageObject
    {
        public Word Word;
        public string Art;
        public float X, Y, Width, Height;
        public bool Flip;
    }

    public sealed class StoryPage
    {
        public const float UsualStarX = 0.9f, UsualStarY = 0.04f;
        public string Sky, Somali, English, Audio, Emotion;
        /// <summary>The word whose picture hides the golden star.</summary>
        public string Star;
        /// <summary>Where the star sits on that picture, as a part of its width and height from the top left.</summary>
        public float StarX, StarY;
        /// <summary>When each word starts, in seconds from the start of the recording. Null until a recording is timed.</summary>
        public float[] WordStarts;
        /// <summary>The word whose picture thinks of something, or null. The thoughts are drawn in a bubble, for children who cannot read.</summary>
        public string Thinks;
        public readonly List<Word> Thoughts = new List<Word>();
        /// <summary>The top left corner of the bubble.</summary>
        public float BubbleX, BubbleY;
        public readonly List<PageObject> Objects = new List<PageObject>();
        /// <summary>The page text split at spaces, with its punctuation.</summary>
        public string[] Tokens;
    }

    public sealed class Story
    {
        public string Id, TitleSomali, TitleEnglish, Origin, Source, Review, Cover, Sticker;
        public readonly List<string> Practise = new List<string>();
        public readonly List<StoryPage> Pages = new List<StoryPage>();
    }

    /// <summary>Everything the app teaches, read from the files in Assets/Sheeko/Content.</summary>
    public sealed class ContentPack
    {
        public const string NeedsReview = "NEEDS NATIVE REVIEW";
        public const int FormatVersion = 1;

        public readonly List<Word> Words = new List<Word>();
        public readonly List<Word> GameWords = new List<Word>();
        public readonly List<Story> Stories = new List<Story>();
        public readonly List<Phrase> Phrases = new List<Phrase>();
        public readonly List<Sticker> Stickers = new List<Sticker>();
        public readonly List<string> StarterStickers = new List<string>();
        public readonly List<WordGroup> Groups = new List<WordGroup>();
        public readonly List<Letter> Letters = new List<Letter>();
        public readonly List<StarPicture> StarPictures = new List<StarPicture>();
        public ParentText Parents { get; private set; }

        readonly Dictionary<string, Word> _words = new Dictionary<string, Word>();
        readonly Dictionary<string, Phrase> _phrases = new Dictionary<string, Phrase>();
        readonly Dictionary<string, Sticker> _stickers = new Dictionary<string, Sticker>();

        public static ContentPack Load(ContentFiles files)
        {
            var pack = new ContentPack();
            In("words.json", () => pack.ReadWords(Json.ParseObject(files.Words)));
            In("phrases.json", () => pack.ReadPhrases(Json.ParseObject(files.Phrases)));
            In("stickers.json", () => pack.ReadStickers(Json.ParseObject(files.Stickers)));
            In("letters.json", () => pack.ReadLetters(Json.ParseObject(files.Letters)));
            In("star_pictures.json", () => pack.ReadStarPictures(Json.ParseObject(files.StarPictures)));
            In("parents.json", () => pack.Parents = new ParentText(Checked(Json.ParseObject(files.Parents))));
            var n = 0;
            foreach (var text in files.Stories)
            {
                n++;
                In("story file " + n, () => pack.ReadStory(Json.ParseObject(text)));
            }
            return pack;
        }

        public bool TryWord(string id, out Word word) { word = null; return id != null && _words.TryGetValue(id, out word); }
        public Word Word(string id) => TryWord(id, out var w) ? w : throw new DataException("There is no word \"" + id + "\" in words.json.");
        public Phrase Phrase(string id) => _phrases.TryGetValue(id, out var p) ? p : throw new DataException("There is no phrase \"" + id + "\" in phrases.json.");
        public Sticker Sticker(string id) => _stickers.TryGetValue(id, out var s) ? s : throw new DataException("There is no sticker \"" + id + "\" in stickers.json.");
        public bool HasSticker(string id) => id != null && _stickers.ContainsKey(id);

        public Story Story(string id)
        {
            foreach (var s in Stories) if (s.Id == id) return s;
            throw new DataException("There is no story \"" + id + "\".");
        }

        static void In(string file, Action read)
        {
            try { read(); }
            catch (DataException e) { throw new DataException(file + ": " + e.Message); }
        }

        static JsonObject Checked(JsonObject o) { CheckVersion(o); return o; }

        static void CheckVersion(JsonObject o)
        {
            if (o.Int("version") != FormatVersion) throw new DataException("version must be " + FormatVersion + ".");
        }

        void ReadWords(JsonObject o)
        {
            CheckVersion(o);
            foreach (var j in o.Objects("groups"))
                Groups.Add(new WordGroup { Id = j.Text("id"), Somali = j.Text("so"), English = j.Text("en"), Art = j.Text("art"), Audio = j.Text("audio"), Review = j.Text("review") });
            foreach (var j in o.Objects("words"))
            {
                var w = new Word
                {
                    Id = j.Text("id"), Somali = j.Text("so"), English = j.Text("en"), Category = j.Text("category"), Art = j.Text("art"), Audio = j.Text("audio"),
                    React = j.Text("react", "hop"), Regional = j.Text("regional", ""), Review = j.Text("review"), InGames = j.Bool("inGames", true),
                    NotWith = j.Text("notWith", ""), Look = j.Text("look", "")
                };
                if (_words.ContainsKey(w.Id)) throw new DataException("The word id \"" + w.Id + "\" is used twice.");
                _words.Add(w.Id, w);
                Words.Add(w);
                if (!w.InGames) continue;
                if (w.NotWith.Length > 0 && !Groups.Exists(g => g.Id == w.NotWith)) throw new DataException("The word \"" + w.Id + "\" has notWith \"" + w.NotWith + "\", which is not a group.");
                if (!Groups.Exists(g => g.Id == w.Category)) throw new DataException("The word \"" + w.Id + "\" is in the group \"" + w.Category + "\", which does not exist.");
                GameWords.Add(w);
            }
        }

        void ReadPhrases(JsonObject o)
        {
            CheckVersion(o);
            foreach (var j in o.Objects("phrases"))
            {
                var p = new Phrase { Id = j.Text("id"), Somali = j.Text("so"), English = j.Text("en"), Audio = j.Text("audio"), Emotion = j.Text("emotion"), Review = j.Text("review") };
                if (_phrases.ContainsKey(p.Id)) throw new DataException("The phrase id \"" + p.Id + "\" is used twice.");
                _phrases.Add(p.Id, p);
                Phrases.Add(p);
            }
        }

        void ReadStickers(JsonObject o)
        {
            CheckVersion(o);
            foreach (var j in o.Objects("stickers"))
            {
                var s = new Sticker { Id = j.Text("id"), Art = j.Text("art"), Size = (float)j.Number("size"), Flies = j.Bool("flies", false), Still = j.Bool("still", false) };
                if (_stickers.ContainsKey(s.Id)) throw new DataException("The sticker id \"" + s.Id + "\" is used twice.");
                _stickers.Add(s.Id, s);
                Stickers.Add(s);
            }
            foreach (var id in o.Texts("starters")) StarterStickers.Add(Sticker(id).Id);
        }

        void ReadLetters(JsonObject o)
        {
            CheckVersion(o);
            var shapes = o.Object("glyphs");
            foreach (var j in o.Objects("letters"))
            {
                var l = new Letter { Id = j.Text("id"), Text = j.Text("text"), Sound = j.Text("sound"), Audio = j.Text("audio"), Review = j.Text("review"), Word = Word(j.Text("word")) };
                if (Letters.Exists(x => x.Id == l.Id)) throw new DataException("The letter id \"" + l.Id + "\" is used twice.");
                l.Strokes = LetterShapes.Lines(l.Text, shapes);
                l.Width = LetterShapes.WidthOf(l.Text);
                Letters.Add(l);
            }
        }

        void ReadStarPictures(JsonObject o)
        {
            CheckVersion(o);
            foreach (var j in o.Objects("pictures"))
            {
                var word = Word(j.Text("word"));
                var list = j.List("points");
                if (list.Count % 2 != 0 || list.Count < 6 || list.Count > 20) throw new DataException("The picture \"" + word.Id + "\" needs 3 to 10 points, each with an x and a y.");
                var points = new Point[list.Count / 2];
                for (var i = 0; i < points.Length; i++)
                {
                    if (!(list[i * 2] is double x) || !(list[i * 2 + 1] is double y)) throw new DataException("The picture \"" + word.Id + "\" has a point that is not a number.");
                    points[i] = new Point((float)x, (float)y);
                }
                StarPictures.Add(new StarPicture { Word = word, Points = points });
            }
        }

        void ReadStory(JsonObject o)
        {
            CheckVersion(o);
            var story = new Story
            {
                Id = o.Text("id"), TitleSomali = o.Text("titleSo"), TitleEnglish = o.Text("titleEn"), Origin = o.Text("origin"), Source = o.Text("source"),
                Review = o.Text("review"), Cover = o.Text("cover"), Sticker = Sticker(o.Text("sticker")).Id
            };
            foreach (var s in Stories) if (s.Id == story.Id) throw new DataException("The story id \"" + story.Id + "\" is used twice.");
            foreach (var id in o.Texts("practise"))
            {
                if (!Word(id).InGames) throw new DataException("The practise word \"" + id + "\" is not allowed in games.");
                story.Practise.Add(id);
            }
            foreach (var j in o.Objects("pages"))
            {
                try { story.Pages.Add(ReadPage(j)); }
                catch (DataException e) { throw new DataException("page " + (story.Pages.Count + 1) + ": " + e.Message); }
            }
            if (story.Pages.Count == 0) throw new DataException("A story needs at least one page.");
            Stories.Add(story);
        }

        StoryPage ReadPage(JsonObject j)
        {
            var page = new StoryPage
            {
                Sky = j.Text("sky"), Somali = j.Text("so"), English = j.Text("en"), Audio = j.Text("audio"), Emotion = j.Text("emotion", ""), Star = j.Text("star", null),
                StarX = j.Has("starX") ? (float)j.Number("starX") : StoryPage.UsualStarX, StarY = j.Has("starY") ? (float)j.Number("starY") : StoryPage.UsualStarY
            };
            page.Tokens = page.Somali.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (page.Tokens.Length == 0) throw new DataException("The Somali text is empty.");
            foreach (var o in j.Objects("objects"))
            {
                var word = Word(o.Text("word"));
                page.Objects.Add(new PageObject
                {
                    Word = word, Art = o.Text("art", word.Art), X = (float)o.Number("x"), Y = (float)o.Number("y"),
                    Width = (float)o.Number("w"), Height = (float)o.Number("h"), Flip = o.Bool("flip", false)
                });
            }
            if (j.Has("thinks"))
            {
                page.Thinks = j.Text("thinks");
                foreach (var id in j.Texts("thoughts")) page.Thoughts.Add(Word(id));
                page.BubbleX = (float)j.Number("bubbleX");
                page.BubbleY = (float)j.Number("bubbleY");
                if (page.Thoughts.Count == 0) throw new DataException("The thought bubble is empty.");
                if (!page.Objects.Exists(o => o.Word.Id == page.Thinks)) throw new DataException("\"" + page.Thinks + "\" has a thought but is not on the page.");
            }
            if (j.Has("wordStarts"))
            {
                var list = j.List("wordStarts");
                if (list.Count != page.Tokens.Length) throw new DataException("wordStarts has " + list.Count + " times for " + page.Tokens.Length + " words.");
                page.WordStarts = new float[list.Count];
                for (var i = 0; i < list.Count; i++)
                {
                    page.WordStarts[i] = list[i] is double d ? (float)d : throw new DataException("wordStarts holds something that is not a number.");
                    if (page.WordStarts[i] < 0 || (i > 0 && page.WordStarts[i] <= page.WordStarts[i - 1])) throw new DataException("wordStarts must rise from 0 or later.");
                }
            }
            if (page.Star != null && !page.Objects.Exists(o => o.Word.Id == page.Star)) throw new DataException("The star is on \"" + page.Star + "\", which is not on the page.");
            return page;
        }
    }
}
