using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    /// <summary>Chooses which words a game asks about, and the pictures shown beside the right one.</summary>
    public sealed class WordPicker
    {
        /// <summary>At most this many never-met words in one game, as long as there are enough others.</summary>
        public const int MaxNewWords = 2;

        /// <summary>For games where the word is seen, not asked by its sound.</summary>
        public static readonly Predicate<Word> ByEye = w => false;

        readonly ContentPack _content;
        readonly SpacedReview _review;
        readonly Random _random;

        public WordPicker(ContentPack content, SpacedReview review, Random random)
        {
            _content = content;
            _review = review;
            _random = random;
        }

        /// <summary>
        /// Different words, most useful first: a few missed words, then story words that were in no game yet, then words due for review,
        /// then met words, the ones that were longest in no game first, then a few new ones, then words that are not due yet. A place or two is kept
        /// for new words, so a child who knows some still meets the rest.
        /// heard tells which words the child must know by their sound, and only those can be due: nothing else shows that a word is known,
        /// so without it they would stay due, and the child would get the same few words for ever. Null means every word.
        /// </summary>
        public List<Word> Targets(Profile profile, int count, Predicate<Word> allowed = null, Predicate<Word> heard = null)
        {
            var story = new HashSet<string>();
            foreach (var s in _content.Stories)
                if (profile.Stories.TryGetValue(s.Id, out var r) && r.Finished > 0)
                    foreach (var id in s.Practise) story.Add(id);

            var ranked = new List<KeyValuePair<double, Word>>();
            foreach (var w in _content.GameWords)
            {
                if (allowed != null && !allowed(w)) continue;
                var byEar = heard == null || heard(w);
                ranked.Add(new KeyValuePair<double, Word>(Rank(profile, w, story, byEar) + Within(profile, w, byEar), w));
            }
            ranked.Sort((a, b) => a.Key.CompareTo(b.Key));
            // missed words come first, but never fill the game: a child who misses everything still gets other words
            // A game for the eye cannot show that a missed word is known now, so there each of them comes first only now and then
            var byEye = heard == ByEye;
            var mostMissed = byEye ? 1 : 2;
            var missed = ranked.FindAll(p => profile.Words.TryGetValue(p.Value.Id, out var r) && r.Weak && (!byEye || _review.DaysSinceGame(r) > 2));
            Shuffle(missed);
            if (missed.Count > mostMissed) missed.RemoveRange(mostMissed, missed.Count - mostMissed);
            ranked.RemoveAll(missed.Contains);
            ranked.InsertRange(0, missed);

            var kept = ranked.FindAll(p => !profile.Knows(p.Value.Id));
            // once all are met, the words that were never asked, or a long row of due ones would keep them waiting
            if (kept.Count == 0) kept = ranked.FindAll(p => !profile.Word(p.Value.Id).Answered && (heard == null || heard(p.Value)));
            var places = Math.Min(kept.Count, count < 2 ? 0 : count < 6 ? 1 : MaxNewWords);
            var result = new List<Word>();
            for (var i = 0; i < places; i++) result.Add(kept[i].Value);
            var held = new List<Word>();
            var fresh = places;
            foreach (var pair in ranked)
            {
                if (result.Count >= count) break;
                if (result.Contains(pair.Value)) continue;
                if (!profile.Knows(pair.Value.Id) && ++fresh > MaxNewWords) { held.Add(pair.Value); continue; }
                result.Add(pair.Value);
            }
            foreach (var w in held)
            {
                if (result.Count == count) break;
                result.Add(w);
            }
            Shuffle(result);
            return result;
        }

        // the order of words with the same rank: by chance, and words without answers come back evenly. Taps in the stories do not count,
        // or a child who likes the girl in a story would never meet her in a game
        double Within(Profile profile, Word w, bool byEar)
        {
            var chance = _random.NextDouble();
            if (!profile.Words.TryGetValue(w.Id, out var r) || (byEar && r.Answered)) return chance;
            return 0.99 / (1 + _review.DaysSinceGame(r) + chance);
        }

        int Rank(Profile profile, Word w, HashSet<string> story, bool byEar)
        {
            profile.Words.TryGetValue(w.Id, out var r);
            var answered = r != null && r.Answered;
            // only until their first game. Without recordings no word is ever answered, and they would crowd out all the others
            if (story.Contains(w.Id) && !answered && (r == null || r.Game == 0)) return 1;
            if (answered && byEar) return r.Weak ? 4 : _review.IsDue(r) ? 2 : 5;
            return answered || (r != null && r.Seen > 0) ? 3 : 4;
        }

        /// <summary>The right word and size - 1 others, shuffled. With sameGroup the others come from its own category first.</summary>
        public List<Word> Options(Word target, int size, bool sameGroup)
        {
            var near = new List<Word>();
            var far = new List<Word>();
            foreach (var w in _content.GameWords)
                if (w != target) (w.Category == target.Category ? near : far).Add(w);
            Shuffle(near);
            Shuffle(far);
            var result = new List<Word> { target };
            foreach (var list in sameGroup ? new[] { near, far } : new[] { far, near })
                foreach (var w in list)
                    if (result.Count < size) result.Add(w);
            Shuffle(result);
            return result;
        }

        public void Shuffle<T>(List<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = _random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
