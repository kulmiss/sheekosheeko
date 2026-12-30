using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
#pragma warning disable UAL0010, UAL0013 // the letter pairs never change
    /// <summary>
    /// Build a word from its letters under the picture. The letters stand faintly in their places, so a child who cannot read yet
    /// matches their shapes. Longer words, and later two letters too many, come as the child gets better.
    /// </summary>
    public sealed class SpellGame
    {
        public const int WordsPerGame = 4, ExtraLetters = 2;
        public const string Id = "spell";
        static readonly int[] MostLetters = { 4, 5, 7 };
        // letters that are written with two signs, and the long vowels, as they are in the Somali alphabet
        static readonly HashSet<string> Pairs = new HashSet<string> { "kh", "sh", "dh", "aa", "ee", "ii", "oo", "uu" };

        readonly Profile _profile;
        readonly WordPicker _picker;
        readonly SpacedReview _review;
        readonly Random _random;
        readonly List<Word> _words;
        readonly List<string> _alphabet = new List<string>();
        readonly int _size;

        public SpellGame(ContentPack content, Profile profile, WordPicker picker, SpacedReview review, Random random)
        {
            _profile = profile;
            _picker = picker;
            _review = review;
            _random = random;
            _size = profile.SizeOf(Id);
            foreach (var l in content.Letters) _alphabet.Add(l.Text);
            _words = picker.Targets(profile, WordsPerGame, w => Split(w.Somali).Count <= MostLetters[_size], WordPicker.ByEye);
            if (_words.Count == 0) throw new DataException("There are no words short enough to build.");
            Deal();
        }

        public static List<string> Split(string word)
        {
            var letters = new List<string>();
            for (var i = 0; i < word.Length; i++)
            {
                var two = i + 1 < word.Length ? word.Substring(i, 2) : "";
                if (Pairs.Contains(two)) { letters.Add(two); i++; }
                else letters.Add(word.Substring(i, 1));
            }
            return letters;
        }

        /// <summary>The number of finished words.</summary>
        public int Reached { get; private set; }
        public Word Word => _words[Reached];
        public int WordCount => _words.Count;
        /// <summary>The letters of the word in order.</summary>
        public List<string> Letters { get; private set; }
        /// <summary>The letters to choose from.</summary>
        public List<string> Tiles { get; private set; }
        /// <summary>Which places are filled.</summary>
        public bool[] Filled { get; private set; }
        public bool WordDone => Array.TrueForAll(Filled, f => f);
        /// <summary>The first empty place, or -1.</summary>
        public int NextPlace => Array.IndexOf(Filled, false);

        /// <summary>Puts a letter in a place. Returns false when it does not belong there.</summary>
        public bool Place(string letter, int place)
        {
            if (Filled[place]) return false;
            if (Letters[place] != letter) return false;
            // the review is not told, because copying faint letters does not show that the word is known
            return Filled[place] = true;
        }

        /// <summary>Goes to the next word. Returns false after the last one.</summary>
        public bool Next()
        {
            if (!WordDone) throw new InvalidOperationException("The word is not finished yet.");
            if (Reached == _words.Count - 1) { _profile.Win(Id); return false; }
            Reached++;
            Deal();
            return true;
        }

        void Deal()
        {
            _review.Play(_profile, Word.Id);
            Letters = Split(Word.Somali);
            Filled = new bool[Letters.Count];
            Tiles = new List<string>(Letters);
            for (var i = 0; _size == MostLetters.Length - 1 && i < ExtraLetters; i++)
            {
                var others = _alphabet.FindAll(l => !Tiles.Contains(l));
                Tiles.Add(others[_random.Next(others.Count)]);
            }
            _picker.Shuffle(Tiles);
        }
    }
}
