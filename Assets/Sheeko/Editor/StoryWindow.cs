using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Sheeko.App;
using Sheeko.Core;
using UnityEditor;
using UnityEngine;

namespace Sheeko.EditorTools
{
    /// <summary>
    /// Write and change stories without touching the files by hand: pages, text, pictures, the hidden star, and the
    /// time of each word in a recording. Open it with Sheeko > Story editor.
    /// </summary>
    public sealed class StoryWindow : EditorWindow
    {
        const string StoryFolder = Folders.Root + "/Content/Stories";
        const float Side = 300, StageWidth = 1280, StageHeight = 720, TextTop = 548;
        static readonly string[] Skies = { "day", "dusk", "night" }, Origins = { "original", "traditional", "adapted" };
        static readonly Color[] SkyTints = { new Color(0.62f, 0.88f, 0.85f), new Color(0.78f, 0.35f, 0.45f), new Color(0.17f, 0.19f, 0.49f) };

        enum Grip { None, Move, Size, Star }

        // kept as text, because Unity can remember text when it reloads scripts
        [SerializeField] string _text, _saved, _path;
        [SerializeField] int _page, _picked = -1;

        AssetLibrary _library;
        ContentPack _pack;
        Story _story;
        string _problem;
        List<Issue> _issues = new List<Issue>();
        readonly List<string> _undo = new List<string>(), _redo = new List<string>();
        readonly Dictionary<string, Texture2D> _art = new Dictionary<string, Texture2D>();
        Vector2 _left, _right;
        Grip _grip;
        Vector2 _offset;
        string _newId = "";
        WordTimer _timer;
        int _showWord = -1;

        [MenuItem("Sheeko/Story editor", priority = 10)]
        static void Open()
        {
            var w = GetWindow<StoryWindow>("Story editor");
            w.minSize = new Vector2(1100, 640);
        }

        void OnEnable()
        {
            _library = LibraryBuilder.Refresh();
            if (string.IsNullOrEmpty(_text)) { if (_library.stories.Length > 0) OpenFile(AssetDatabase.GetAssetPath(_library.stories[0])); }
            else Read(_text);
            EditorApplication.update += Tick;
        }

        // a recording may have been added in the meantime
        void OnFocus() { if (_pack != null) Check(); }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            Preview.Stop();
        }

        bool Unsaved => _text != _saved;

        /// <summary>Unity calls this when the window closes and "Save" is chosen.</summary>
        public override void SaveChanges()
        {
            Save();
            if (!Unsaved) base.SaveChanges(); // a story with a problem cannot be saved yet, so the window stays
        }

        // ---------- files

        ContentFiles OtherFiles()
        {
            var f = new ContentFiles
            {
                Words = _library.words.text, Phrases = _library.phrases.text, Stickers = _library.stickers.text, Letters = _library.letters.text,
                StarPictures = _library.starPictures.text, Parents = _library.parents.text
            };
            return f;
        }

        /// <summary>Loads a story from text. On a problem the current story stays as it is.</summary>
        bool Read(string text)
        {
            try
            {
                var files = OtherFiles();
                files.Stories.Add(text);
                _pack = ContentPack.Load(files);
                _story = _pack.Stories[0];
                _text = text;
                _problem = null;
                _page = Mathf.Clamp(_page, 0, _story.Pages.Count - 1);
                if (_picked >= Page.Objects.Count) _picked = -1;
                Check();
                return true;
            }
            catch (DataException e)
            {
                _problem = e.Message;
                return false;
            }
        }

        void Check()
        {
            var art = new HashSet<string>(_library.sprites.Select(s => s.name));
            var audio = new HashSet<string>(_library.clips.Select(c => c.name));
            _issues = ContentCheck.Run(_pack, art.Contains, audio.Contains).FindAll(i => i.Where.StartsWith("story ", StringComparison.Ordinal) && i.Kind != IssueKind.NeedsReview);
        }

        void OpenFile(string path)
        {
            _page = 0;
            _picked = -1;
            _undo.Clear();
            _redo.Clear();
            StopTiming();
            var text = File.ReadAllText(path);
            if (!Read(text)) { Debug.LogError("Sheeko: " + path + ": " + _problem); return; }
            // compare with how this tool writes it, so a file with other spacing does not look changed
            _text = _saved = StoryFile.Write(_story);
            _path = path;
        }

        void Save()
        {
            if (_problem != null || _story == null) return;
            File.WriteAllText(_path, _text);
            _saved = _text;
            AssetDatabase.ImportAsset(_path);
            _library = LibraryBuilder.Refresh();
            Debug.Log("Sheeko: saved " + _path);
        }

        bool MayLeave() => !Unsaved || EditorUtility.DisplayDialog("Story editor", "This story has changes that are not saved. Lose them?", "Lose changes", "Stay");

        void NewStory()
        {
            try
            {
                var all = _library.LoadContent();
                var s = StoryEdit.New(_newId.Trim(), all);
                var text = StoryFile.Write(s);
                _page = 0;
                _picked = -1;
                _undo.Clear();
                _redo.Clear();
                if (!Read(text)) return;
                _saved = "";
                _path = StoryFolder + "/" + s.Id + ".json";
                _newId = "";
            }
            catch (DataException e) { EditorUtility.DisplayDialog("Story editor", e.Message, "OK"); }
        }

        // ---------- changes

        /// <summary>Call after changing the story.</summary>
        void Changed()
        {
            _timer = null; // it counts the words of the text as it was
            var before = _text;
            var after = StoryFile.Write(_story);
            if (after == before) { _problem = null; return; }
            if (!Read(after)) return; // an empty text, for example: wait until it is filled in
            _undo.Add(before);
            if (_undo.Count > 200) _undo.RemoveAt(0);
            _redo.Clear();
        }

        void Step(List<string> from, List<string> to)
        {
            if (from.Count == 0) return;
            to.Add(_text);
            var text = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            GUIUtility.keyboardControl = 0;
            Read(text);
        }

        StoryPage Page => _story.Pages[_page];
        PageObject Picked => _picked >= 0 && _picked < Page.Objects.Count ? Page.Objects[_picked] : null;

        // ---------- drawing the window

        void OnGUI()
        {
            hasUnsavedChanges = _story != null && Unsaved; // or closing the window would lose them without a question
            saveChangesMessage = "This story has changes that are not saved.";
            if (_story == null)
            {
                EditorGUILayout.HelpBox(_problem ?? "There is no story. Choose Sheeko > Set up project first.", MessageType.Warning);
                NewStoryRow();
                return;
            }
            Keys();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(Side));
            LeftSide();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            Middle();
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(GUILayout.Width(Side));
            RightSide();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void Keys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Space && _timer != null && !_timer.Done) { MarkWord(); e.Use(); return; }
            if (!e.control && !e.command) return;
            if (e.keyCode == KeyCode.S) { Save(); e.Use(); }
            else if (e.keyCode == KeyCode.Z && !EditorGUIUtility.editingTextField) { Step(_undo, _redo); e.Use(); }
            else if (e.keyCode == KeyCode.Y && !EditorGUIUtility.editingTextField) { Step(_redo, _undo); e.Use(); }
        }

        void LeftSide()
        {
            var paths = _library.stories.Select(AssetDatabase.GetAssetPath).ToList();
            var now = paths.IndexOf(_path);
            var chosen = EditorGUILayout.Popup("Story", now, paths.Select(Path.GetFileNameWithoutExtension).ToArray());
            if (chosen != now && chosen >= 0 && MayLeave()) { OpenFile(paths[chosen]); return; }

            EditorGUILayout.BeginHorizontal();
            if (Press(Unsaved ? "Save *" : "Save", Unsaved && _problem == null)) Save();
            if (Press("Undo", _undo.Count > 0)) Step(_undo, _redo);
            if (Press("Redo", _redo.Count > 0)) Step(_redo, _undo);
            EditorGUILayout.EndHorizontal();
            NewStoryRow();

            _left = EditorGUILayout.BeginScrollView(_left);
            EditorGUILayout.LabelField("Pages", EditorStyles.boldLabel);
            for (var i = 0; i < _story.Pages.Count; i++)
            {
                var on = GUILayout.Toggle(i == _page, (i + 1) + ". " + _story.Pages[i].Somali, EditorStyles.miniButton);
                if (on && i != _page) GoTo(i);
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add")) { StoryEdit.AddPage(_story, _page + 1); Changed(); GoTo(_page + 1); }
            if (Press("Up", _page > 0)) { StoryEdit.MovePage(_story, _page, _page - 1); _page--; Changed(); }
            if (Press("Down", _page < _story.Pages.Count - 1)) { StoryEdit.MovePage(_story, _page, _page + 1); _page++; Changed(); }
            if (Press("Remove", _story.Pages.Count > 1)) { _story.Pages.RemoveAt(_page); _page = Mathf.Min(_page, _story.Pages.Count - 1); Changed(); GoTo(_page); }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("About the story", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _story.TitleSomali = EditorGUILayout.TextField("Somali title", _story.TitleSomali);
            _story.TitleEnglish = EditorGUILayout.TextField("English title", _story.TitleEnglish);
            _story.Origin = Choose("Origin", _story.Origin, Origins);
            _story.Source = EditorGUILayout.TextField("Source", _story.Source);
            _story.Review = Choose("Review", _story.Review, new[] { ContentPack.NeedsReview, "approved" });
            _story.Cover = Choose("Cover", _story.Cover, _pack.Words.Select(w => w.Art).Distinct().ToArray());
            _story.Sticker = Choose("Sticker", _story.Sticker, _pack.Stickers.Select(s => s.Id).ToArray());
            var words = _pack.GameWords.Select(w => w.Id).ToArray();
            EditorGUILayout.LabelField("Words to practise after the story");
            for (var i = 0; i < _story.Practise.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                _story.Practise[i] = Choose(" ", _story.Practise[i], words);
                if (GUILayout.Button("x", GUILayout.Width(24))) { _story.Practise.RemoveAt(i); GUI.changed = true; EditorGUILayout.EndHorizontal(); break; }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Add a practise word"))
            {
                var free = words.FirstOrDefault(w => !_story.Practise.Contains(w));
                if (free != null) _story.Practise.Add(free);
                GUI.changed = true;
            }
            if (EditorGUI.EndChangeCheck()) Changed();
            EditorGUILayout.EndScrollView();
        }

        void NewStoryRow()
        {
            EditorGUILayout.BeginHorizontal();
            _newId = EditorGUILayout.TextField("New story file", _newId);
            if (Press("Create", _newId.Trim().Length > 0) && MayLeave()) NewStory();
            EditorGUILayout.EndHorizontal();
        }

        void Middle()
        {
            var room = GUILayoutUtility.GetAspectRect(StageWidth / StageHeight, GUILayout.ExpandWidth(true));
            DrawStage(room);
            EditorGUILayout.LabelField("Drag a picture to move it, its corner to resize it, and the star to hide it somewhere else.", EditorStyles.miniLabel);
            Timing();
            if (_problem != null) EditorGUILayout.HelpBox(_problem, MessageType.Error);
            foreach (var i in _issues.Take(5)) EditorGUILayout.HelpBox(i.Where + ": " + i.What, i.Kind == IssueKind.Error ? MessageType.Error : MessageType.Info);
        }

        void RightSide()
        {
            _right = EditorGUILayout.BeginScrollView(_right);
            EditorGUILayout.LabelField("Page " + (_page + 1), EditorStyles.boldLabel);
            var wrap = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("Somali");
            StoryEdit.SetText(Page, EditorGUILayout.TextArea(Page.Somali, wrap, GUILayout.Height(60)));
            EditorGUILayout.LabelField("English");
            Page.English = EditorGUILayout.TextArea(Page.English, wrap, GUILayout.Height(60)).Replace('\n', ' ');
            Page.Sky = Choose("Sky", Page.Sky, Skies);
            Page.Emotion = EditorGUILayout.TextField("Voice emotion", Page.Emotion);
            EditorGUILayout.LabelField("Recording", Page.Audio + ".wav");
            if (Page.Objects.Count > 0) Page.Star = Choose("Star on", Page.Star, Page.Objects.Select(o => o.Word.Id).Distinct().ToArray());
            if (EditorGUI.EndChangeCheck()) Changed();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pictures, from back to front", EditorStyles.boldLabel);
            for (var i = 0; i < Page.Objects.Count; i++)
                if (GUILayout.Toggle(i == _picked, Page.Objects[i].Word.Somali + " (" + Page.Objects[i].Word.English + ")", EditorStyles.miniButton)) _picked = i;
            var add = EditorGUILayout.Popup("Add a picture", -1, WordNames());
            if (add >= 0) { StoryEdit.AddObject(Page, _pack.Words[add]); _picked = Page.Objects.Count - 1; Changed(); }

            var p = Picked;
            if (p != null)
            {
                EditorGUILayout.Space();
                EditorGUI.BeginChangeCheck();
                var word = EditorGUILayout.Popup("Word", _pack.Words.IndexOf(p.Word), WordNames());
                StoryEdit.SetWord(Page, p, _pack.Words[word]);
                p.Art = Choose("Picture file", p.Art, _library.sprites.Select(s => s.name).ToArray());
                p.Flip = EditorGUILayout.Toggle("Look the other way", p.Flip);
                var at = EditorGUILayout.Vector2Field("Place", new Vector2(p.X, p.Y));
                var size = EditorGUILayout.Vector2Field("Size", new Vector2(p.Width, p.Height));
                if (EditorGUI.EndChangeCheck()) { StoryEdit.Place(p, at.x, at.y, size.x, size.y); Changed(); p = Picked; }
                EditorGUILayout.BeginHorizontal();
                if (Press("Back", _picked > 0)) Swap(_picked - 1);
                if (Press("Front", _picked < Page.Objects.Count - 1)) Swap(_picked + 1);
                if (GUILayout.Button("Remove")) { StoryEdit.RemoveObject(Page, p); _picked = -1; Changed(); }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        void Swap(int to)
        {
            var list = Page.Objects;
            (list[_picked], list[to]) = (list[to], list[_picked]);
            _picked = to;
            Changed();
        }

        void GoTo(int page)
        {
            _page = Mathf.Clamp(page, 0, _story.Pages.Count - 1);
            _picked = -1;
            StopTiming();
            GUIUtility.keyboardControl = 0; // or the text box would keep the old page's text
        }

        string[] WordNames() => _pack.Words.Select(w => w.Category + "/" + w.Somali + " (" + w.English + ")").ToArray();

        static bool Press(string text, bool allowed)
        {
            using (new EditorGUI.DisabledScope(!allowed)) return GUILayout.Button(text);
        }

        static string Choose(string label, string value, string[] all)
        {
            var i = EditorGUILayout.Popup(label, Array.IndexOf(all, value), all);
            return i >= 0 ? all[i] : value;
        }

        // ---------- the stage

        Texture2D Art(string name)
        {
            if (_art.TryGetValue(name, out var t) && t != null) return t;
            var sprite = _library.Sprite(name);
            return _art[name] = sprite == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(sprite));
        }

        void DrawStage(Rect room)
        {
            var k = room.width / StageWidth;
            Rect R(float x, float y, float w, float h) => new Rect(room.x + x * k, room.y + y * k, w * k, h * k);
            EditorGUI.DrawRect(room, SkyTints[Mathf.Max(0, Array.IndexOf(Skies, Page.Sky))]);
            EditorGUI.DrawRect(R(0, 440, StageWidth, 280), new Color(0, 0, 0, 0.18f));
            foreach (var o in Page.Objects)
            {
                var t = Art(o.Art);
                if (t == null) { EditorGUI.DrawRect(R(o.X, o.Y, o.Width, o.Height), Color.magenta); continue; }
                // keep the shape, like the app does
                var fit = Mathf.Min(o.Width / t.width, o.Height / t.height);
                float w = t.width * fit, h = t.height * fit;
                var r = R(o.X + (o.Width - w) / 2, o.Y + (o.Height - h) / 2, w, h);
                GUI.DrawTextureWithTexCoords(r, t, o.Flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), true);
            }
            var star = StarSpot();
            if (star.HasValue && Art("star") != null) GUI.DrawTexture(R(star.Value.x - 29, star.Value.y - 29, 58, 58), Art("star"));
            var p = Picked;
            if (p != null)
            {
                Frame(R(p.X, p.Y, p.Width, p.Height));
                EditorGUI.DrawRect(R(p.X + p.Width - 14, p.Y + p.Height - 14, 28, 28), Color.white);
            }
            EditorGUI.DrawRect(R(158, TextTop, 964, 150), new Color(1, 0.96f, 0.9f));
            var style = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true, fontSize = Mathf.Max(9, Mathf.RoundToInt(34 * k)) };
            style.normal.textColor = App.Palette.Ink;
            GUI.Label(R(276, TextTop + 14, 830, 130), Page.Somali, style);
            Pointer(room, k);
        }

        static void Frame(Rect r)
        {
            const float t = 2;
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, t), Color.white);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - t, r.width, t), Color.white);
            EditorGUI.DrawRect(new Rect(r.x, r.y, t, r.height), Color.white);
            EditorGUI.DrawRect(new Rect(r.xMax - t, r.y, t, r.height), Color.white);
        }

        /// <summary>The star sits on the first picture of its word, like in the app.</summary>
        PageObject StarHolder => Page.Star == null ? null : Page.Objects.Find(o => o.Word.Id == Page.Star);

        Vector2? StarSpot()
        {
            var o = StarHolder;
            if (o == null) return null;
            return new Vector2(o.X + o.Width * Page.StarX, o.Y + o.Height * Page.StarY);
        }

        void Pointer(Rect room, float k)
        {
            var e = Event.current;
            var id = GUIUtility.GetControlID(FocusType.Passive);
            var at = new Vector2((e.mousePosition.x - room.x) / k, (e.mousePosition.y - room.y) / k);
            var type = e.GetTypeForControl(id);
            if (type == EventType.MouseDown && e.button == 0 && room.Contains(e.mousePosition))
            {
                GUIUtility.keyboardControl = 0;
                _grip = Take(at);
                GUIUtility.hotControl = id;
                e.Use();
            }
            else if (type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                Drag(at);
                Repaint();
                e.Use();
            }
            else if (type == EventType.MouseUp && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                if (_grip != Grip.None) Changed(); // one undo step for the whole movement
                _grip = Grip.None;
                e.Use();
            }
        }

        Grip Take(Vector2 at)
        {
            var star = StarSpot();
            if (star.HasValue && (star.Value - at).magnitude < 30) return Grip.Star;
            var p = Picked;
            if (p != null && Mathf.Abs(at.x - p.X - p.Width) < 24 && Mathf.Abs(at.y - p.Y - p.Height) < 24) return Grip.Size;
            for (var i = Page.Objects.Count - 1; i >= 0; i--)
            {
                var o = Page.Objects[i];
                if (at.x < o.X || at.y < o.Y || at.x > o.X + o.Width || at.y > o.Y + o.Height) continue;
                _picked = i;
                _offset = at - new Vector2(o.X, o.Y);
                return Grip.Move;
            }
            _picked = -1;
            return Grip.None;
        }

        void Drag(Vector2 at)
        {
            var p = Picked;
            if (_grip == Grip.Star)
            {
                var o = StarHolder;
                Page.StarX = Mathf.Clamp01((at.x - o.X) / o.Width);
                Page.StarY = Mathf.Clamp01((at.y - o.Y) / o.Height);
            }
            else if (_grip == Grip.Move) StoryEdit.Place(p, at.x - _offset.x, at.y - _offset.y, p.Width, p.Height);
            else if (_grip == Grip.Size)
            {
                var size = Mathf.Max(at.x - p.X, (at.y - p.Y) * p.Width / p.Height);
                StoryEdit.Place(p, p.X, p.Y, size, size * p.Height / p.Width);
            }
        }

        // ---------- the time of each word

        void Timing()
        {
            EditorGUILayout.Space();
            var clip = _library.Clip(Page.Audio);
            if (clip == null)
            {
                EditorGUILayout.HelpBox("No recording yet. Put " + Page.Audio + ".wav in " + Folders.Root + "/Audio/Voice. Until then the pictures act by themselves.", MessageType.Info);
                return;
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Listen")) { StopTiming(); Preview.Play(clip); }
            if (GUILayout.Button("Set word times")) { _timer = new WordTimer(Page.Tokens.Length); Preview.Play(clip); GUIUtility.keyboardControl = 0; }
            if (Press("Mark word (space)", _timer != null && !_timer.Done)) MarkWord();
            if (GUILayout.Button("Stop")) StopTiming();
            if (Press("Clear times", Page.WordStarts != null)) { Page.WordStarts = null; Changed(); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(_timer != null ? "Press space at the moment each word starts. Next: " + Page.Tokens[Mathf.Min(_timer.Marked, Page.Tokens.Length - 1)]
                : Page.WordStarts != null ? "Every word has a time. Listen, and check that the right word is marked." : "This recording has no word times yet.");

            EditorGUILayout.BeginHorizontal();
            for (var i = 0; i < Page.Tokens.Length; i++)
            {
                var old = GUI.backgroundColor;
                if (i == (_timer != null ? _timer.Marked - 1 : _showWord)) GUI.backgroundColor = App.Palette.Gold;
                GUILayout.Label(Page.Tokens[i] + (Page.WordStarts != null ? "\n" + Page.WordStarts[i].ToString("0.00") : ""), EditorStyles.helpBox);
                GUI.backgroundColor = old;
            }
            EditorGUILayout.EndHorizontal();
        }

        void MarkWord()
        {
            if (!Preview.Playing) { StopTiming(); return; }
            _timer.Mark(Preview.Seconds);
            if (_timer.Done)
            {
                Page.WordStarts = _timer.Starts;
                _timer = null;
                Changed();
            }
            Repaint();
        }

        void StopTiming()
        {
            _timer = null;
            _showWord = -1;
            Preview.Stop();
        }

        void Tick()
        {
            if (_story == null || (_showWord < 0 && !Preview.Playing)) return;
            var clip = _library.Clip(Page.Audio);
            _showWord = Preview.Playing && clip != null ? ReadingTimes.For(Page, clip.length).WordAt(Preview.Seconds) : -1;
            Repaint();
        }

#pragma warning disable UAL0010, UAL0013 // Util never changes
        /// <summary>Plays a recording in the editor. Unity keeps these functions internal, so they are looked up by name.</summary>
        static class Preview
        {
            static readonly Type Util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

            static object Call(string name, params object[] args)
            {
                var m = Util?.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null) return m.Invoke(null, args);
                Debug.LogWarning("Sheeko: this Unity version cannot play sounds in the story editor (" + name + ").");
                return null;
            }

            public static void Play(AudioClip clip) { Stop(); Call("PlayPreviewClip", clip, 0, false); }
            public static void Stop() { Call("StopAllPreviewClips"); }
            public static bool Playing => Call("IsPreviewClipPlaying") is bool b && b;
            public static float Seconds => Call("GetPreviewClipPosition") is float f ? f : 0;
        }
    }
}
