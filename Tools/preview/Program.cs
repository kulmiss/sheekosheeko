// Plays the real screens on the stand-in engine:  dotnet run --project Tools/preview -- shots <folder>   or   -- monkey <taps> [seed]   or   -- check   or   -- script Docs/recording-script.csv
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Sheeko.App;
using Sheeko.Core;
using UnityEngine;
using UnityEngine.UI;
using AppMain = Sheeko.App.App;
using Object = UnityEngine.Object;

static class Program
{
    static string _root;
    static AppMain _app;

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        _root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(_root, "Assets/Sheeko"))) _root = Path.GetDirectoryName(_root) ?? throw new Exception("Run this inside the project.");
        if (args.Length > 1 && args[0] == "shots") { Shots(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "monkey") return Monkey(int.Parse(args[1]), args.Length > 2 ? int.Parse(args[2]) : 1);
        if (args.Length > 0 && args[0] == "check") return Check();
        if (args.Length > 1 && args[0] == "script") { File.WriteAllText(args[1], RecordingScript.Csv(Library().LoadContent()), new System.Text.UTF8Encoding(true)); return 0; }
        Console.WriteLine("shots <folder> | monkey <taps> [seed] | check | script <file.csv>");
        return 1;
    }

    // ---------- starting and stopping the app

    static AssetLibrary Library()
    {
        var art = Path.Combine(_root, "Assets/Sheeko/Art");
        string Text(string p) => File.ReadAllText(Path.Combine(_root, "Assets/Sheeko/Content", p));
        var advances = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, float>>>(File.ReadAllText(Path.Combine(_root, "Tools/preview/font-widths.json")));
        Font Font(string n) => new Font { name = n, Family = n, LineHeight = n.StartsWith("Andika") ? 1.6f : 1.2f, Advance = advances[n].ToDictionary(p => int.Parse(p.Key), p => p.Value) };
        var clips = Directory.GetFiles(Path.Combine(_root, "Assets/Sheeko/Audio"), "*.wav", SearchOption.AllDirectories).Select(f => Path.GetFileNameWithoutExtension(f)).ToList();
        // SHEEKO_VOICES=1 tries the app as it will be when every line is recorded
        if (Environment.GetEnvironmentVariable("SHEEKO_VOICES") == "1")
            clips.AddRange(File.ReadLines(Path.Combine(_root, "Docs/recording-script.csv")).Skip(1).Select(l => l.Split(',')[0]).Where(n => n.EndsWith(".wav")).Select(n => n.Substring(0, n.Length - 4)));
        return new AssetLibrary
        {
            sprites = Directory.GetFiles(art, "*.png", SearchOption.AllDirectories).Select(f => new Sprite { name = Path.GetFileNameWithoutExtension(f) }).ToArray(),
            clips = clips.Select(n => new AudioClip { name = n }).ToArray(),
            words = new TextAsset { text = Text("words.json") }, phrases = new TextAsset { text = Text("phrases.json") }, stickers = new TextAsset { text = Text("stickers.json") },
            letters = new TextAsset { text = Text("letters.json") }, starPictures = new TextAsset { text = Text("star_pictures.json") }, parents = new TextAsset { text = Text("parents.json") },
            stories = Directory.GetFiles(Path.Combine(_root, "Assets/Sheeko/Content/Stories"), "*.json").OrderBy(f => f, StringComparer.Ordinal).Select(f => new TextAsset { text = File.ReadAllText(f) }).ToArray(),
            titleFont = Font("Grandstander-Black"), textFont = Font("Andika-Regular"), boldFont = Font("Andika-Bold")
        };
    }

    static GameObject _host;

    static void Start(string save, bool fresh, int w = 1280, int h = 720, Rect? safe = null)
    {
        if (_host != null) { Object.Destroy(_host); World.Frame(0); }
        if (fresh && Directory.Exists(save)) Directory.Delete(save, true);
        Application.persistentDataPath = save;
        UnityEngine.Screen.width = w;
        UnityEngine.Screen.height = h;
        UnityEngine.Screen.safeArea = safe ?? new Rect(0, 0, w, h);
        // the scene holds one object with App on it, and its library is already filled in when Awake runs
        World.BeforeAwake = c => { if (c is AppMain) typeof(AppMain).GetField("assets", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(c, Library()); };
        _host = new GameObject("App");
        _app = _host.AddComponent<AppMain>();
        for (var i = 0; i < _host.transform.childCount; i++) if (_host.transform.GetChild(i).name == "Canvas") World.CanvasRoot = _host.transform.GetChild(i);
        World.Frame(1 / 60f);
    }

    static void Call(string method, params object[] args) => typeof(AppMain).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_app, args);
    static GameScreen Now => (GameScreen)typeof(AppMain).GetField("_screen", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_app);
    static void Wait(float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) World.Frame(1 / 60f); }

    static Vector2 Middle(string name)
    {
        var g = World.Drawn().Select(d => d.g).LastOrDefault(x => x is HitArea && x.gameObject.name == name) ?? throw new Exception("There is no \"" + name + "\" on " + Now.GetType().Name);
        var m = g.rectTransform.ToWorld();
        return new Vector2(m.x / World.PerPixel + UnityEngine.Screen.width / 2f, m.y / World.PerPixel + UnityEngine.Screen.height / 2f);
    }

    static void Tap(string name)
    {
        var at = Middle(name);
        World.Down(0, at);
        World.Frame(1 / 60f);
        var hit = World.Up(0, at);
        if (hit != name) throw new Exception("Tapping \"" + name + "\" reached \"" + hit + "\"");
        World.Frame(1 / 60f);
    }

    static Vector2 Stage(float x, float y)
    {
        // through the real safe-area maths
        var content = (RectTransform)_app.Stage.Content;
        var probe = Ui.Node(content, "probe", x, y, 0, 0);
        var m = probe.ToWorld();
        Object.Destroy(probe.gameObject);
        return new Vector2(m.x / World.PerPixel + UnityEngine.Screen.width / 2f, m.y / World.PerPixel + UnityEngine.Screen.height / 2f);
    }

    static void Drag(Vector2 from, Vector2 to, int steps)
    {
        World.Down(0, from);
        for (var i = 1; i <= steps; i++) { World.Move(0, new Vector2(from.x + (to.x - from.x) * i / steps, from.y + (to.y - from.y) * i / steps)); World.Frame(1 / 60f); }
        World.Up(0, to);
        World.Frame(1 / 60f);
    }

    /// <summary>Follows part of the letter on the screen, one finger movement for each line.</summary>
    static void Trace(float part)
    {
        T Field<T>(string n) => (T)typeof(TraceScreen).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Now);
        var t = Field<LetterTracing>("_tracing");
        var corner = Field<Vector2>("_corner");
        Vector2 At(Point q) => Stage(corner.x + q.X * TraceScreen.Scale, corner.y + q.Y * TraceScreen.Scale);
        while (!t.Finished)
        {
            var stroke = t.Stroke;
            var line = t.Line;
            World.Down(0, At(line[t.At]));
            var end = (int)((line.Length - 1) * part);
            for (var i = t.At; i <= end + 3 && t.Stroke == stroke; i += 3) { World.Move(0, At(line[Math.Min(i, end)])); World.Frame(1 / 60f); }
            World.Up(0, At(line[end]));
            World.Frame(1 / 60f);
            if (part < 1) return;
            if (t.Stroke == stroke) throw new Exception("The letter " + t.Letter.Id + " could not be traced");
        }
    }

    /// <summary>Drags up to this many pieces to where they belong, on any screen with pieces.</summary>
    static void SolveDrags(int most)
    {
        object Field(string n) { for (var t = Now.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Instance | BindingFlags.NonPublic); if (f != null) return f.GetValue(Now); } throw new Exception("No field " + n); }
        var places = (Vector2[])Field("_places");
        for (; most > 0 && (bool)Field("Waiting"); most--)
        {
            string name; int place;
            switch (Field("_game"))
            {
                case ShadowGame g: { var w = g.Pictures.First(x => !g.Placed(x)); name = w.Id; place = g.Shadows.IndexOf(w); break; }
                case SortGame g: { var w = g.Pictures.First(x => !g.Placed(x)); name = w.Id; place = g.Baskets[0].Id == w.Category ? 0 : 1; break; }
                case OrderGame g: { var q = g.Mixed.First(x => !g.Placed(x)); name = "page " + (q + 1); place = g.Pages.IndexOf(q); break; }
                case SpellGame g:
                    place = g.NextPlace;
                    name = "tile " + ((System.Collections.IEnumerable)Field("_tiles")).Cast<object>().Select((t, i) => (t, i))
                        .First(x => !(bool)x.t.GetType().GetField("Used").GetValue(x.t) && (string)x.t.GetType().GetField("Letter").GetValue(x.t) == g.Letters[place]).i;
                    break;
                default: throw new Exception("Nothing to drag on " + Now.GetType().Name);
            }
            Drag(Middle(name), Stage(places[place].x + 15, places[place].y - 10), 6);
        }
    }

    static void SolveGate()
    {
        var g = (ParentGate)typeof(GateScreen).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Now);
        while (g.Typed.Length > 0) Tap("rub");
        foreach (var c in (g.A * g.B).ToString()) Tap("digit " + c);
    }

    // ---------- pictures

    static void Shots(string folder)
    {
        Directory.CreateDirectory(folder);
        var pages = new List<string>();
        void Shot(string name) { File.WriteAllText(Path.Combine(folder, name + ".json"), Dump()); pages.Add(name); }
        var save = Path.Combine(Path.GetTempPath(), "sheeko-preview");

        T Game<T>() => (T)Now.GetType().GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Now);

        void Tour(string p, bool all)
        {
            void Also(string name) { if (all) Shot(p + name); }
            Wait(1); Shot(p + "title");
            Tap("start"); Wait(1); Also("profiles-empty");
            Tap("Add"); Wait(1);
            foreach (var c in "HODAN") Tap("key " + c);
            Tap("word_bisad"); Shot(p + "make");
            Tap("icon_check"); Wait(1); Shot(p + "home");

            Tap("stories"); Wait(1); Shot(p + "stories");
            foreach (var story in all ? _app.Content.Stories : _app.Content.Stories.Take(1))
            {
                if (story != _app.Content.Stories[0]) { Tap("camp"); Wait(1); Tap("icon_home"); Wait(1); Tap("stories"); Wait(1); }
                if (_app.Content.Stories.IndexOf(story) >= 3) { Tap("icon_next"); Wait(0.6f); if (_app.Content.Stories.IndexOf(story) == 3) Shot(p + "stories-2"); }
                Tap(story.Id); Wait(1); Shot(p + "call-" + story.Id);
                Tap("reply"); Wait(3); Shot(p + story.Id + "-01");
                for (var i = 2; i <= story.Pages.Count; i++) { Tap("icon_next"); Wait(1.2f); if (all || i == 5) Shot(p + story.Id + "-" + i.ToString("00")); }
                Tap("icon_next"); Wait(1); Shot(p + "order-" + story.Id);
                if (all) { Wait(2.4f); Also("order-hint-" + story.Id); }
                SolveDrags(1); Wait(0.5f); Also("order-half-" + story.Id);
                SolveDrags(9); Wait(3.4f); Shot(p + "reward-" + story.Id);
            }
            Tap("camp"); Wait(1); Also("camp-empty");
            foreach (var i in new[] { 0, 1, 2 }) Tap("slot " + i);
            Wait(1);
            Drag(Middle("aqal"), Stage(1000, 420), 8);
            Shot(p + "camp-night");
            Tap("Day and night"); Tap("Dance"); Wait(2.2f); Shot(p + "camp-day-dance");
            Tap("icon_home"); Wait(1);
            var had = _app.Child.Stickers.ToList();
            foreach (var s in _app.Content.Stickers) if (!had.Contains(s.Id)) _app.Child.Stickers.Add(s.Id);
            Tap("camp"); Wait(1); Shot(p + "camp-tray-full"); Tap("Later"); Wait(1); Shot(p + "camp-tray-2"); Tap("Dance");
            _app.Child.Stickers.Clear(); _app.Child.Stickers.AddRange(had);
            Tap("icon_home"); Wait(1); Also("home-2");

            Tap("words"); Wait(1); Shot(p + "words-animals");
            foreach (var g in new[] { "family", "food", "numbers", "colours", "nature", "home", "body", "clothes", "transport" }) { Tap(g); Wait(0.7f); Also("words-" + g); }
            Tap("colours"); Wait(0.7f); Tap("jaalle"); Wait(0.7f); Shot(p + "word-large");
            Tap("icon_x"); Tap("icon_home"); Wait(1);

            Tap("games"); Wait(1); Shot(p + "games");
            Tap("match"); Wait(1); Shot(p + "match-1");
            var match = Game<MatchGame>();
            Tap("picture " + match.Pictures[0].Id); Tap("name " + match.Pictures[1].Id); Wait(0.6f); Also("match-2-wrong");
            foreach (var w in match.Pictures.ToArray()) { Tap("name " + w.Id); Tap("picture " + w.Id); Wait(0.5f); if (w == match.Pictures[2]) Shot(p + "match-3"); }
            Wait(3); Also("reward-match");
            Tap("rest"); Wait(1); Tap("games"); Wait(1);

            foreach (var (name, rounds) in new[] { ("shadows", ShadowGame.Rounds), ("sort", SortGame.Rounds), ("spell", SpellGame.WordsPerGame) })
            {
                Tap(name); Wait(1); Shot(p + name + "-1");
                Wait(2.6f); Also(name + "-hint");
                for (var n = 1; n <= rounds; n++)
                {
                    SolveDrags(2); Wait(0.5f); Shot(p + name + "-" + n + "-half");
                    SolveDrags(99); Wait(0.7f); Shot(p + name + "-" + n + "-done");
                    Wait(2.6f);
                }
                Wait(1); Also("reward-" + name);
                Tap("rest"); Wait(1); Tap("games"); Wait(1);
            }
            if (_app.CanListen)
            {
                Tap("listen"); Wait(4); Shot(p + "listen-1");
                var listen = Game<WordGame>();
                for (var n = 1; n <= 5; n++) { Tap(listen.Round.Target.Id); Wait(5); }
                Tap("rest"); Wait(1); Tap("games"); Wait(1);
            }
            Tap("memory"); Wait(1); Shot(p + "memory-1");
            var memory = Game<MemoryGame>();
            Tap("card 0"); Tap("card " + memory.Cards.FindIndex(c => c.Word != memory.Cards[0].Word)); Wait(0.6f); Shot(p + "memory-2");
            Wait(1.5f);
            foreach (var pair in memory.Cards.GroupBy(c => c.Word).ToArray())
            {
                foreach (var c in pair) { Tap("card " + memory.Cards.IndexOf(c)); Wait(0.2f); }
                Wait(0.6f); if (pair.Key == memory.Cards[0].Word) Also("memory-3");
            }
            Shot(p + "memory-done"); Wait(3); Also("reward-memory");
            Tap("rest"); Wait(1); Tap("games"); Wait(1);

            Tap("stars"); Wait(1.5f);
            var stars = Game<StarGame>();
            for (var n = 1; n <= StarGame.PicturesPerGame; n++)
            {
                for (var i = 1; i <= stars.Picture.Points.Length; i++) { if (i == 5) Shot(p + "stars-" + n); Tap("star " + i); Wait(0.3f); }
                Wait(2); Shot(p + "stars-" + n + "-done");
                Tap("icon_next"); Wait(1.2f);
            }
            Tap("rest"); Wait(1); Tap("games"); Wait(1);

            Tap("trace"); Wait(1);
            Trace(0.6f); Shot(p + "trace-1");
            Trace(1); Wait(0.5f); Shot(p + "trace-1-done");
            Tap("slot 9"); Wait(0.5f); Trace(1); Tap("slot 10"); Wait(0.3f); Shot(p + "trace-dh");
            Trace(1); Wait(3); Also("reward-trace");
            Tap("again"); Wait(1);
            if (all)
            {
                for (var i = 0; i < _app.Content.Letters.Count; i++) { if (i % 11 == 0 && i > 0) Tap("Later"); Tap("slot " + i); Wait(0.2f); Shot("letter-" + (i + 1).ToString("00")); }
            }
            Tap("icon_back"); Wait(1);

            Tap("caravan"); Wait(0.8f); Shot(p + "run-1-running");
            var game = Game<WordGame>();
            for (var stop = 1; stop <= 5; stop++)
            {
                Wait(5);
                if (stop == 1) Shot(p + "run-1-asking");
                if (stop == 3) { Tap(game.Round.Options.First(w => w != game.Round.Target).Id); Wait(0.8f); Also("run-3-missed"); }
                Tap(game.Round.Target.Id);
                Wait(0.45f); if (stop == 2) Also("run-2-leap");
                Wait(0.9f);
            }
            Wait(2.2f); Also("run-arrived");
            Wait(3); Shot(p + "reward-run");
            Tap("rest"); Wait(1); Shot(p + "home-end");

            Tap("icon_adult"); Wait(1);
            Tap("digit 9"); Tap("digit 9"); Shot(p + "gate");
            SolveGate(); Wait(1); Shot(p + "parent-progress");
            foreach (var tab in new[] { "storyHelp", "settings", "about" }) { Tap(_app.Content.Parents.Get(tab, false)); Wait(0.3f); Shot(p + "parent-" + tab); }
            Tap("Settings"); Tap("Soomaali"); Wait(0.2f); Shot(p + "parent-so-settings");
            foreach (var tab in new[] { "progress", "storyHelp", "about" }) { Tap(_app.Content.Parents.Get(tab, true)); Wait(0.3f); Also("parent-so-" + tab); }
            Tap("Dejinta"); Tap("English"); Tap("Delete this profile"); Also("parent-delete");
            Tap("Back to the app"); Wait(1); Tap("icon_back"); Wait(1); Shot(p + "profiles");
        }
        Start(save, true); Tour("a-", true);
        Start(save, true, 2400, 1080, new Rect(110, 48, 2290, 1032)); Tour("b-phone-", false);
        Start(save, true, 2048, 1536); Tour("c-tablet-", false);
        // long names, three children, a full camp and no English, on screens of unusual shapes
        foreach (var (p, w, h) in new[] { ("d-square-", 1080, 1080), ("e-wide-", 2640, 1080), ("f-tall-", 1080, 2400) })
        {
            Start(save, true, w, h);
            Tap("start"); Wait(1);
            foreach (var letter in "WMO")
            {
                Tap("Add"); Wait(1);
                for (var i = 0; i < 13; i++) Tap("key " + letter);
                Shot(p + "make-" + letter);
                Tap("icon_check"); Wait(1); Tap("icon_back"); Wait(1);
            }
            Shot(p + "profiles");
            Tap("Child 0"); Wait(1);
            _app.Save.Settings.EnglishHelp = false;
            foreach (var s in _app.Content.Stickers) if (!_app.Child.Stickers.Contains(s.Id)) _app.Child.Stickers.Add(s.Id);
            for (var i = 0; i < 4; i++) { _app.Child.Win(MemoryGame.Id); _app.Child.Win(ShadowGame.Id); _app.Child.Win(SpellGame.Id); }
            _app.Child.Win(MemoryGame.Id); _app.Child.Win(ShadowGame.Id); _app.Child.Win(SpellGame.Id);
            foreach (var w2 in _app.Content.GameWords.Take(6)) { _app.Review.Answer(_app.Child, w2.Id, false); }
            Shot(p + "home");
            Tap("camp"); Wait(1);
            for (var i = 0; i < _app.Child.Stickers.Count; i++) { if (i % 11 == 0 && i > 0) { Tap("Later"); Wait(0.2f); } Tap("slot " + i); }
            Wait(1); Shot(p + "camp-full"); Tap("icon_home"); Wait(1);
            Tap("stories"); Wait(1); Shot(p + "stories"); Tap("icon_next"); Wait(1); Tap("diin_iyo_dayax"); Wait(1); Tap("reply"); Wait(1);
            for (var i = 0; i < 4; i++) { Tap("icon_next"); Wait(1.2f); }
            Shot(p + "story"); Tap("icon_home"); Wait(1); Tap("icon_home"); Wait(1);
            Tap("words"); Wait(1); Shot(p + "words"); Tap("geel"); Wait(1); Shot(p + "word-large"); Tap("icon_x"); Tap("icon_home"); Wait(1);
            Tap("games"); Wait(1); Shot(p + "games");
            foreach (var g in new[] { "shadows", "sort", "memory", "caravan", "stars", "trace", "spell", "match" }) { Tap(g); Wait(g == "caravan" ? 5 : 1); Shot(p + g); Tap("icon_back"); Wait(1); }
            Tap("icon_home"); Wait(1); Tap("icon_adult"); Wait(1); Shot(p + "gate"); SolveGate(); Wait(1); Shot(p + "parent");
        }
        File.WriteAllText(Path.Combine(folder, "index.json"), JsonSerializer.Serialize(pages));
        foreach (var p in Debug.Problems) Console.WriteLine(p);
        Console.WriteLine(pages.Count + " screens");
    }

    static string Dump()
    {
        var items = new List<object>();
        foreach (var (g, alpha) in World.Drawn())
        {
            if (g is HitArea) continue;
            var m = g.rectTransform.ToWorld();
            var r = g.rectTransform.Local;
            var c = g.color;
            var a = c.a * alpha * g.gameObject.GetComponent<CanvasRenderer>().Alpha;
            if (a <= 0) continue;
            var css = $"rgb({c.r * 255:0},{c.g * 255:0},{c.b * 255:0})";
            var at = new[] { m.a, m.b, m.c, m.d, m.x, m.y, r.x, r.y, r.width, r.height };
            if (g is Text t) items.Add(new { at, a, css, text = t.Shown, wraps = t.horizontalOverflow == HorizontalWrapMode.Wrap, right = t.alignment == TextAnchor.MiddleRight, top = t.alignment == TextAnchor.UpperLeft || t.alignment == TextAnchor.UpperCenter, font = t.font.Family, size = t.fontSize, left = t.alignment == TextAnchor.MiddleLeft || t.alignment == TextAnchor.UpperLeft, line = t.lineSpacing });
            else if (g is LineDrawing d) items.Add(new { at, a, css, lines = d.All.Where(l => l.Points.Count > 0).Select(l => new { w = l.Width, p = l.Points.Select(q => new[] { q.x, q.y }) }) });
            else if (g is Image i) items.Add(new { at, a, css, sprite = i.sprite?.name, type = i.type.ToString(), mult = i.pixelsPerUnitMultiplier, keep = i.preserveAspect, white = c.r == 1 && c.g == 1 && c.b == 1 });
        }
        return JsonSerializer.Serialize(new { w = UnityEngine.Screen.width, h = UnityEngine.Screen.height, k = 1 / World.PerPixel, items });
    }

    // ---------- promises to the child

    /// <summary>Plays every game to its end again and again, and leaves at the first possible moment. The sticker must still come.</summary>
    static int Check()
    {
        void Must(bool ok, string what) { if (!ok) throw new Exception(what + " (on " + Now.GetType().Name + ")"); if (Debug.Problems.Count > 0) throw new Exception(Debug.Problems[0]); }
        T Game<T>() => (T)Now.GetType().GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Now);
        void Escape() { Input.Escape = true; World.Frame(1 / 60f); Input.Escape = false; World.Frame(1 / 60f); }
        void Until(Func<bool> done, string what) { for (var i = 0; i < 1200 && !done(); i++) World.Frame(1 / 60f); Must(done(), what); }

        var finish = new Dictionary<string, Action>
        {
            ["shadows"] = () => { while (Now is ShadowsScreen && Game<ShadowGame>().Round < ShadowGame.Rounds - 1) { SolveDrags(99); Wait(2); } SolveDrags(99); },
            ["sort"] = () => { SolveDrags(99); Wait(2.2f); SolveDrags(99); },
            ["spell"] = () => { for (var i = 1; i < SpellGame.WordsPerGame; i++) { SolveDrags(99); Wait(2.6f); } SolveDrags(99); },
            ["match"] = () => { foreach (var w in Game<MatchGame>().Pictures.ToArray()) { Tap("picture " + w.Id); Tap("name " + w.Id); } },
            ["memory"] = () => { var g = Game<MemoryGame>(); foreach (var pair in g.Cards.GroupBy(c => c.Word).ToArray()) foreach (var c in pair) Tap("card " + g.Cards.IndexOf(c)); },
            ["stars"] = () =>
            {
                var g = Game<StarGame>();
                for (var n = 1; ; n++)
                {
                    for (var i = 1; i <= g.Picture.Points.Length; i++) Tap("star " + i);
                    if (n == StarGame.PicturesPerGame) return;
                    Wait(1.5f); Tap("icon_next"); Wait(1);
                }
            },
            ["trace"] = () =>
            {
                var had = _app.Child.Letters.Count;
                do { Trace(1); if (_app.Child.Letters.Count % LetterProgress.LettersPerSticker != 0 || _app.Child.Letters.Count == had) Tap("icon_next"); } while (_app.Child.Letters.Count - had < LetterProgress.LettersPerSticker);
            },
            ["caravan"] = () =>
            {
                var g = Game<WordGame>();
                while (!g.Finished)
                {
                    var next = g.Reached;
                    Until(() => World.Drawn().Any(d => d.g is HitArea && g.Round != null && !g.Round.Solved && d.g.gameObject.name == g.Round.Target.Id && World.Raycast(Middle(d.g.gameObject.name)) == d.g.gameObject), "The right balloon never came");
                    Wait(0.6f);
                    Tap(g.Round.Target.Id);
                    Must(g.Reached == next + 1, "The right balloon was not accepted");
                }
            }
        };
        Start(Path.Combine(Path.GetTempPath(), "sheeko-check"), true);
        Tap("start"); Wait(0.5f); Tap("Add"); Wait(0.5f); Tap("icon_check"); Wait(0.5f); Tap("games"); Wait(0.5f);
        var most = 0;
        for (var round = 1; round <= 6; round++) // the games grow along the way
        {
            _app.Save.Settings.LessMovement = round % 3 == 0;
            foreach (var g in finish)
            {
                Tap(g.Key); Wait(0.6f);
                var had = _app.Child.Stickers.Count;
                g.Value();
                if (round % 2 == 0) Escape(); else Tap("icon_back");
                World.Frame(1 / 60f);
                Must(Now is RewardScreen, "Leaving " + g.Key + " at the end gave no reward");
                Must(_app.Child.Stickers.Count == Math.Min(had + 1, _app.Content.Stickers.Count), g.Key + " gave " + (_app.Child.Stickers.Count - had) + " stickers");
                Wait(0.5f); Tap("again"); Wait(0.5f);
                Must(Now.GetType() != typeof(RewardScreen), "Again did not start " + g.Key);
                Tap("icon_back"); Wait(0.5f);
                Must(Now is GamesScreen && _app.Child.Stickers.Count == Math.Min(had + 1, _app.Content.Stickers.Count), "Leaving " + g.Key + " at the start gave something");
            }
            if (round == 1) most = World.Behaviours.Count;
            else Must(World.Behaviours.Count <= most, "Closed screens leave things behind: " + World.Behaviours.Count + " instead of " + most);
        }
        AudioSettings.Change();
        Tap("icon_home"); Wait(0.5f); Tap("stories"); Wait(0.5f);
        var last = _app.Content.Stories.Last();
        Tap("icon_next"); Wait(0.5f); Tap(last.Id); Wait(0.5f); Tap("reply"); Wait(1); Tap("icon_home"); Wait(0.5f);
        Middle(last.Id); // the shelf opens where that story stands
        Buttons();
        Console.WriteLine("Every finished game gives its sticker, at every size.");
        return 0;
    }

    /// <summary>Names, music, saving and wrong pieces do what the child or the parent expects.</summary>
    static void Buttons()
    {
        void Must(bool ok, string what) { if (!ok) throw new Exception(what + " (on " + Now.GetType().Name + ")"); if (Debug.Problems.Count > 0) throw new Exception(Debug.Problems[0]); }
        object Field(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Instance | BindingFlags.NonPublic); if (f != null) return f.GetValue(o); } throw new Exception("No field " + n); }
        var save = Path.Combine(Path.GetTempPath(), "sheeko-check-2");
        Start(save, true);
        var music = (AudioSource)Field(_app.Sound, "_music");
        Must(music.isPlaying && AudioListener.volume == 1, "The music does not play");
        Tap("icon_sound"); Must(!music.isPlaying && AudioListener.volume == 0, "The sound button does not silence the app");
        AudioSettings.Change(); Must(!music.isPlaying, "New headphones start the music although the sound is off");
        Tap("icon_sound"); Must(music.isPlaying && AudioListener.volume == 1, "The sound does not come back");
        _app.Save.Settings.Music = false; _app.Sound.Apply(_app.Save.Settings); Must(!music.isPlaying && AudioListener.volume == 1, "The music cannot be turned off alone");
        _app.Save.Settings.Music = true; _app.Sound.Apply(_app.Save.Settings);

        Tap("start"); Wait(0.5f); Tap("Add"); Wait(0.5f);
        Tap("key rub"); // nothing to rub out yet
        foreach (var c in "HODX") Tap("key " + c);
        Tap("key rub"); foreach (var c in "AN") Tap("key " + c);
        Tap("icon_check"); Wait(0.5f);
        Must(_app.Save.Profiles.Count == 1 && _app.Child.Nickname == "Hodan", "The name became \"" + _app.Child.Nickname + "\"");
        Call("OnApplicationPause", true);
        Start(save, false);
        Must(_app.Save.Profiles.Count == 1 && _app.Child.Nickname == "Hodan", "The new child was not saved when the app was left");

        // the phone is full for a moment while something changes, and nothing changes after that
        Directory.Move(Path.Combine(save, "save"), Path.Combine(save, "away"));
        File.WriteAllText(Path.Combine(save, "save"), "");
        _app.Child.Stickers.Add("malab"); _app.SaveSoon(); Wait(5);
        File.Delete(Path.Combine(save, "save"));
        Wait(30); Debug.Problems.Clear(); // the warning about it
        Start(save, false);
        Must(_app.Save.Profiles.Count == 1 && _app.Child.Stickers.Contains("malab"), "A failed save is not tried again");

        Tap("start"); Wait(0.5f);
        if (Now is ProfilesScreen) { Tap("Child 0"); Wait(0.5f); }
        Tap("games"); Wait(0.5f); Tap("sort"); Wait(0.6f);
        // a picture in the wrong basket goes back to where it was
        var sort = (SortGame)Field(Now, "_game");
        var places = (Vector2[])Field(Now, "_places");
        var w = sort.Pictures[0];
        var home = Middle(w.Id);
        var wrong = sort.Baskets[0].Id == w.Category ? 1 : 0;
        Drag(home, Stage(places[wrong].x, places[wrong].y), 6); Wait(1);
        var back = Middle(w.Id);
        Must(!sort.Placed(w) && Math.Abs(back.x - home.x) < 2 && Math.Abs(back.y - home.y) < 2, "A wrong piece does not go back");
        // a piece that is only tapped stays where it is
        World.Down(0, home); World.Frame(1 / 60f); World.Up(0, home); Wait(1); back = Middle(w.Id);
        Must(!sort.Placed(w) && Math.Abs(back.x - home.x) < 2, "A tapped piece moved away");
    }

    /// <summary>After some quiet seconds every game must wait for the child, or have gone on to the reward.</summary>
    static void NotStuck()
    {
        object Field(string n) { for (var t = Now.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Instance | BindingFlags.NonPublic); if (f != null) return f.GetValue(Now); } throw new Exception("No field " + n); }
        var ok = Now switch
        {
            DragScreen _ => (bool)Field("Waiting"),
            CaravanScreen _ => Field("_step").ToString() == "Asking",
            ListenScreen _ => (bool)Field("_asking"),
            MemoryScreen _ => !((MemoryGame)Field("_game")).Finished,
            MatchScreen _ => !((MatchGame)Field("_game")).Finished,
            _ => true
        };
        if (!ok) throw new Exception("The game does not go on");
        // what the child sees must be what the game remembers
        object Of(object o, string n) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(o);
        if (Now is MemoryScreen)
        {
            var faces = ((System.Collections.IEnumerable)Field("_faces")).Cast<object>().ToArray();
            var cards = ((MemoryGame)Field("_game")).Cards;
            for (var i = 0; i < faces.Length; i++)
                if (((GameObject)Of(faces[i], "Front")).activeSelf != cards[i].Up || ((GameObject)Of(faces[i], "Back")).activeSelf == cards[i].Up || (cards[i].Up && !cards[i].Done && cards.Count(c => c.Up && !c.Done) > 1)) throw new Exception("Card " + i + " shows the wrong side");
        }
        if (Now is CampScreen)
        {
            var pieces = ((System.Collections.IEnumerable)Field("_pieces")).Cast<object>().ToArray();
            var camp = _app.Child.Camp;
            if (pieces.Length != camp.Count) throw new Exception(pieces.Length + " stickers are shown, and " + camp.Count + " are in the camp");
            foreach (var q in pieces)
            {
                var item = (CampItem)Of(q, "Item"); var half = ((Sticker)Of(q, "Sticker")).Size / 2; var at = ((RectTransform)Of(q, "Rect")).anchoredPosition + new Vector2(-half, half);
                if (!camp.Contains(item) || Math.Abs(at.x - item.X) > 0.1f || Math.Abs(-at.y - item.Y) > 0.1f) throw new Exception("The sticker " + item.Sticker + " is shown in the wrong place: " + at.x + " " + at.y + " and " + item.X + " " + item.Y);
            }
        }
        // every piece that is still to be placed must be where it can be seen and touched
        if (Now is DragScreen)
        {
            var names = Field("_game") switch { ShadowGame g => g.Pictures.Where(w => !g.Placed(w)).Select(w => w.Id), SortGame g => g.Pictures.Where(w => !g.Placed(w)).Select(w => w.Id), OrderGame g => g.Mixed.Where(q => !g.Placed(q)).Select(q => "page " + (q + 1)), _ => new string[0] };
            foreach (var n in names) if (World.Raycast(Middle(n))?.name != n) throw new Exception("The piece " + n + " cannot be touched");
        }
    }

    // ---------- a child who taps everything

    static int Monkey(int taps, int seed)
    {
        var random = new System.Random(seed);
        var save = Path.Combine(Path.GetTempPath(), "sheeko-monkey-" + seed);
        int solved = 0, traced = 0, gates = 0, drags = 0;
        var visits = new Dictionary<string, int>();
        var most = 0;
        // things made on a screen and never removed would slow the app down after a long time
        var made = new Dictionary<string, int>();
        Start(save, Environment.GetEnvironmentVariable("SHEEKO_KEEP") == null); // or go on with the children of the last run
        for (var n = 0; n < taps; n++)
        {
            try
            {
                var name = Now.GetType().Name;
                visits[name] = visits.TryGetValue(name, out var v) ? v + 1 : 1;
                if (Now is TraceScreen && random.Next(5) == 0 && !_app.ChangingScreen) { Trace(random.Next(4) == 0 ? 0.5f : 1); traced++; continue; }
                if (Now is GateScreen && random.Next(4) == 0 && !_app.ChangingScreen) { SolveGate(); gates++; continue; }
                if (Now is DragScreen && random.Next(5) == 0 && !_app.ChangingScreen) { SolveDrags(1); solved++; continue; }
                var targets = World.Drawn().Select(d => d.g).Where(g => g is HitArea).Select(g => g.gameObject.name).ToArray();
                // leaving is rare, or no game would ever be finished
                if (random.Next(60) > 0) targets = targets.Where(t => t != "Floor" && (t != "icon_home" || random.Next(25) == 0) && t != "icon_sound" && (t != "Veil" || random.Next(5) == 0) && (t != "icon_back" || random.Next(20) == 0)).ToArray();
                var fingers = random.Next(5) == 0 ? 2 : 1;
                var spots = new Vector2[fingers];
                for (var f = 0; f < fingers; f++)
                {
                    spots[f] = random.Next(25) == 0 || targets.Length == 0 ? new Vector2(random.Next(UnityEngine.Screen.width), random.Next(UnityEngine.Screen.height)) : Middle(targets[random.Next(targets.Length)]);
                    World.Down(f, spots[f]);
                }
                for (var i = random.Next(4); i > 0; i--) World.Frame(Step());
                if (random.Next(6) == 0)
                {
                    drags++;
                    for (var i = random.Next(12); i > 0; i--) { World.Move(random.Next(fingers), new Vector2(random.Next(-200, UnityEngine.Screen.width + 200), random.Next(-200, UnityEngine.Screen.height + 200))); World.Frame(Step()); }
                }
                for (var f = 0; f < fingers; f++) World.Up(f, random.Next(12) == 0 ? new Vector2(0, 0) : spots[f]);
                for (var i = random.Next(random.Next(6) == 0 ? 400 : 20); i > 0; i--) World.Frame(Step());
                most = Math.Max(most, World.Drawn().Count());
                var living = _app.transform.All().Count();
                made[Now.GetType().Name] = Math.Max(living, made.TryGetValue(Now.GetType().Name, out var m) ? m : 0);
                if (living > 1500) throw new Exception(living + " things alive on one screen");
                switch (random.Next(400))
                {
                    case 0: Input.Escape = true; World.Frame(Step()); Input.Escape = false; break;
                    case 1: Call("OnApplicationPause", true); Call("OnApplicationPause", false); World.Frame(4); break;
                    case 2: { var (w, h) = new[] { (1280, 720), (2400, 1080), (2048, 1536), (720, 1600), (3120, 1440) }[random.Next(5)]; UnityEngine.Screen.width = w; UnityEngine.Screen.height = h; UnityEngine.Screen.safeArea = new Rect(random.Next(120), 0, w - 130, h - random.Next(60)); World.Frame(Step()); break; }
                    case 3: // closed and opened again; everything saved must come back
                        Call("OnApplicationPause", true);
                        var before = SaveFormat.Write(_app.Save);
                        Start(save, false);
                        if (SaveFormat.Write(_app.Save) != before) throw new Exception("The save changed after a restart on " + name);
                        break;
                    case 5: // the phone rings while fingers are on the screen
                        World.Down(0, new Vector2(random.Next(UnityEngine.Screen.width), random.Next(UnityEngine.Screen.height)));
                        var there = World.Drawn().Select(d => d.g).Where(g => g is HitArea).ToArray();
                        World.Down(1, Middle(there[random.Next(there.Length)].gameObject.name));
                        World.Frame(Step());
                        World.Focus(false);
                        World.Frame(Step());
                        World.Focus(true);
                        for (var f = 0; f < 2; f++) { World.Move(f, new Vector2(300, 300)); World.Up(f, new Vector2(300, 300)); }
                        break;
                    case 6: AudioSettings.Change(); break;
                    case 7: World.Down(2, new Vector2(random.Next(UnityEngine.Screen.width), random.Next(UnityEngine.Screen.height))); break; // a hand rests on the screen for a while
                    case 8: World.Up(2, new Vector2(random.Next(UnityEngine.Screen.width), random.Next(UnityEngine.Screen.height))); break;
                    case 9: case 10: case 11: case 12: case 13: case 14: case 15: case 16: Wait(9); NotStuck(); break;
                    case 4: _app.Save.Settings.LessMovement ^= true; _app.Save.Settings.EnglishHelp ^= true; _app.SaveSoon(); break;
                }
                if (Debug.Problems.Count > 0) throw new Exception(Debug.Problems[0]);
            }
            catch (Exception e)
            {
                Console.WriteLine("Tap " + n + " on " + Now.GetType().Name + ": " + e);
                return 1;
            }
        }
        Console.WriteLine(taps + " taps without an error. Most things drawn at once: " + most);
        foreach (var p in visits.OrderBy(p => p.Key)) Console.WriteLine("  " + p.Key + " " + p.Value + " taps, at most " + (made.TryGetValue(p.Key, out var m) ? m : 0) + " things");
        Console.WriteLine("  letters traced " + traced + ", gates opened " + gates + ", pieces placed " + solved + ", drags " + drags);
        foreach (var child in _app.Save.Profiles) Console.WriteLine("  \"" + child.Nickname + "\": words met " + child.Words.Count + ", stickers " + child.Stickers.Count + ", in camp " + child.Camp.Count + ", stories finished " + child.Stories.Values.Sum(s => s.Finished) + ", letters " + child.Letters.Count);
        return 0;

        float Step() => random.Next(30) == 0 ? 0.2f : random.Next(2) == 0 ? 1 / 60f : 1 / 30f;
    }
}
