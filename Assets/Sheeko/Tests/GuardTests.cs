using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    /// <summary>Rules that no other test noticed when they were broken on purpose.</summary>
    public class GuardTests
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
        public void ASpellingGameHasAllItsWordsAndOnlyThenCountsAsWon()
        {
            for (var size = 0; size < 3; size++)
            {
                while (_child.SizeOf(SpellGame.Id) < size) _child.Win(SpellGame.Id);
                var g = new SpellGame(_pack, _child, Picker(size), _review, new Random(size));
                _child.Wins.TryGetValue(SpellGame.Id, out var won);
                for (var n = 1; ; n++)
                {
                    for (var i = 0; i < g.Letters.Count; i++) Assert.IsTrue(g.Place(g.Letters[i], i));
                    if (!g.Next()) { Assert.AreEqual(SpellGame.WordsPerGame, n); break; }
                }
                _child.Wins.TryGetValue(SpellGame.Id, out var after);
                Assert.AreEqual(Math.Min(5, won + 1), after);
            }
        }

        [Test]
        public void ShadowsAndSortingCountTheirRounds()
        {
            var shadows = new ShadowGame(_pack, _child, Picker(1), _review);
            var rounds = 0;
            do
            {
                Assert.AreEqual(rounds++, shadows.Round);
                foreach (var w in shadows.Pictures) CollectionAssert.DoesNotContain(new[] { "colours", "numbers", "family", "body" }, w.Category);
                foreach (var w in shadows.Pictures.ToArray()) shadows.Place(w, shadows.Shadows.IndexOf(w));
            } while (shadows.Next());
            Assert.AreEqual(ShadowGame.Rounds, rounds);
            Assert.AreEqual(1, _child.Wins[ShadowGame.Id]);

            var sort = new SortGame(_pack, _child, Picker(1), _review, new Random(1));
            Assert.AreEqual(0, sort.Round);
            foreach (var w in sort.Pictures.ToArray()) sort.Place(w, sort.Baskets[0].Id == w.Category ? 0 : 1);
            Assert.IsTrue(sort.Next());
            Assert.AreEqual(1, sort.Round);
        }

        [Test]
        public void TheOrderGameIsNeverSolvedAtTheStart()
        {
            var seen = new HashSet<string>();
            foreach (var story in _pack.Stories)
                for (var seed = 0; seed < 300; seed++)
                {
                    var g = new OrderGame(story, new Random(seed));
                    CollectionAssert.IsOrdered(g.Pages);
                    CollectionAssert.AreEquivalent(g.Pages, g.Mixed);
                    CollectionAssert.AreNotEqual(g.Pages, g.Mixed);
                    seen.Add(string.Join("", g.Mixed.Select(p => g.Pages.IndexOf(p))));
                }
            Assert.GreaterOrEqual(seen.Count, 4);
        }

        [Test]
        public void MatchingIgnoresAWordThatIsNotThere()
        {
            var g = new MatchGame(_child, Picker(2), _review, new Random(2));
            var other = _pack.GameWords.First(w => !g.Pictures.Contains(w)).Id;
            Assert.AreEqual(MatchResult.Ignored, g.Pick(true, other));
            Assert.AreEqual(MatchResult.Picked, g.Pick(true, g.Pictures[0].Id));
        }

        [Test]
        public void CountingIgnoresAStarThatIsNotThere()
        {
            var g = new StarGame(_pack, _child, _review, new Random(1));
            Assert.AreEqual(StarResult.Ignored, g.Tap(g.Picture.Points.Length));
            Assert.AreEqual(StarResult.NotYet, g.Tap(g.Picture.Points.Length - 1));
            Assert.AreEqual(StarResult.Next, g.Tap(0));
        }

        [Test]
        public void DifficultyMovesOneStepAtATime()
        {
            var levels = new List<int> { _child.Level };
            for (var i = 0; i < 2; i++)
            {
                var g = new WordGame(_child, Picker(i), _review);
                while (!g.Finished) { g.Choose(g.NextRound().Target.Id); levels.Add(_child.Level); }
            }
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2 }, levels.Take(5));
        }

        [Test]
        public void HelpClearsAMissAndLetsARecordedWordWaitItsTurn()
        {
            _review.Answer(_child, "geel", false);
            Assert.IsTrue(_child.Word("geel").Weak);
            _review.AnswerWithHelp(_child, "geel", true);
            var r = _child.Word("geel");
            Assert.IsFalse(r.Weak);
            Assert.AreEqual(_clock.Today + 1, r.Due);
            Assert.AreEqual(0, r.Box);

            for (var i = 0; i < 3; i++) { _review.Answer(_child, "ri", true); _clock.Today = _child.Word("ri").Due; }
            _review.AnswerWithHelp(_child, "ri", true);
            Assert.AreEqual(_clock.Today + 4, _child.Word("ri").Due); // box 3

            _review.AnswerWithHelp(_child, "diin", true); // never asked before, so nothing is planned
            Assert.IsTrue(_review.IsDue(_child.Word("diin")));
            Assert.IsFalse(_child.Word("diin").Answered);
        }

        [Test]
        public void ARightAnswerAfterAMissMakesTheWordStrongAgain()
        {
            _review.Answer(_child, "geel", false);
            _review.Answer(_child, "geel", true);
            Assert.IsFalse(_child.Word("geel").Weak);
        }

        [Test]
        public void AStoryThatWasOnlyOpenedDoesNotPushItsWords()
        {
            _child.Story("diin_iyo_dayax");
            var story = _pack.Story("diin_iyo_dayax").Practise;
            Assert.IsTrue(Enumerable.Range(0, 20).Any(s => Picker(s).Targets(_child, 5).Count(w => story.Contains(w.Id)) < story.Count));
        }

        [Test]
        public void DeletingAnotherChildKeepsTheOneWhoPlays()
        {
            var d = new SaveData();
            var a = d.AddProfile("A", "word_geel", new string[0]);
            var b = d.AddProfile("B", "word_geri", new string[0]);
            d.Delete(a);
            Assert.AreSame(b, d.Active);
            d.Delete(a); // no longer there
            Assert.AreSame(b, d.Active);
            Assert.AreEqual(b.Id, d.ActiveId);
        }

        [Test]
        public void OldSavesWithoutSettingsGetTheUsualOnes()
        {
            var s = SaveFormat.Read("{\"version\":2,\"settings\":{},\"activeId\":0,\"nextId\":1,\"profiles\":[]}").Settings;
            Assert.IsTrue(s.Sound && s.Music && s.EnglishHelp && !s.LessMovement && !s.ParentsInSomali);
            var fresh = new Settings();
            Assert.IsTrue(fresh.Sound && fresh.Music && fresh.EnglishHelp && !fresh.LessMovement && !fresh.ParentsInSomali);
        }

        [Test]
        public void AFailedDeleteIsReported()
        {
            var place = Path.Combine(Path.GetTempPath(), "sheeko-guard-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(place, "a file where the folder should be");
            try { Assert.IsFalse(new SaveStore(place).SaveAndForgetOldCopies(new SaveData())); }
            finally { File.Delete(place); }
        }

        [Test]
        public void TheContentCheckFindsMistakes()
        {
            List<Issue> Run(Func<string, bool> art = null, Func<string, bool> audio = null) => ContentCheck.Run(_pack, art ?? (_ => true), audio ?? (_ => true));
            bool Finds(List<Issue> found, IssueKind kind, string where, string what) => found.Any(i => i.Kind == kind && i.Where.Contains(where) && i.What.Contains(what));
            CollectionAssert.IsEmpty(Run().Where(i => i.Kind == IssueKind.Error));
            Assert.IsTrue(Finds(Run(a => a != "word_geel"), IssueKind.Error, "word geel", "missing picture"));
            Assert.IsTrue(Finds(Run(null, a => false), IssueKind.Warning, "word geel", "no recording"));
            Assert.IsFalse(Run().Any(i => i.What.Contains("no recording")));

            var page = _pack.Stories[0].Pages[0];
            var o = page.Objects[0];
            var where = "story " + _pack.Stories[0].Id + " page 1";
            Assert.IsTrue(Finds(Run(), IssueKind.Warning, where, "no word timing"));
            Assert.IsFalse(Finds(Run(null, a => false), IssueKind.Warning, where, "no word timing"));
            var (x, y, w) = (o.X, o.Y, o.Width);
            o.X = -1; Assert.IsTrue(Finds(Run(), IssueKind.Error, where, "off the page")); o.X = x;
            o.Y = -1; Assert.IsTrue(Finds(Run(), IssueKind.Error, where, "off the page")); o.Y = 500; Assert.IsTrue(Finds(Run(), IssueKind.Error, where, "off the page")); o.Y = y;
            o.Width = 90; Assert.IsTrue(Finds(Run(), IssueKind.Error, where, "too small")); o.Width = w;
            foreach (var odd in new[] { "pan", "vaan", "zan", "ñan" })
            {
                page.Somali = odd;
                Assert.IsTrue(Finds(Run(), IssueKind.Error, where, "is not used"), odd);
            }
        }

        [Test]
        public void TheStoryEditorMovesStarsAndThoughtsWithTheirPictures()
        {
            var s = StoryEdit.New("test_1", _pack);
            var p = s.Pages[0];
            var geel = StoryEdit.AddObject(p, _pack.Word("geel"));
            Assert.AreEqual("geel", p.Star);
            var ri = StoryEdit.AddObject(p, _pack.Word("ri"));
            Assert.AreEqual("geel", p.Star);
            StoryEdit.SetWord(p, ri, _pack.Word("diin"));
            Assert.AreEqual("geel", p.Star, "another picture changed");
            p.Thinks = "geel";
            p.Thoughts.Add(_pack.Word("biyo"));
            StoryEdit.RemoveObject(p, geel);
            Assert.AreEqual("diin", p.Star);
            Assert.IsNull(p.Thinks);
            Assert.IsEmpty(p.Thoughts);
            foreach (var good in new[] { "a", "z", "0", "9", "_" }) Assert.IsTrue(StoryEdit.GoodId(good), good);
            foreach (var bad in new[] { "", "A", "a b", "a-b", "../a" }) Assert.IsFalse(StoryEdit.GoodId(bad), bad);
        }

        [Test]
        public void MistakesInAFileNameTheRightLine()
        {
            var e = Assert.Throws<DataException>(() => Json.Parse("{\n \"a\": 1,\n \"b\" 2 }"));
            StringAssert.Contains("line 3, column 6", e.Message);
            Assert.Throws<DataException>(() => Json.Write(double.NaN));
            Assert.Throws<DataException>(() => Json.Write(double.PositiveInfinity));
            Assert.AreEqual("A", Json.Parse("\"\\u0041\""));
            Assert.AreEqual(12.0, Json.Parse("12"));
        }

        [Test]
        public void DeletingTheChildWhoPlaysPicksAnother()
        {
            var d = new SaveData();
            var a = d.AddProfile("A", "word_geel", new string[0]);
            var b = d.AddProfile("B", "word_geri", new string[0]);
            var c = d.AddProfile("C", "word_ri", new string[0]);
            d.ActiveId = b.Id;
            d.Delete(c);
            Assert.AreEqual(b.Id, d.ActiveId);
            d.Delete(b);
            Assert.AreEqual(a.Id, d.ActiveId);
            d.Delete(a);
            Assert.AreEqual(0, d.ActiveId);
            Assert.IsNull(d.Active);
        }

        [Test]
        public void ANewChildNeverGetsTheNumberOfAnother()
        {
            var d = new SaveData();
            for (var i = 0; i < 3; i++) d.AddProfile("A", "word_geel", new string[0]);
            var text = SaveFormat.Write(d).Replace("\"nextId\":4", "\"nextId\":1");
            StringAssert.Contains("\"nextId\":1", text);
            var read = SaveFormat.Read(text);
            read.Delete(read.Profiles[0]);
            Assert.AreEqual(4, read.AddProfile("D", "word_geel", new string[0]).Id);
        }

        [Test]
        public void TracingDoesNotCountPointsFarFromTheFinger()
        {
            foreach (var letter in _pack.Letters)
            {
                var t = new LetterTracing(letter);
                var line = t.Line;
                for (var i = 1; i < line.Length; i++)
                {
                    if (line[i].DistanceTo(line[0]) < 40) continue;
                    t.Move(line[i], line[i]); // the finger starts somewhere else on the line
                    Assert.IsTrue(t.Stroke == 0 && t.At == 0, letter.Id + " point " + i);
                }
            }
        }

        [Test]
        public void LettersFitTheirPaper()
        {
            foreach (var letter in _pack.Letters)
            {
                Assert.AreEqual(letter.Text.Length == 1 ? 100 : 182, letter.Width, letter.Id);
                foreach (var line in letter.Strokes)
                    for (var i = 0; i < line.Length; i++)
                    {
                        Assert.IsTrue(line[i].X >= 0 && line[i].X <= letter.Width && line[i].Y >= 0 && line[i].Y <= LetterShapes.Height, letter.Id);
                        if (i > 0) Assert.Less(line[i].DistanceTo(line[i - 1]), LetterShapes.Spacing * 1.5f, letter.Id);
                    }
            }
        }
    }
}
