using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    public class SaveTests
    {
        string _folder;
        SaveStore _store;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "sheeko-test-" + Guid.NewGuid().ToString("N"));
            _store = new SaveStore(_folder);
        }

        [TearDown]
        public void TearDown() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

        static SaveData Sample()
        {
            var d = new SaveData();
            d.Settings.Sound = false;
            d.Settings.LessMovement = true;
            var p = d.AddProfile("Hodan \"🐪\"", "word_geel", new[] { "aqal", "dab" });
            p.Level = 2;
            p.Letters.UnionWith(new[] { "sh", "b" });
            p.Camp.Add(new CampItem { Sticker = "aqal", X = 770.5f, Y = 290 });
            p.CampDay = true;
            p.Win("memory");
            p.Win("memory");
            var review = new SpacedReview(new FakeClock());
            review.Meet(p, "ri");
            review.Answer(p, "geel", true);
            review.Answer(p, "biyo", false);
            p.Story("diin_iyo_dayax").Finished = 3;
            p.Story("diin_iyo_dayax").Stars.UnionWith(new[] { 0, 7 });
            d.AddProfile("Liban", "word_libaax", new string[0]);
            d.ActiveId = p.Id;
            return d;
        }

        string File_(string name) => Path.Combine(_folder, name);

        [Test]
        public void ASaveComesBackTheSame()
        {
            var text = SaveFormat.Write(Sample());
            var d = SaveFormat.Read(text);
            Assert.AreEqual(text, SaveFormat.Write(d));
            Assert.AreEqual("Hodan \"🐪\"", d.Active.Nickname);
            Assert.IsTrue(d.Active.Word("biyo").Weak);
            Assert.IsFalse(d.Settings.Sound);
            Assert.AreEqual(3, d.NextId);
        }

        [Test]
        public void TheFirstStartIsFresh()
        {
            Assert.IsNull(_store.Load(out var result).Active);
            Assert.AreEqual(LoadResult.Fresh, result);
        }

        [Test]
        public void SavingAndLoadingWorksManyTimes()
        {
            var d = Sample();
            for (var i = 0; i < 5; i++)
            {
                d.Active.Story("diin_iyo_dayax").Finished = i;
                Assert.IsTrue(_store.Save(d), _store.LastProblem);
                Assert.AreEqual(i, _store.Load(out var result).Active.Story("diin_iyo_dayax").Finished);
                Assert.AreEqual(LoadResult.Loaded, result);
            }
            Assert.IsFalse(File.Exists(File_("save.new")));
        }

        [Test]
        public void ADamagedSaveFallsBackToTheOneBefore()
        {
            _store.Save(Sample());
            _store.Save(Sample());
            File.WriteAllText(File_("save.json"), "{\"version\":1,\"sett");
            Assert.AreEqual("word_geel", _store.Load(out var result).Active.Avatar);
            Assert.AreEqual(LoadResult.FromBackup, result);
            Assert.IsTrue(File.Exists(File_("save.json.damaged")));
        }

        [Test]
        public void SavingAfterDamageKeepsTheGoodCopy()
        {
            _store.Save(Sample());
            _store.Save(Sample());
            File.WriteAllText(File_("save.json"), "rubbish");
            var d = _store.Load(out _);
            Assert.IsTrue(_store.Save(d));
            Assert.AreEqual(2, SaveFormat.Read(File.ReadAllText(File_("save.json"))).Profiles.Count);
            // the backup must never become the damaged file
            Assert.AreEqual(SaveFormat.CurrentVersion, SaveFormat.VersionOf(File.ReadAllText(File_("save.bak"))));
        }

        [Test]
        public void StoppingAtAnyPointDuringASaveLosesNothing()
        {
            var old = Sample();
            _store.Save(old);
            var newer = Sample();
            newer.Active.Story("diin_iyo_dayax").Finished = 99;
            var text = SaveFormat.Write(newer);
            // 1: only half of the new file was written
            File.WriteAllText(File_("save.new"), text.Substring(0, 40));
            Assert.AreEqual(3, _store.Load(out _).Active.Story("diin_iyo_dayax").Finished);
            // 2: the new file is complete but the old one is still in place
            File.WriteAllText(File_("save.new"), text);
            Assert.AreEqual(99, _store.Load(out _).Active.Story("diin_iyo_dayax").Finished);
            // 3: the old file was moved away and the new one not yet moved in
            File.Move(File_("save.json"), File_("save.bak"));
            Assert.AreEqual(99, _store.Load(out _).Active.Story("diin_iyo_dayax").Finished);
        }

        [Test]
        public void ANewerSaveIsSetAsideNotDestroyed()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(File_("save.json"), "{\"version\":99}");
            var d = _store.Load(out var result);
            Assert.AreEqual(LoadResult.Damaged, result);
            _store.Save(d);
            Assert.AreEqual(99, SaveFormat.VersionOf(File.ReadAllText(File_("save.json.damaged"))));
        }

        [Test]
        public void OldSavesAreUpgradedStepByStep()
        {
            var old = Json.ParseObject(SaveFormat.Write(Sample()));
            old.Values.Remove("nextId");
            old.Set("version", 1);
            var steps = new Dictionary<int, Action<JsonObject>> { [1] = o => o.Set("next", 5), [2] = o => o.Set("nextId", (double)o.Int("next")) };
            Assert.AreEqual(5, SaveFormat.Read(Json.Write(old), 3, steps).NextId);
            Assert.Throws<DataException>(() => SaveFormat.Read(Json.Write(old), 4, steps));
        }

        [Test]
        public void AFolderThatCannotBeWrittenDoesNotCrashTheApp()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_folder));
            File.WriteAllText(_folder, "a file where the folder should be");
            try { Assert.IsFalse(_store.Save(Sample())); Assert.IsNotNull(_store.LastProblem); }
            finally { File.Delete(_folder); }
        }

        [Test]
        public void ThereAreAtMostThreeProfilesWithShortNames()
        {
            var d = new SaveData();
            Assert.AreEqual("Saaxiib", d.AddProfile("   ", "a", new string[0]).Nickname);
            Assert.AreEqual("Cabdiraxmaan", d.AddProfile("Cabdiraxmaan Yuusuf", "a", new string[0]).Nickname);
            Assert.AreEqual("12345678901", d.AddProfile("12345678901🐪", "a", new string[0]).Nickname);
            Assert.Throws<InvalidOperationException>(() => d.AddProfile("x", "a", new string[0]));
        }

        [Test]
        public void ASaveFromTheParentDemoStillOpens()
        {
            const string old = "{\"version\":1,\"settings\":{\"sound\":false,\"music\":true,\"englishHelp\":true,\"lessMovement\":false},\"activeId\":1,\"nextId\":2,\"profiles\":[{\"id\":1,\"nickname\":\"Saaxiib\",\"avatar\":\"word_geel\",\"caravanLevel\":2,\"caravanStreak\":1,"
                + "\"words\":{\"geel\":{\"box\":1,\"seen\":4,\"right\":2,\"missed\":0,\"due\":9001,\"last\":9000,\"weak\":false}},\"stories\":{\"diin_iyo_dayax\":{\"finished\":1,\"stars\":[0,3]}},\"stickers\":[\"aqal\",\"dab\",\"geel\"]}]}";
            var d = SaveFormat.Read(old);
            Assert.AreEqual(2, d.Active.Level);
            Assert.AreEqual(1, d.Active.Streak);
            Assert.AreEqual(4, d.Active.Word("geel").Seen);
            Assert.AreEqual(3, d.Active.Stickers.Count);
            Assert.IsEmpty(d.Active.Camp);
            Assert.IsFalse(d.Settings.Sound);
        }

        [Test]
        public void AnAbsurdNumberInTheCampDoesNotStopSaving()
        {
            var text = SaveFormat.Write(Sample()).Replace("770.5", "1e300");
            StringAssert.Contains("1e300", text);
            Assert.DoesNotThrow(() => SaveFormat.Write(SaveFormat.Read(text)));
        }

        [Test]
        public void ASaveWithAnyPartBrokenOpensOrIsRefusedButNeverCrashes()
        {
            var good = SaveFormat.Write(Sample());
            var random = new Random(5);
            const string signs = "{}[]\":,0123456789.-eE+truefalsn\\ \u0000x";
            for (var i = 0; i < 20000; i++)
            {
                var text = new System.Text.StringBuilder(good);
                for (var n = 1 + random.Next(3); n > 0; n--)
                {
                    var at = random.Next(text.Length - 1);
                    switch (random.Next(3))
                    {
                        case 0: text[at] = signs[random.Next(signs.Length)]; break;
                        case 1: text.Remove(at, Math.Min(random.Next(1, 30), text.Length - at - 1)); break;
                        default: text.Insert(at, signs[random.Next(signs.Length)]); break;
                    }
                }
                SaveData d;
                try { d = SaveFormat.Read(text.ToString()); }
                catch (DataException) { continue; }
                Assert.DoesNotThrow(() => SaveFormat.Read(SaveFormat.Write(d)), text.ToString());
            }
        }

        [Test]
        public void DeletingAChildLeavesNoCopyBehind()
        {
            var d = Sample();
            _store.Save(d);
            File.WriteAllText(File_("save.json"), "broken Hodan");
            _store.Load(out _);
            _store.Save(d);
            _store.Save(d);
            d.Delete(d.Active);
            Assert.AreEqual("Liban", d.Active.Nickname);
            Assert.IsTrue(_store.SaveAndForgetOldCopies(d), _store.LastProblem);
            foreach (var f in Directory.GetFiles(_folder)) StringAssert.DoesNotContain("Hodan", File.ReadAllText(f), f);
            Assert.AreEqual(1, _store.Load(out _).Profiles.Count);
            d.Delete(d.Active);
            Assert.IsNull(d.Active);
            Assert.IsNull(SaveFormat.Read(SaveFormat.Write(d)).Active);
        }
    }
}
