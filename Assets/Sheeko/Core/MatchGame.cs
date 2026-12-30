using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    public enum MatchResult { Ignored, Picked, PutBack, Pair, NoPair }

    /// <summary>Four pictures and four words to pair up. A wrong pair is simply put back.</summary>
    public sealed class MatchGame
    {
        public const int Pairs = 4;

        readonly bool _helped;
        readonly Profile _profile;
        readonly SpacedReview _review;
        readonly HashSet<string> _done = new HashSet<string>(), _missed = new HashSet<string>();

        public readonly List<Word> Pictures, Names;

        /// <summary>helped: the words stand under the pictures as well, so a child can match their shapes. That shows nothing about knowing them.</summary>
        public MatchGame(Profile profile, WordPicker picker, SpacedReview review, Random random, bool helped = false)
        {
            _helped = helped;
            _profile = profile;
            _review = review;
            Pictures = picker.Targets(profile, Pairs, null, helped ? WordPicker.ByEye : null);
            Names = new List<Word>(Pictures);
            for (var i = Names.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (Names[i], Names[j]) = (Names[j], Names[i]);
            }
            foreach (var w in Pictures) _review.Play(profile, w.Id);
        }

        /// <summary>What is picked now, or null.</summary>
        public string Picture { get; private set; }
        public string Name { get; private set; }
        /// <summary>The two that did not fit, after NoPair.</summary>
        public string WrongPicture { get; private set; }
        public string WrongName { get; private set; }

        public bool Done(string id) => _done.Contains(id);
        public bool Finished => _done.Count == Pictures.Count;

        public MatchResult Pick(bool picture, string id)
        {
            if (_done.Contains(id) || !Pictures.Exists(w => w.Id == id)) return MatchResult.Ignored;
            WrongPicture = WrongName = null;
            if ((picture ? Picture : Name) == id)
            {
                if (picture) Picture = null; else Name = null;
                return MatchResult.PutBack;
            }
            if (picture) Picture = id; else Name = id;
            if (Picture == null || Name == null) return MatchResult.Picked;

            var fits = Picture == Name;
            var isLastPair = _done.Count == Pictures.Count - 1;
            if (fits)
            {
                _done.Add(id);
                // the last pair left is no test, because nothing else is there to pick
                if (!_helped && !isLastPair && !_missed.Contains(id)) _review.Answer(_profile, id, true);
            }
            else
            {
                WrongPicture = Picture;
                WrongName = Name;
                // a mix-up says something about both words
                foreach (var w in new[] { Picture, Name }) if (_missed.Add(w) && !_helped) _review.Answer(_profile, w, false);
            }
            Picture = Name = null;
            return fits ? MatchResult.Pair : MatchResult.NoPair;
        }
    }
}
