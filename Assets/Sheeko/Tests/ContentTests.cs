using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    public class ContentTests
    {
        ContentPack _pack;
        HashSet<string> _art;

        [SetUp]
        public void SetUp()
        {
            _pack = TestData.RealContent();
            _art = new HashSet<string>(Directory.GetFiles(Path.Combine(TestData.AssetFolder(), "Art"), "*.png", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension));
        }

        [Test]
        public void ThereAreAHundredGameWordsInTenGroups()
        {
            Assert.AreEqual(100, _pack.GameWords.Count);
            // more would not fit on one page of the word book
            Assert.IsTrue(_pack.Groups.All(g => _pack.GameWords.Count(w => w.Category == g.Id) <= 12));
            CollectionAssert.AreEquivalent(new[] { "animals", "family", "food", "numbers", "colours", "nature", "home", "body", "clothes", "transport" }, _pack.GameWords.Select(w => w.Category).Distinct());
        }

        [Test]
        public void TheRealContentHasNoErrors()
        {
            var errors = ContentCheck.Run(_pack, _art.Contains, a => false).Where(i => i.Kind == IssueKind.Error).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void EverySomaliLineIsMarkedForReview()
        {
            Assert.IsTrue(_pack.Words.All(w => w.Review == ContentPack.NeedsReview));
            Assert.IsTrue(_pack.Phrases.All(w => w.Review == ContentPack.NeedsReview));
            Assert.IsTrue(_pack.Stories.All(w => w.Review == ContentPack.NeedsReview));
        }

        [Test]
        public void EveryRecordingHasItsOwnFileName()
        {
            var files = RecordingScript.Csv(_pack).Trim().Split('\n').Skip(1).Select(l => l.Split(',')[0]).ToList();
            Assert.AreEqual(_pack.Words.Count + _pack.Phrases.Count + _pack.Groups.Count + _pack.Letters.Count + _pack.Stories.Sum(s => s.Pages.Count), files.Count);
            CollectionAssert.AllItemsAreUnique(files);
        }

        [Test]
        public void TheCheckFindsBadContent()
        {
            _pack.Words[0].Somali = "pisad";
            _pack.Words[1].Art = "nope";
            _pack.Words[2].React = "explode";
            _pack.Story("diin_iyo_dayax").Origin = "";
            _pack.Story("diin_iyo_dayax").Pages[0].Objects[0].X = 1200;
            var errors = ContentCheck.Run(_pack, _art.Contains, a => true).Count(i => i.Kind == IssueKind.Error);
            Assert.AreEqual(5, errors);
        }

        [Test]
        public void MistakesInAStoryFileNameThePage()
        {
            var files = TestData.RealFiles();
            const string words = "{\"version\":1,\"groups\":[{\"id\":\"animals\",\"so\":\"\",\"en\":\"\",\"art\":\"\",\"audio\":\"\",\"review\":\"\"}],\"words\":[{\"id\":\"geel\",\"so\":\"geel\",\"en\":\"camel\",\"category\":\"animals\",\"art\":\"a\",\"audio\":\"b\",\"review\":\"\"}]}";
            const string stickers = "{\"version\":1,\"starters\":[],\"stickers\":[{\"id\":\"geel\",\"art\":\"a\",\"size\":1}]}";
            string Story(string page) => "{\"version\":1,\"id\":\"s\",\"titleSo\":\"\",\"titleEn\":\"\",\"origin\":\"original\",\"source\":\"x\",\"review\":\"\",\"cover\":\"a\",\"sticker\":\"geel\",\"practise\":[\"geel\"],\"pages\":[" + page + "]}";
            string Page(string so, string objects, string more = "") => "{\"sky\":\"day\",\"so\":\"" + so + "\",\"en\":\"x\",\"audio\":\"x\",\"objects\":[" + objects + "]" + more + "}";
            files.Words = words;
            files.Stickers = stickers;
            files.Letters = "{\"version\":1,\"glyphs\":{},\"letters\":[]}";
            files.StarPictures = "{\"version\":1,\"pictures\":[]}";
            ContentPack Load(string story) { files.Stories.Clear(); files.Stories.Add(story); return ContentPack.Load(files); }

            Assert.AreEqual(1, Load(Story(Page("Waa geel.", ""))).Stories.Count);
            foreach (var bad in new[]
            {
                "", Page(" ", ""), Page("Waa geel.", "{\"word\":\"libaax\",\"x\":0,\"y\":0,\"w\":1,\"h\":1}"), Page("Waa geel.", "", ",\"star\":\"geel\""),
                Page("Waa geel.", "", ",\"wordStarts\":[0]"), Page("Waa geel.", "", ",\"wordStarts\":[1,0.5]")
            }) Assert.Throws<DataException>(() => Load(Story(bad)), bad);
            StringAssert.Contains("page 1", Assert.Throws<DataException>(() => Load(Story(Page(" ", "")))).Message);
        }

        [Test]
        public void ReadingTimesRiseAndEndAfterTheLastWord()
        {
            foreach (var page in _pack.Stories.SelectMany(s => s.Pages))
                foreach (var clip in new[] { 0f, 1f, 6.5f })
                {
                    var t = ReadingTimes.For(page, clip);
                    Assert.AreEqual(page.Tokens.Length, t.Starts.Length);
                    for (var i = 1; i < t.Starts.Length; i++) Assert.Greater(t.Starts[i], t.Starts[i - 1]);
                    Assert.Greater(t.Total, t.Starts.Last());
                    Assert.AreEqual(page.Tokens.Length, t.WordAt(t.Total));
                    Assert.AreEqual(page.Tokens.Length - 1, t.WordAt((t.Starts.Last() + t.Total) / 2));
                    if (clip > 0) Assert.AreEqual(clip, t.Total, 0.001f); else Assert.AreEqual(-1, t.WordAt(0));
                }
        }

        [Test]
        public void RecordedWordTimesAreUsedAsTheyAre()
        {
            var page = _pack.Story("diin_iyo_dayax").Pages[1];
            page.WordStarts = new[] { 0.2f, 0.9f, 1.4f, 2f, 2.6f };
            var t = ReadingTimes.For(page, 3.5f);
            Assert.AreEqual(-1, t.WordAt(0.1f));
            Assert.AreEqual(2, t.WordAt(1.5f));
            Assert.AreEqual(3.5f, t.Total);
        }

        [Test]
        public void ThereAreSixStoriesThatPractiseWordsTheyShow()
        {
            Assert.AreEqual(6, _pack.Stories.Count);
            foreach (var s in _pack.Stories)
            {
                Assert.That(s.Pages.Count, Is.InRange(8, 12), s.Id);
                var shown = s.Pages.SelectMany(p => p.Objects).Select(o => o.Word.Id).ToList();
                foreach (var id in s.Practise) CollectionAssert.Contains(shown, id, s.Id);
                Assert.AreEqual(5, s.Practise.Distinct().Count());
                Assert.IsTrue(s.Pages.All(p => p.Star != null), s.Id);
            }
            CollectionAssert.AllItemsAreUnique(_pack.Stories.Select(s => s.Sticker));
        }

        [Test]
        public void AStorySurvivesBeingWrittenByTheEditorTool()
        {
            var files = TestData.RealFiles();
            for (var i = 0; i < _pack.Stories.Count; i++)
            {
                var s = _pack.Stories[i];
                s.Pages[1].WordStarts = s.Pages[1].Tokens.Select((_, n) => n * 0.4f).ToArray();
                var text = StoryFile.Write(s);
                files.Stories.Clear();
                files.Stories.Add(text);
                var back = ContentPack.Load(files).Stories[0];
                Assert.AreEqual(text, StoryFile.Write(back));
                Assert.AreEqual(s.Pages.Select(p => p.Somali), back.Pages.Select(p => p.Somali));
                Assert.AreEqual(s.Pages.SelectMany(p => p.Objects).Select(o => o.Art + o.X + o.Flip), back.Pages.SelectMany(p => p.Objects).Select(o => o.Art + o.X + o.Flip));
                Assert.AreEqual(s.Pages[1].WordStarts, back.Pages[1].WordStarts);
            }
        }

        [Test]
        public void WordTimesAlwaysRise()
        {
            var t = new WordTimer(4);
            t.Mark(0.5f); t.Mark(0.5f); t.Mark(0.1f); t.Undo(); t.Mark(2);
            Assert.Throws<System.InvalidOperationException>(() => { var _ = t.Starts; });
            t.Mark(3); t.Mark(9);
            Assert.AreEqual(4, t.Starts.Length);
            for (var i = 1; i < 4; i++) Assert.Greater(t.Starts[i], t.Starts[i - 1]);
            Assert.AreEqual(3, t.Starts[3]);
        }

        [Test]
        public void TheAlphabetIsCompleteAndInOrder()
        {
            Assert.AreEqual("' b t j x kh d r s sh dh c g f q k l m n w h y a e i o u aa ee ii oo uu", string.Join(" ", _pack.Letters.Select(l => l.Text)));
            foreach (var l in _pack.Letters)
            {
                StringAssert.Contains(l.Text, l.Word.Somali, l.Id);
                foreach (var p in l.Strokes.SelectMany(s => s))
                {
                    Assert.That(p.X, Is.InRange(5, l.Width - 5), l.Id);
                    Assert.That(p.Y, Is.InRange(5, LetterShapes.Height - 2), l.Id);
                }
            }
        }

        [Test]
        public void BadLetterLinesAreRefused()
        {
            foreach (var bad in new[] { "", "M1 2", "L1 2 L3 4", "M1 2 L3", "M1 2 C1 2 3 4", "M1 2 Q3 4", "M1 x L2 2", "M1 2 L3 4 M5 6 L7 8" })
                Assert.Throws<DataException>(() => LetterShapes.Line(bad, 0), bad);
        }

        [Test]
        public void EveryChangeOfTheStoryEditorLeavesAStoryThatLoads()
        {
            var files = TestData.RealFiles();
            var s = StoryEdit.New("sheeko_cusub", _pack);
            var random = new System.Random(3);
            for (var n = 0; n < 600; n++)
            {
                var at = random.Next(s.Pages.Count);
                var page = s.Pages[at];
                var o = page.Objects.Count > 0 ? page.Objects[random.Next(page.Objects.Count)] : null;
                switch (random.Next(9))
                {
                    case 0: if (s.Pages.Count < 14) StoryEdit.AddPage(s, at + 1); break;
                    case 1: StoryEdit.MovePage(s, at, at + random.Next(-1, 2)); break;
                    case 2: if (s.Pages.Count > 1) s.Pages.RemoveAt(at); break;
                    case 3: StoryEdit.SetText(page, string.Join(" ", Enumerable.Repeat("geel\n", random.Next(1, 9)))); break;
                    case 4: if (page.Objects.Count < 6) StoryEdit.AddObject(page, _pack.Words[random.Next(_pack.Words.Count)]); break;
                    case 5: if (o != null) StoryEdit.RemoveObject(page, o); break;
                    case 6: if (o != null) StoryEdit.SetWord(page, o, _pack.Words[random.Next(_pack.Words.Count)]); break;
                    case 7: if (o != null) StoryEdit.Place(o, random.Next(-500, 2000), random.Next(-500, 2000), random.Next(2000), random.Next(2000)); break;
                    case 8: page.WordStarts = page.Tokens.Select((_, i) => i * 0.5f).ToArray(); break;
                }
                files.Stories.Clear();
                files.Stories.Add(StoryFile.Write(s));
                var pack = ContentPack.Load(files);
                CollectionAssert.AllItemsAreUnique(pack.Stories[0].Pages.Select(p => p.Audio));
                Assert.IsEmpty(ContentCheck.Run(pack, _ => true, _ => true).Where(i => i.Kind == IssueKind.Error));
                s = pack.Stories[0];
            }
        }

        [Test]
        public void ANewStoryNeedsAFreeAndSimpleName()
        {
            foreach (var bad in new[] { "", "Sheeko", "a b", "../x", "diin_iyo_dayax" }) Assert.Throws<DataException>(() => StoryEdit.New(bad, _pack), bad);
        }
    }
}
