using System;

namespace Sheeko.Core
{
    /// <summary>
    /// Decides when a word comes back. A right answer on or after the due day moves it up one box; a miss moves it down one box
    /// and brings it back the same day. Extra practice on the same day never moves it up, so a child cannot rush through.
    /// </summary>
    public sealed class SpacedReview
    {
        static readonly int[] DaysUntilNext = { 0, 1, 2, 4, 7, 14 };
        public const int TopBox = 5;

        readonly IClock _clock;
        public SpacedReview(IClock clock) { _clock = clock; }

        /// <summary>The child met the word by tapping it or being shown it.</summary>
        public void Meet(Profile profile, string wordId)
        {
            var r = profile.Word(wordId);
            if (r.Seen < int.MaxValue) r.Seen++;
            // the same when the device clock was moved back: IsDue looks at the day of the last meeting, and that is today from now on
            if ((r.Seen == 1 && !r.Answered) || r.Last > _clock.Today) r.Due = _clock.Today;
            r.Last = _clock.Today;
        }

        /// <summary>The word takes part in a game.</summary>
        public void Play(Profile profile, string wordId)
        {
            Meet(profile, wordId);
            profile.Word(wordId).Game = _clock.Today;
        }

        /// <summary>How long ago the word was in a game. A day in the future comes from a clock that was moved back, and the word must not wait for that day.</summary>
        public int DaysSinceGame(WordRecord r) => r.Game > _clock.Today ? 9999 : (int)Math.Min(9999, (long)_clock.Today - r.Game);

        /// <summary>The result of one game question. firstTry is false when the child needed another go.</summary>
        public void Answer(Profile profile, string wordId, bool firstTry)
        {
            var r = profile.Word(wordId);
            var today = _clock.Today;
            r.Seen = Math.Max(1, r.Seen);
            if (firstTry)
            {
                if (IsDue(r))
                {
                    r.Box = Math.Min(TopBox, r.Box + 1);
                    r.Due = today + DaysUntilNext[r.Box];
                }
                r.Right++;
                r.Weak = false;
            }
            else
            {
                r.Box = Math.Max(0, r.Box - 1);
                r.Due = today;
                r.Missed++;
                r.Weak = true;
            }
            r.Last = today;
        }

        /// <summary>
        /// The child found a picture that stood beside the question. It does not show that the word is known, so nothing moves up,
        /// but a word that was missed stops coming first.
        /// </summary>
        public void AnswerWithHelp(Profile profile, string wordId, bool firstTry)
        {
            var r = profile.Word(wordId);
            var today = _clock.Today;
            r.Seen = Math.Max(1, r.Seen);
            // a word asked with its recording earlier still takes its turn
            if (firstTry && r.Answered && IsDue(r)) r.Due = today + DaysUntilNext[Math.Max(1, r.Box)];
            r.Weak = !firstTry;
            r.Last = today;
        }

        public bool IsDue(WordRecord r)
        {
            // if the device clock was moved back, a word must not vanish until that far-off day comes round again
            if (r.Last > _clock.Today) return true;
            return r.Due <= _clock.Today;
        }
    }
}
