using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    public class LearningTests
    {
        ContentPack _pack;
        FakeClock _clock;
        SpacedReview _review;
        Profile _child;

        [SetUp]
        public void SetUp()
        {
            _pack = TestData.RealContent();
            _clock = new FakeClock();
            _review = new SpacedReview(_clock);
            _child = TestData.NewProfile(_pack);
        }

        WordPicker Picker(int seed) => new WordPicker(_pack, _review, new Random(seed));

        [Test]
        public void ARightAnswerSpacesTheWordOut()
        {
            var gaps = new List<int>();
            for (var i = 0; i < 6; i++)
            {
                _review.Answer(_child, "geel", true);
                gaps.Add(_child.Word("geel").Due - _clock.Today);
                _clock.Today = _child.Word("geel").Due;
            }
            Assert.AreEqual(new[] { 1, 2, 4, 7, 14, 14 }, gaps);
        }

        [Test]
        public void PractisingAllDayDoesNotMoveAWordUpTwice()
        {
            for (var i = 0; i < 10; i++) _review.Answer(_child, "geel", true);
            Assert.AreEqual(1, _child.Word("geel").Box);
        }

        [Test]
        public void AMissBringsTheWordBackTheSameDay()
        {
            _review.Answer(_child, "geel", true);
            _review.Answer(_child, "geel", false);
            var r = _child.Word("geel");
            Assert.IsTrue(_review.IsDue(r) && r.Weak);
            Assert.AreEqual(0, r.Box);
        }

        [Test]
        public void MovingTheClockBackDoesNotHideWords()
        {
            _clock.Today = 20000;
            _review.Answer(_child, "geel", true);
            _clock.Today = 9000;
            Assert.IsTrue(_review.IsDue(_child.Word("geel")));
            _review.Answer(_child, "geel", true);
            Assert.AreEqual(9002, _child.Word("geel").Due);
        }

        [Test]
        public void MeetingAWordAfterTheClockWasMovedBackDoesNotHideIt()
        {
            _clock.Today = 20000;
            _review.Answer(_child, "geel", true);
            _clock.Today = 9000;
            _review.Meet(_child, "geel"); // every game does this before it asks
            Assert.IsTrue(_review.IsDue(_child.Word("geel")));
            _review.Answer(_child, "geel", true);
            Assert.AreEqual(9002, _child.Word("geel").Due);
        }

        [Test]
        public void StoryWordsDoNotCrowdOutTheOthersWithoutRecordings()
        {
            foreach (var story in _pack.Stories)
            {
                var s = new StorySession(story, _child, _review);
                while (s.Next()) { }
            }
            var last = new Dictionary<string, int>();
            for (var day = 0; day < 200; day++, _clock.Today++)
            {
                var g = new WordGame(_child, Picker(day), _review, null, w => true);
                while (!g.Finished) { var id = g.NextRound().Target.Id; last[id] = day; g.Choose(id); }
            }
            Assert.AreEqual(_pack.GameWords.Count, last.Count, "words that were asked");
            Assert.GreaterOrEqual(last.Values.Min(), 100, "a word was forgotten");
        }

        [Test]
        public void AFewWeeksOfMixedPlayWithoutRecordingsKeepEveryWordAlive()
        {
            var random = new Random(3);
            var last = new Dictionary<string, int>();
            for (var day = 0; day < 60; day++, _clock.Today++)
                for (var n = 0; n < 4; n++)
                {
                    var picker = Picker(day * 10 + n);
                    switch (random.Next(7))
                    {
                        case 0: var s = new StorySession(_pack.Stories[random.Next(_pack.Stories.Count)], _child, _review); do foreach (var o in s.Page.Objects) s.Tap(o); while (s.Next()); break;
                        case 1: new MemoryGame(_child, picker, _review); _child.Win(MemoryGame.Id); break;
                        case 2: new MatchGame(_child, picker, _review, random, true); break;
                        case 3: new ShadowGame(_pack, _child, picker, _review); _child.Win(ShadowGame.Id); break;
                        case 4: new SortGame(_pack, _child, picker, _review, random); break;
                        case 5: new SpellGame(_pack, _child, picker, _review, random); _child.Win(SpellGame.Id); break;
                        default:
                            var g = new WordGame(_child, picker, _review, null, w => true);
                            while (!g.Finished) { var r = g.NextRound(); if (random.Next(4) == 0) g.Choose(r.Options.Find(o => o != r.Target).Id); g.Choose(r.Target.Id); }
                            break;
                    }
                    foreach (var w in _child.Words)
                    {
                        if (w.Value.Game == _clock.Today) last[w.Key] = day;
                    }
                }
            CollectionAssert.IsEmpty(_pack.GameWords.Where(w => !last.ContainsKey(w.Id)).Select(w => w.Id + " " + _child.Word(w.Id).Seen), "words that never came up");
            Assert.GreaterOrEqual(last.Values.Min(), 20, "a word was forgotten: " + string.Join(", ", last.Where(p => p.Value < 20)));
        }

        [Test]
        public void TheFirstGameAfterTheStoryUsesTheStoryWords()
        {
            FinishStory();
            for (var seed = 0; seed < 50; seed++)
            {
                var ids = Picker(seed).Targets(_child, 5).Select(w => w.Id);
                CollectionAssert.AreEquivalent(_pack.Story("diin_iyo_dayax").Practise, ids);
            }
        }

        [Test]
        public void MissedWordsComeFirst()
        {
            FinishStory();
            _review.Answer(_child, "toban", false);
            for (var seed = 0; seed < 50; seed++) CollectionAssert.Contains(Picker(seed).Targets(_child, 5), _pack.Word("toban"));
        }

        [Test]
        public void TargetsAreAlwaysDifferentAndNewWordsAreLimited()
        {
            foreach (var w in _pack.GameWords.Take(12)) { _review.Meet(_child, w.Id); _review.Answer(_child, w.Id, true); }
            for (var seed = 0; seed < 200; seed++)
            {
                var t = Picker(seed).Targets(_child, 5);
                Assert.AreEqual(5, t.Distinct().Count());
                Assert.LessOrEqual(t.Count(w => !_child.Knows(w.Id)), WordPicker.MaxNewWords);
            }
        }

        [Test]
        public void ABrandNewChildStillGetsAFullGame() => Assert.AreEqual(5, Picker(1).Targets(_child, 5).Distinct().Count());

        [Test]
        public void OptionsHoldTheTargetOnce()
        {
            var picker = Picker(3);
            foreach (var w in _pack.GameWords)
                foreach (var size in new[] { 2, 3 })
                    foreach (var same in new[] { true, false })
                    {
                        var o = picker.Options(w, size, same);
                        Assert.AreEqual(size, o.Distinct().Count());
                        Assert.AreEqual(1, o.Count(x => x == w));
                        Assert.IsTrue(o.All(x => x == w || (x.Category == w.Category) == same));
                    }
        }

        [Test]
        public void EveryWordIsReachedIfAChildPlaysEveryDay()
        {
            FinishStory();
            for (var day = 0; day < 100; day++, _clock.Today++) Play(day, _ => true);
            Assert.AreEqual(_pack.GameWords.Count, _pack.GameWords.Count(w => _child.Knows(w.Id)));
        }

        [Test]
        public void EveryWordIsReachedWithoutRecordingsToo()
        {
            for (var day = 0; day < 130; day++, _clock.Today++)
            {
                var g = new WordGame(_child, Picker(day), _review, null, w => true);
                while (!g.Finished) g.Choose(g.NextRound().Target.Id);
            }
            Assert.AreEqual(_pack.GameWords.Count, _pack.GameWords.Count(w => _child.Knows(w.Id)));
            // and none is forgotten
            Assert.GreaterOrEqual(_pack.GameWords.Min(w => _child.Word(w.Id).Seen), 2);
        }

        [Test]
        public void AMissedWordDoesNotComeBackForeverWithoutRecordings()
        {
            var last = new Dictionary<string, int>();
            for (var day = 0; day < 200; day++, _clock.Today++)
            {
                var g = new WordGame(_child, Picker(day), _review, null, w => true);
                while (!g.Finished)
                {
                    var r = g.NextRound();
                    // the first time a word comes, the child taps another picture first
                    if (last.TryAdd(r.Target.Id, day)) g.Choose(r.Options.Find(o => o != r.Target).Id);
                    last[r.Target.Id] = day;
                    g.Choose(r.Target.Id);
                }
            }
            Assert.AreEqual(_pack.GameWords.Count, last.Count, "words that were asked");
            Assert.LessOrEqual(_pack.GameWords.Count(w => _child.Word(w.Id).Weak), 5);
            Assert.GreaterOrEqual(last.Values.Min(), 100, "a word was forgotten");
        }

        [Test]
        public void ThousandsOfRandomGamesAlwaysFinish()
        {
            var random = new Random(7);
            for (var i = 0; i < 3000; i++)
            {
                var game = Play(i, _ => random.Next(3) > 0);
                Assert.IsTrue(game.Finished);
                Assert.That(_child.Level, Is.InRange(0, WordGame.TopLevel));
                if (random.Next(4) == 0) _clock.Today += random.Next(-3, 9);
            }
        }

        [Test]
        public void DifficultyAdapts()
        {
            for (var i = 0; i < 2; i++) Play(i, _ => true);
            Assert.AreEqual(2, _child.Level);
            Assert.AreEqual(3, Game(5).NextRound().Options.Count);
            for (var i = 0; i < 2; i++) Play(i, _ => false);
            Assert.AreEqual(0, _child.Level);
            Assert.AreEqual(2, Game(5).NextRound().Options.Count);
        }

        [Test]
        public void TapsAtTheWrongMomentAreIgnored()
        {
            var game = Game(1);
            Assert.AreEqual(Choice.Ignored, game.Choose("geel"));
            var r = game.NextRound();
            Assert.Throws<InvalidOperationException>(() => game.NextRound());
            Assert.AreEqual(Choice.Ignored, game.Choose("not a word"));
            var wrong = r.Options.First(w => w != r.Target).Id;
            Assert.AreEqual(Choice.TryAgain, game.Choose(wrong));
            Assert.AreEqual(Choice.Ignored, game.Choose(wrong));
            Assert.AreEqual(Choice.Right, game.Choose(r.Target.Id));
            Assert.AreEqual(Choice.Ignored, game.Choose(r.Target.Id));
            Assert.AreEqual(1, game.Reached);
            Assert.AreEqual(1, _child.Word(r.Target.Id).Missed);
            Assert.AreEqual(0, _child.Word(r.Target.Id).Right);
        }

        [Test]
        public void NewWordsAreShownBeforeTheyAreAsked()
        {
            var r = Game(1).NextRound();
            Assert.IsTrue(r.IsNewWord);
            Assert.IsTrue(_child.Knows(r.Target.Id));
        }

        [Test]
        public void StarsAndFinishingAreCountedOnce()
        {
            var story = _pack.Story("diin_iyo_dayax");
            var s = new StorySession(story, _child, _review);
            Assert.IsFalse(s.Back());
            for (var i = 0; i < story.Pages.Count; i++)
            {
                var star = s.Page.Objects.First(o => o.Word.Id == s.Page.Star);
                Assert.IsTrue(s.Tap(star));
                Assert.IsFalse(s.Tap(star));
                Assert.AreEqual(i < story.Pages.Count - 1, s.Next());
            }
            s.Next();
            Assert.AreEqual(1, _child.Story(story.Id).Finished);
            Assert.AreEqual(8, _child.Story(story.Id).Stars.Count);
        }

        [Test]
        public void StickersNeverRepeatAndRunOutQuietly()
        {
            Assert.AreEqual("geel", Rewards.Give(_child, _pack, "geel").Id);
            for (var i = _child.Stickers.Count; i < _pack.Stickers.Count; i++) Assert.NotNull(Rewards.Give(_child, _pack, "geel"));
            Assert.IsNull(Rewards.Give(_child, _pack, "geel"));
            CollectionAssert.AllItemsAreUnique(_child.Stickers);
        }

        void FinishStory()
        {
            var s = new StorySession(_pack.Story("diin_iyo_dayax"), _child, _review);
            while (s.Next()) { }
        }

        WordGame Game(int seed) => new WordGame(_child, Picker(seed), _review);

        WordGame Play(int seed, Func<int, bool> right)
        {
            var game = Game(seed);
            while (!game.Finished)
            {
                var r = game.NextRound();
                if (!right(game.Reached)) game.Choose(r.Options.First(w => w != r.Target).Id);
                game.Choose(r.Target.Id);
            }
            return game;
        }
    }
}
