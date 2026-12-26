using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    public class GameTests
    {
        ContentPack _pack;
        SpacedReview _review;
        Profile _child;

        [SetUp]
        public void SetUp()
        {
            _pack = TestData.RealContent();
            _review = new SpacedReview(new FakeClock());
            _child = TestData.NewProfile(_pack);
        }

        // ---------- match

        MatchGame Match(int seed) => new MatchGame(_child, new WordPicker(_pack, _review, new Random(seed)), _review, new Random(seed));

        [Test]
        public void MatchingFourPairsFinishesTheGame()
        {
            for (var seed = 0; seed < 100; seed++)
            {
                var g = Match(seed);
                CollectionAssert.AreEquivalent(g.Pictures, g.Names);
                Assert.AreEqual(4, g.Pictures.Distinct().Count());
                foreach (var w in g.Pictures)
                {
                    Assert.IsFalse(g.Finished);
                    Assert.AreEqual(MatchResult.Picked, g.Pick(false, w.Id));
                    Assert.AreEqual(MatchResult.Pair, g.Pick(true, w.Id));
                    Assert.AreEqual(MatchResult.Ignored, g.Pick(true, w.Id));
                }
                Assert.IsTrue(g.Finished);
            }
        }

        [Test]
        public void AWrongPairIsPutBackAndBothWordsComeBackSoon()
        {
            var g = Match(1);
            string a = g.Pictures[0].Id, b = g.Pictures[1].Id;
            g.Pick(true, a);
            Assert.AreEqual(MatchResult.PutBack, g.Pick(true, a));
            g.Pick(true, a);
            Assert.AreEqual(MatchResult.NoPair, g.Pick(false, b));
            Assert.IsTrue(g.Picture == null && g.Name == null && g.WrongPicture == a && g.WrongName == b);
            Assert.IsTrue(_child.Word(a).Weak && _child.Word(b).Weak);
            g.Pick(true, a);
            Assert.IsNull(g.WrongPicture);
            Assert.AreEqual(MatchResult.Pair, g.Pick(false, a));
            Assert.AreEqual(1, _child.Word(a).Missed);
            Assert.AreEqual(0, _child.Word(a).Right);
        }

        [Test]
        public void TheLastPairIsNotCountedAsKnown()
        {
            var g = Match(2);
            foreach (var w in g.Pictures) { g.Pick(true, w.Id); g.Pick(false, w.Id); }
            Assert.AreEqual(3, g.Pictures.Count(w => _child.Word(w.Id).Right == 1));
        }

        // ---------- listening

        [Test]
        public void TheListeningGameShowsUpToFourPictures()
        {
            var g = new WordGame(_child, new WordPicker(_pack, _review, new Random(4)), _review, new[] { 2, 3, 4 });
            var most = 0;
            while (!g.Finished)
            {
                var r = g.NextRound();
                most = Math.Max(most, r.Options.Count);
                g.Choose(r.Target.Id);
            }
            Assert.AreEqual(4, most);
            Assert.AreEqual(2, _child.Level);
        }

        [Test]
        public void SilentWordsKeepTheirPictureAndTeachTheReviewNothing()
        {
            var g = new WordGame(_child, new WordPicker(_pack, _review, new Random(4)), _review, null, w => true);
            while (!g.Finished)
            {
                var r = g.NextRound();
                Assert.IsTrue(r.Helped);
                g.Choose(r.Target.Id);
                Assert.IsTrue(_child.Knows(r.Target.Id));
                Assert.AreEqual(0, _child.Word(r.Target.Id).Right);
            }
            Assert.AreEqual(2, _child.Level);
            Assert.IsFalse(new WordGame(_child, new WordPicker(_pack, _review, new Random(4)), _review).NextRound().Helped);

            var m = new MatchGame(_child, new WordPicker(_pack, _review, new Random(1)), _review, new Random(1), true);
            m.Pick(true, m.Pictures[0].Id);
            m.Pick(false, m.Pictures[1].Id);
            foreach (var w in m.Pictures) { m.Pick(true, w.Id); m.Pick(false, w.Id); }
            Assert.IsTrue(m.Finished);
            Assert.IsTrue(_child.Words.Values.All(r => !r.Answered));
        }

        // ---------- memory

        [Test]
        public void MemoryCardsComeInPairsAndTurnBack()
        {
            for (var seed = 0; seed < 60; seed++)
            {
                _child.Wins[MemoryGame.Id] = new[] { 0, 2, 5 }[seed % 3];
                var g = new MemoryGame(_child, new WordPicker(_pack, _review, new Random(seed)), _review);
                Assert.AreEqual(new[] { 6, 8, 10 }[seed % 3], g.Cards.Count);
                Assert.IsTrue(g.Cards.GroupBy(c => c.Word).All(p => p.Count() == 2));
                var other = g.Cards.FindIndex(c => c.Word != g.Cards[0].Word);
                Assert.AreEqual(FlipResult.First, g.Flip(0));
                Assert.AreEqual(FlipResult.Ignored, g.Flip(0));
                Assert.AreEqual(FlipResult.NoPair, g.Flip(other));
                // a third card turns the first two back, and so does tapping one of the two
                Assert.AreEqual(FlipResult.First, g.Flip(0));
                Assert.IsFalse(g.Cards[other].Up);
                g.PutBack();
                foreach (var pair in g.Cards.GroupBy(c => c.Word).ToArray())
                {
                    Assert.IsFalse(g.Finished);
                    var at = pair.Select(c => g.Cards.IndexOf(c)).ToArray();
                    Assert.AreEqual(FlipResult.First, g.Flip(at[0]));
                    Assert.AreEqual(FlipResult.Pair, g.Flip(at[1]));
                    Assert.AreEqual(FlipResult.Ignored, g.Flip(at[1]));
                    g.PutBack();
                    Assert.IsTrue(g.Cards[at[0]].Up);
                }
                Assert.IsTrue(g.Finished);
            }
        }

        [Test]
        public void GamesGrowWithEveryWin()
        {
            var cards = new List<int>();
            for (var n = 0; n < 7; n++)
            {
                var g = new MemoryGame(_child, new WordPicker(_pack, _review, new Random(n)), _review);
                cards.Add(g.Cards.Count);
                foreach (var c in g.Cards.OrderBy(c => c.Word.Id).ToArray()) g.Flip(g.Cards.IndexOf(c));
                Assert.IsTrue(g.Finished);
            }
            CollectionAssert.AreEqual(new[] { 6, 6, 8, 8, 8, 10, 10 }, cards);
        }

        // ---------- shadows

        [Test]
        public void EveryPictureFitsOnlyItsOwnShadow()
        {
            for (var seed = 0; seed < 60; seed++)
            {
                _child.Wins[ShadowGame.Id] = new[] { 0, 2, 5 }[seed % 3];
                var g = new ShadowGame(_pack, _child, new WordPicker(_pack, _review, new Random(seed)), _review);
                var seen = new HashSet<Word>();
                var rounds = 0;
                do
                {
                    rounds++;
                    CollectionAssert.AreEquivalent(g.Shadows, g.Pictures);
                    Assert.Throws<InvalidOperationException>(() => g.Next());
                    for (var i = 0; i < g.Shadows.Count; i++)
                    {
                        Assert.IsTrue(seen.Add(g.Shadows[i]));
                        if (g.Shadows[i].Look.Length > 0) Assert.AreEqual(1, seen.Count(w => w.Look == g.Shadows[i].Look));
                        Assert.IsFalse(g.Place(g.Shadows[i], (i + 1) % g.Shadows.Count));
                        Assert.IsTrue(g.Place(g.Shadows[i], i));
                        Assert.IsFalse(g.Place(g.Shadows[i], i));
                    }
                    Assert.IsTrue(g.RoundDone);
                } while (g.Next());
                Assert.AreEqual(ShadowGame.Rounds, rounds);
            }
        }

        // ---------- baskets

        [Test]
        public void ThingsGoInTheBasketOfTheirGroup()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var g = new SortGame(_pack, _child, new WordPicker(_pack, _review, new Random(seed)), _review, new Random(seed));
                Assert.IsTrue(g.Baskets[0].Id == "animals" && g.Baskets[1].Id == "food");
                for (var round = 0; ; round++)
                {
                    Assert.AreNotEqual(g.Baskets[0].Id, g.Baskets[1].Id);
                    if (round == 1) Assert.IsFalse(g.Baskets.All(b => b.Id == "animals" || b.Id == "food"));
                    Assert.AreEqual(SortGame.Things, g.Pictures.Distinct().Count());
                    foreach (var b in g.Baskets)
                    {
                        Assert.GreaterOrEqual(g.Pictures.Count(w => w.Category == b.Id), 2);
                        Assert.IsFalse(g.Pictures.Any(w => w.Art == b.Art || w.NotWith == b.Id));
                    }
                    foreach (var w in g.Pictures)
                    {
                        var right = g.Baskets[0].Id == w.Category ? 0 : 1;
                        Assert.IsFalse(g.Place(w, 1 - right));
                        Assert.IsTrue(g.Place(w, right));
                    }
                    if (!g.Next()) { Assert.AreEqual(SortGame.Rounds - 1, round); break; }
                }
            }
        }

        // ---------- building words

        [TestCase("dhagax", "dh a g a x")]
        [TestCase("shimbir", "sh i m b i r")]
        [TestCase("khudaar", "kh u d aa r")]
        [TestCase("siddeed", "s i d d ee d")]
        [TestCase("buluug", "b u l uu g")]
        [TestCase("ri'", "r i '")]
        public void WordsSplitIntoSomaliLetters(string word, string letters)
        {
            Assert.AreEqual(letters, string.Join(" ", SpellGame.Split(word)));
        }

        [Test]
        public void EveryWordCanBeBuilt()
        {
            foreach (var w in _pack.GameWords)
            {
                Assert.That(SpellGame.Split(w.Somali).Count, Is.InRange(2, 7), w.Id);
                foreach (var l in SpellGame.Split(w.Somali)) Assert.IsTrue(_pack.Letters.Any(x => x.Text == l), w.Id + " " + l);
            }
            for (var seed = 0; seed < 90; seed++)
            {
                var level = seed % 3;
                _child.Wins[SpellGame.Id] = new[] { 0, 2, 5 }[level];
                var g = new SpellGame(_pack, _child, new WordPicker(_pack, _review, new Random(seed)), _review, new Random(seed));
                Assert.AreEqual(4, g.WordCount);
                do
                {
                    Assert.LessOrEqual(g.Letters.Count, new[] { 4, 5, 7 }[level]);
                    Assert.AreEqual(g.Letters.Count + (level == 2 ? 2 : 0), g.Tiles.Count);
                    var left = new List<string>(g.Tiles);
                    Assert.IsFalse(g.Place("no", 0));
                    // from the back, because the order is free
                    for (var i = g.Letters.Count - 1; i >= 0; i--)
                    {
                        Assert.IsFalse(g.WordDone);
                        Assert.IsTrue(left.Remove(g.Letters[i]));
                        Assert.IsTrue(g.Place(g.Letters[i], i));
                        Assert.IsFalse(g.Place(g.Letters[i], i));
                    }
                    Assert.AreEqual(-1, g.NextPlace);
                } while (g.Next());
            }
        }

        // ---------- story order

        [Test]
        public void StoryPicturesAreMixedAndFitOneOrder()
        {
            foreach (var s in _pack.Stories)
                for (var seed = 0; seed < 200; seed++)
                {
                    var g = new OrderGame(s, new Random(seed));
                    CollectionAssert.IsOrdered(g.Pages);
                    Assert.AreEqual(3, g.Pages.Distinct().Count());
                    Assert.That(g.Pages[2], Is.LessThan(s.Pages.Count));
                    CollectionAssert.AreEquivalent(g.Pages, g.Mixed);
                    CollectionAssert.AreNotEqual(g.Pages, g.Mixed);
                    for (var i = 0; i < 3; i++)
                    {
                        Assert.IsFalse(g.Place(g.Pages[i], (i + 1) % 3));
                        Assert.IsTrue(g.Place(g.Pages[i], i));
                    }
                    Assert.IsTrue(g.Finished);
                }
        }

        [Test]
        public void AThoughtGoesWhenItsThinkerGoes()
        {
            var p = _pack.Story("diin_iyo_dayax").Pages[2];
            Assert.AreEqual("diin", p.Thinks);
            StoryEdit.RemoveObject(p, p.Objects.Find(o => o.Word.Id == "diin"));
            Assert.IsNull(p.Thinks);
            var q = _pack.Story("diin_iyo_dayax").Pages[3];
            StoryEdit.SetWord(q, q.Objects.Find(o => o.Word.Id == "diin"), _pack.Word("ri"));
            Assert.IsNull(q.Thinks);
        }

        // ---------- stars

        [Test]
        public void StarsAreCountedInOrder()
        {
            for (var seed = 0; seed < 60; seed++)
            {
                var g = new StarGame(_pack, _child, _review, new Random(seed));
                var last = 0;
                var pictures = new HashSet<string>();
                do
                {
                    Assert.GreaterOrEqual(g.Picture.Points.Length, last);
                    last = g.Picture.Points.Length;
                    Assert.IsTrue(pictures.Add(g.Picture.Word.Id));
                    Assert.IsNull(g.Number);
                    Assert.Throws<InvalidOperationException>(() => g.Next());
                    for (var i = 0; i < last; i++)
                    {
                        if (i + 1 < last) Assert.AreEqual(StarResult.NotYet, g.Tap(i + 1));
                        Assert.AreEqual(i == last - 1 ? StarResult.PictureDone : StarResult.Next, g.Tap(i));
                        Assert.AreEqual(StarResult.Ignored, g.Tap(i));
                        Assert.AreEqual("word_" + g.Number.Id, g.Number.Audio);
                    }
                } while (g.Next());
                Assert.AreEqual(3, pictures.Count);
            }
            Assert.IsTrue(_child.Knows("kow") && _child.Knows("toban"));
        }

        // ---------- letters

        [Test]
        public void EveryLetterCanBeTraced()
        {
            foreach (var letter in _pack.Letters)
                foreach (var every in new[] { 1, 4, 9 }) // slow and fast fingers
                {
                    var t = new LetterTracing(letter);
                    for (var s = 0; s < letter.Strokes.Count; s++)
                    {
                        Assert.AreEqual(s, t.Stroke, letter.Id);
                        var line = letter.Strokes[s];
                        var from = line[0];
                        for (var i = 0; t.Stroke == s; i += every)
                        {
                            Assert.Less(i, line.Length + every, letter.Id + " line " + s);
                            var to = Wobble(line[Math.Min(i, line.Length - 1)], i);
                            t.Move(from, to);
                            from = to;
                        }
                    }
                    Assert.IsTrue(t.Finished, letter.Id);
                }
            Point Wobble(Point p, int i) => new Point(p.X + 7 * (float)Math.Sin(i), p.Y + 7 * (float)Math.Cos(i * 1.7));
        }

        [Test]
        public void ScribblingAndGoingBackwardsDoNotFinishALine()
        {
            var b = _pack.Letters.First(l => l.Id == "b");
            var t = new LetterTracing(b);
            var line = b.Strokes[0];
            t.Move(line[line.Length - 1], line[line.Length - 1]);
            Assert.AreEqual(0, t.At);
            for (var i = line.Length - 1; i > line.Length / 2; i--) t.Move(line[i], line[i - 1]);
            Assert.AreEqual(0, t.Stroke);
            Assert.AreEqual(LetterTracing.Step.None, t.Move(new Point(-900, 5), new Point(-900, 5)));
        }

        [Test]
        public void EveryThirdNewLetterEarnsASticker()
        {
            var stickers = 0;
            for (var round = 0; round < 2; round++)
                foreach (var l in _pack.Letters)
                {
                    if (round == 0) Assert.AreEqual(l, _pack.Letters[LetterProgress.NextFor(_child, _pack.Letters)]);
                    if (LetterProgress.Finish(_child, l)) stickers++;
                }
            Assert.AreEqual(10, stickers);
            Assert.AreEqual(0, LetterProgress.NextFor(_child, _pack.Letters));
            Assert.AreEqual(32, Progress.LettersTraced(_child, _pack));
        }

        // ---------- camp

        [Test]
        public void StickersStayInsideTheCamp()
        {
            var random = new Random(5);
            foreach (var s in _pack.Stickers) if (!_child.Stickers.Contains(s.Id)) _child.Stickers.Add(s.Id);
            foreach (var s in _pack.Stickers)
            {
                var item = CampRules.Add(_child, s, 300);
                Assert.IsNull(CampRules.Add(_child, s, 300), "only one of each");
                for (var i = 0; i < 200; i++)
                {
                    CampRules.Move(_child, item, s, random.Next(-3000, 3000), random.Next(-3000, 3000));
                    Assert.That(item.X + s.Size, Is.InRange(s.Size - 21, 1291), s.Id);
                    Assert.That(item.Y + s.Size, Is.InRange(s.Flies ? 0 : 420, 590), s.Id);
                }
            }
            CampRules.Sort(_child, _pack);
            var feet = _child.Camp.Select(c => c.Y + _pack.Sticker(c.Sticker).Size).ToList();
            Assert.AreEqual(feet.OrderBy(f => f), feet);
            CampRules.Remove(_child, "aqal");
            Assert.IsNull(CampRules.Find(_child, "aqal"));
        }

        [Test]
        public void AStickerThatIsNotTheirsCannotBePlaced()
        {
            Assert.IsNull(CampRules.Add(_child, _pack.Sticker("geri"), 300));
            _child.Camp.Add(new CampItem { Sticker = "gone in a later version" });
            CampRules.Sort(_child, _pack);
            Assert.IsEmpty(_child.Camp);
        }

        // ---------- grown-ups

        [Test]
        public void TheGateOpensOnlyForTheRightAnswer()
        {
            var g = new ParentGate(new Random(1));
            for (var i = 0; i < 300; i++)
            {
                int a = g.A, b = g.B;
                Assert.That(a * b, Is.InRange(12, 81));
                var answer = (a * b).ToString();
                if (i % 2 == 0)
                {
                    g.Type(1); g.Rub(); g.Rub();
                    Assert.AreEqual("", g.Typed);
                    Assert.IsFalse(g.Type(answer[0] - '0'));
                    Assert.IsTrue(g.Type(answer[1] - '0'));
                    g = new ParentGate(new Random(i));
                }
                else
                {
                    g.Type(answer[0] - '0');
                    Assert.IsFalse(g.Type((answer[1] - '0' + 1) % 10));
                    Assert.IsTrue(g.WasWrong && g.Typed == "" && (g.A != a || g.B != b));
                }
            }
        }

        [Test]
        public void StickersTheAppNoLongerKnowsAreDropped()
        {
            _child.Stickers.Add("a sticker that was removed");
            var had = _child.Stickers.Count;
            CampRules.Sort(_child, _pack);
            Assert.AreEqual(had - 1, _child.Stickers.Count);
            Assert.IsTrue(_child.Stickers.TrueForAll(_pack.HasSticker));
        }

        [Test]
        public void ProgressCountsWhatWasDone()
        {
            Assert.AreEqual(0, Progress.Met(_child, _pack));
            _review.Meet(_child, "geel");
            _review.Meet(_child, "a word that was removed");
            _review.Answer(_child, "biyo", false);
            _review.Answer(_child, "moos", false);
            _review.Answer(_child, "moos", false);
            _child.Story("diin_iyo_dayax").Finished = 4;
            _child.Story("a story that was removed").Finished = 1;
            Assert.AreEqual(3, Progress.Met(_child, _pack));
            Assert.AreEqual(1, Progress.Met(_child, _pack, "animals"));
            Assert.AreEqual(1, Progress.StoriesFinished(_child, _pack));
            Assert.AreEqual(new[] { "moos", "biyo" }, Progress.ToPractise(_child, _pack, 5).Select(w => w.Id));
            Assert.AreEqual(1, Progress.ToPractise(_child, _pack, 1).Count);
        }
    }
}
