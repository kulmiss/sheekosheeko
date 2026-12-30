using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>Drag every picture onto its shadow, three times.</summary>
    public sealed class ShadowGame
    {
        public const string Id = "shadows";
        public const int Rounds = 3;
        static readonly int[] PicturesAtSize = { 3, 4, 5 };

        readonly Profile _profile;
        readonly WordPicker _picker;
        readonly Queue<Word> _words;
        readonly int _size;
        readonly HashSet<Word> _placed = new HashSet<Word>();

        public ShadowGame(ContentPack content, Profile profile, WordPicker picker, SpacedReview review)
        {
            _profile = profile;
            _picker = picker;
            _size = PicturesAtSize[profile.SizeOf(Id)];
            var words = picker.Targets(profile, Rounds * _size, Clear(picker, content), WordPicker.ByEye);
            if (words.Count < Rounds * _size) throw new DataException("The shadow game needs " + Rounds * _size + " pictures with a clear shape.");
            foreach (var w in words) review.Play(profile, w.Id);
            _words = new Queue<Word>(words);
            Deal();
        }

        /// <summary>Things with a shape of their own. Of those that look alike, only one takes part in a game.</summary>
        static Predicate<Word> Clear(WordPicker picker, ContentPack content)
        {
            var all = content.GameWords.FindAll(w => w.Category != "colours" && w.Category != "numbers" && w.Category != "family" && w.Category != "body");
            picker.Shuffle(all);
            var looks = new HashSet<string>();
            var clear = new HashSet<Word>();
            foreach (var w in all) if (w.Look.Length == 0 || looks.Add(w.Look)) clear.Add(w);
            return clear.Contains;
        }

        public int Round { get; private set; }
        /// <summary>The shadows from left to right, and the pictures in another order.</summary>
        public readonly List<Word> Shadows = new List<Word>(), Pictures = new List<Word>();

        public bool RoundDone => _placed.Count == Shadows.Count;
        public bool Placed(Word w) => _placed.Contains(w);
        public bool Place(Word picture, int shadow) => Shadows[shadow] == picture && _placed.Add(picture);

        /// <summary>Returns false after the last round.</summary>
        public bool Next()
        {
            if (!RoundDone) throw new InvalidOperationException("Some pictures are not placed yet.");
            if (_words.Count == 0) { _profile.Win(Id); return false; }
            Round++;
            Deal();
            return true;
        }

        void Deal()
        {
            _placed.Clear();
            Shadows.Clear();
            for (var i = 0; i < _size; i++) Shadows.Add(_words.Dequeue());
            Pictures.Clear();
            Pictures.AddRange(Shadows);
            _picker.Shuffle(Pictures);
        }
    }

    /// <summary>Put things in the basket they belong to. The animals and the food come first, then another two groups.</summary>
    public sealed class SortGame
    {
        public const int Rounds = 2, Things = 6;
        const int Fewest = 2;

        readonly ContentPack _content;
        readonly WordPicker _picker;
        readonly SpacedReview _review;
        readonly Profile _profile;
        readonly Random _random;
        readonly HashSet<Word> _placed = new HashSet<Word>();

        public SortGame(ContentPack content, Profile profile, WordPicker picker, SpacedReview review, Random random)
        {
            _content = content;
            _profile = profile;
            _picker = picker;
            _review = review;
            _random = random;
            Deal(Group("animals"), Group("food"));
        }

        public int Round { get; private set; }
        /// <summary>The two baskets.</summary>
        public readonly WordGroup[] Baskets = new WordGroup[2];
        public readonly List<Word> Pictures = new List<Word>();

        public bool RoundDone => _placed.Count == Pictures.Count;
        public bool Placed(Word w) => _placed.Contains(w);
        public bool Place(Word w, int basket) => Baskets[basket].Id == w.Category && _placed.Add(w);

        /// <summary>Returns false after the last round.</summary>
        public bool Next()
        {
            if (!RoundDone) throw new InvalidOperationException("Some things are not in a basket yet.");
            if (Round == Rounds - 1) return false;
            Round++;
            var others = new List<WordGroup>(_content.Groups);
            _picker.Shuffle(others);
            // not the same two baskets again
            if ((others[0].Id == "animals" || others[0].Id == "food") && (others[1].Id == "animals" || others[1].Id == "food")) others.RemoveAt(0);
            Deal(others[0], others[1]);
            return true;
        }

        WordGroup Group(string id) => _content.Groups.Find(g => g.Id == id) ?? throw new DataException("There is no group \"" + id + "\" in words.json.");

        void Deal(WordGroup a, WordGroup b)
        {
            _placed.Clear();
            Baskets[0] = a;
            Baskets[1] = b;
            var first = Fewest + _random.Next(Things - 2 * Fewest + 1);
            Pictures.Clear();
            // the picture on the basket is not one of the things to sort, and nothing may fit in both
            Pictures.AddRange(_picker.Targets(_profile, first, w => w.Category == a.Id && w.Art != a.Art && w.NotWith != b.Id, WordPicker.ByEye));
            Pictures.AddRange(_picker.Targets(_profile, Things - first, w => w.Category == b.Id && w.Art != b.Art && w.NotWith != a.Id, WordPicker.ByEye));
            _picker.Shuffle(Pictures);
            foreach (var w in Pictures) _review.Play(_profile, w.Id);
        }
    }

    /// <summary>After a story: put three of its pages in the order they happened.</summary>
    public sealed class OrderGame
    {
        const int FewestPages = 5;

        /// <summary>Page numbers in story order, and the same three mixed up.</summary>
        public readonly List<int> Pages, Mixed;
        readonly HashSet<int> _placed = new HashSet<int>();

        public static bool Fits(Story story) => story.Pages.Count >= FewestPages;

        public OrderGame(Story story, Random random)
        {
            var n = story.Pages.Count;
            if (!Fits(story)) throw new InvalidOperationException("The story is too short for this game.");
            // one from the start, one from the middle and one from the end, so the order makes sense and is not a guess
            Pages = new List<int> { random.Next(2), 2 + random.Next(n - 4), n - 2 + random.Next(2) };
            Mixed = new List<int>(Pages);
            // never already in order
            var turn = 1 + random.Next(2);
            for (var i = 0; i < 3; i++) Mixed[i] = Pages[(i + turn) % 3];
            if (random.Next(2) == 0) (Mixed[0], Mixed[2]) = (Mixed[2], Mixed[0]);
            if (Mixed[0] == Pages[0] && Mixed[1] == Pages[1]) Mixed.Reverse();
        }

        public bool Finished => _placed.Count == Pages.Count;
        public bool Placed(int page) => _placed.Contains(page);
        public bool Place(int page, int spot) => Pages[spot] == page && _placed.Add(page);
    }
}
