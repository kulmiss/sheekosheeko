using System;
using System.Collections.Generic;

namespace Sheeko.Core
{
    public enum Choice { Ignored, Right, TryAgain }

    public sealed class WordRound
    {
        public Word Target;
        public List<Word> Options;
        /// <summary>The child has never met this word, so show the picture with it before asking.</summary>
        public bool IsNewWord;
        /// <summary>The picture stays beside the question, because the word has no recording and most children play alone before they can read.</summary>
        public bool Helped;
        public readonly HashSet<string> Missed = new HashSet<string>();
        public bool Solved;
    }

    /// <summary>
    /// Five questions, one word each: "which picture is this?". The camel run and the listening game both use it.
    /// There is no way to lose and no timer. Difficulty moves quietly: two first-try answers in a row step it up, a miss steps it down.
    /// </summary>
    public sealed class WordGame
    {
        public const int Questions = 5, TopLevel = 2;
        static readonly int[] UsualChoices = { 2, 3, 3 };

        readonly Profile _profile;
        readonly WordPicker _picker;
        readonly SpacedReview _review;
        readonly List<Word> _targets;
        readonly int[] _choices;
        readonly Predicate<Word> _silent;

        /// <summary>choices is how many pictures to show at level 0, 1 and 2. silent tells which words cannot be heard yet; the picture helps with those.</summary>
        public WordGame(Profile profile, WordPicker picker, SpacedReview review, int[] choices = null, Predicate<Word> silent = null)
        {
            _silent = silent;
            _choices = choices ?? UsualChoices;
            _profile = profile;
            _picker = picker;
            _review = review;
            _targets = picker.Targets(profile, Questions, null, silent == null ? null : new Predicate<Word>(w => !silent(w)));
            if (_targets.Count == 0) throw new DataException("There are no words to play with.");
        }

        public int QuestionCount => _targets.Count;
        /// <summary>How many questions are solved.</summary>
        public int Reached { get; private set; }
        public bool Finished => Reached == QuestionCount;
        public WordRound Round { get; private set; }

        /// <summary>Starts the next question.</summary>
        public WordRound NextRound()
        {
            if (Finished) throw new InvalidOperationException("The game is already finished.");
            if (Round != null && !Round.Solved) throw new InvalidOperationException("The current question is not solved yet.");
            var target = _targets[Reached];
            var level = _profile.Level;
            Round = new WordRound { Target = target, Options = _picker.Options(target, _choices[level], level == TopLevel), IsNewWord = !_profile.Knows(target.Id), Helped = _silent != null && _silent(target) };
            _review.Play(_profile, target.Id);
            return Round;
        }

        public Choice Choose(string wordId)
        {
            var r = Round;
            if (r == null || r.Solved || r.Missed.Contains(wordId) || !r.Options.Exists(w => w.Id == wordId)) return Choice.Ignored;
            if (wordId != r.Target.Id)
            {
                if (r.Missed.Count == 0) { Record(r, false); Adapt(false); }
                r.Missed.Add(wordId);
                return Choice.TryAgain;
            }
            r.Solved = true;
            if (r.Missed.Count == 0)
            {
                Record(r, true);
                Adapt(true);
            }
            Reached++;
            return Choice.Right;
        }

        void Record(WordRound r, bool firstTry)
        {
            if (r.Helped) _review.AnswerWithHelp(_profile, r.Target.Id, firstTry);
            else _review.Answer(_profile, r.Target.Id, firstTry);
        }

        void Adapt(bool firstTry)
        {
            if (!firstTry)
            {
                _profile.Streak = 0;
                _profile.Level = Math.Max(0, _profile.Level - 1);
            }
            else if (++_profile.Streak >= 2)
            {
                _profile.Streak = 0;
                _profile.Level = Math.Min(TopLevel, _profile.Level + 1);
            }
        }
    }
}
