// A tiny stand-in for the parts of Unity the app uses, so its screens can be played and drawn without the editor.
// It copies the documented behaviour: creation and destruction order, activity, anchors, raycasts and pointer events.
// It proves the app's own logic and layout. It does not replace testing in Unity and on a phone.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine.EventSystems;

namespace UnityEngine
{
    public class Object
    {
        internal bool Dead;
        public string name = "";
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || (Gone(a) && Gone(b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        static bool Gone(Object o) => o is null || o.Dead;
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static void Destroy(Object o) { if (o != null) World.Doomed.Add(o); }
        public static implicit operator bool(Object o) => o != null;
    }

    public class ScriptableObject : Object { }
    public class SerializeField : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        bool _on = true;
        public Transform transform { get; private set; }
        public GameObject(string n, params Type[] types)
        {
            name = n;
            if (!types.Contains(typeof(RectTransform))) Add(typeof(Transform));
            foreach (var t in types) Add(t);
        }
        public T AddComponent<T>() where T : Component => (T)Add(typeof(T));
        Component Add(Type t)
        {
            if (Dead) throw new Exception("AddComponent on a destroyed object");
            var c = (Component)Activator.CreateInstance(t);
            c.gameObject = this;
            c.name = name;
            if (c is Transform tr) transform = tr;
            if (c is UI.Graphic && GetComponent<CanvasRenderer>() == null) Add(typeof(CanvasRenderer));
            if (c is UI.Graphic && Parts.Any(p => p is UI.Graphic)) throw new Exception("Two graphics on " + name);
            Parts.Add(c);
            if (c is MonoBehaviour) World.Behaviours.Add((MonoBehaviour)c);
            World.BeforeAwake?.Invoke(c);
            World.Call(c, "Awake");
            return c;
        }
        public T GetComponent<T>() where T : Component => Parts.OfType<T>().FirstOrDefault(p => !p.Dead);
        public T[] GetComponents<T>() where T : Component => Parts.OfType<T>().Where(p => !p.Dead).ToArray();
        public bool activeSelf => _on;
        public bool activeInHierarchy { get { for (var t = transform; t is object; t = t.parent) if (!t.gameObject._on) return false; return true; } }
        public void SetActive(bool on)
        {
            if (Dead) throw new Exception("SetActive on a destroyed object: " + name);
            var before = activeInHierarchy;
            _on = on;
            if (before && !activeInHierarchy) foreach (var t in transform.All()) foreach (var p in t.gameObject.Parts.ToArray()) World.Call(p, "OnDisable");
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform { get { World.Alive(this); return gameObject.transform; } }
        public T GetComponent<T>() where T : Component { World.Alive(this); return gameObject.GetComponent<T>(); }
        public T[] GetComponents<T>() where T : Component { World.Alive(this); return gameObject.GetComponents<T>(); }
        public string tag;
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public class Transform : Component, System.Collections.IEnumerable
    {
        internal readonly List<Transform> Kids = new List<Transform>();
        internal Transform Parent;
        Vector3 _scale = Vector3.one;
        public Transform parent => Parent;
        public int childCount => Kids.Count;
        public Transform GetChild(int i) => Kids[i];
        public Vector3 localScale { get => _scale; set { World.Alive(this); World.Finite(value.x, value.y); _scale = value; } }
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform p, bool keep) { World.Alive(p); Parent?.Kids.Remove(this); Parent = p; p.Kids.Add(this); }
        public System.Collections.IEnumerator GetEnumerator() { for (var i = 0; i < Kids.Count; i++) yield return Kids[i]; }
        public void SetAsLastSibling() { SetSiblingIndex(int.MaxValue); }
        public int GetSiblingIndex() => Parent.Kids.IndexOf(this);
        public void SetSiblingIndex(int i) { World.Alive(this); var k = Parent.Kids; k.Remove(this); k.Insert(Math.Min(i, k.Count), this); }
        internal IEnumerable<Transform> All() { yield return this; foreach (var k in Kids.ToArray()) foreach (var t in k.All()) yield return t; }
    }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(.5f, .5f), anchorMax = new Vector2(.5f, .5f), pivot = new Vector2(.5f, .5f), sizeDelta = new Vector2(100, 100);
        Vector2 _at;
        public Vector2 anchoredPosition { get => _at; set { World.Alive(this); World.Finite(value.x, value.y); _at = value; } }
        // the rectangle in local space, from the pivot. All anchors here are points, so size is sizeDelta
        internal Rect Local => new Rect(-pivot.x * sizeDelta.x, -pivot.y * sizeDelta.y, sizeDelta.x, sizeDelta.y);
        internal Matrix ToWorld()
        {
            var up = Parent as RectTransform;
            if (up is null) return Matrix.Of(_at, localRotation.Degrees, localScale); // directly on the canvas, measured from its middle
            var r = up.Local;
            var origin = new Vector2(r.x + anchorMin.x * r.width, r.y + anchorMin.y * r.height) + _at;
            return up.ToWorld() * Matrix.Of(origin, localRotation.Degrees, localScale);
        }
    }

    public struct Matrix
    {
        public float a, b, c, d, x, y;
        public static readonly Matrix Identity = new Matrix { a = 1, d = 1 };
        public static Matrix Of(Vector2 at, float degrees, Vector3 s)
        {
            float r = degrees * Mathf.PI / 180, cos = Mathf.Cos(r), sin = Mathf.Sin(r);
            return new Matrix { a = cos * s.x, b = sin * s.x, c = -sin * s.y, d = cos * s.y, x = at.x, y = at.y };
        }
        public static Matrix operator *(Matrix p, Matrix q) => new Matrix { a = p.a * q.a + p.c * q.b, b = p.b * q.a + p.d * q.b, c = p.a * q.c + p.c * q.d, d = p.b * q.c + p.d * q.d, x = p.a * q.x + p.c * q.y + p.x, y = p.b * q.x + p.d * q.y + p.y };
        public bool Inverse(Vector2 w, out Vector2 l)
        {
            var det = a * d - b * c; l = default;
            if (Math.Abs(det) < 1e-9) return false;
            float dx = w.x - x, dy = w.y - y;
            l = new Vector2((d * dx - c * dy) / det, (a * dy - b * dx) / det);
            return true;
        }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 zero => default; }
    public struct Vector4 { public static Vector4 zero => default; public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion { public float Degrees; public static Quaternion identity => default; public static Quaternion Euler(float x, float y, float z) { World.Finite(z, 0); return new Quaternion { Degrees = z }; } }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public override bool Equals(object o) => o is Rect r && r == this;
        public override int GetHashCode() => 0;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static bool operator ==(Color p, Color q) => p.r == q.r && p.g == q.g && p.b == q.b && p.a == q.a;
        public static bool operator !=(Color p, Color q) => !(p == q);
        public override bool Equals(object o) => o is Color c && c == this;
        public override int GetHashCode() => 0;
        public static Color white => new Color(1, 1, 1, 1); public static Color black => new Color(0, 0, 0, 1);
        public static Color Lerp(Color p, Color q, float t) { t = Mathf.Clamp(t, 0, 1); return new Color(p.r + (q.r - p.r) * t, p.g + (q.g - p.g) * t, p.b + (q.b - p.b) * t, p.a + (q.a - p.a) * t); }
    }
    public struct Color32 { public byte r, g, b, a; public static implicit operator Color32(Color c) => new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255)); public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static int FloorToInt(float a) => (int)Math.Floor(a);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp(t, 0, 1);
        public static float Repeat(float t, float n) => Clamp(t - (float)Math.Floor(t / n) * n, 0, n);
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
    }
    public static class Random { internal static System.Random R = new System.Random(1); public static float value => (float)R.NextDouble(); }
    public static class Time { public static float deltaTime, time, unscaledTime, unscaledDeltaTime; }
    public static class Screen { public static int width = 1280, height = 720; public static Rect safeArea = new Rect(0, 0, 1280, 720); public static ScreenOrientation orientation; }
    public enum ScreenOrientation { AutoRotation }
    public static class Application { public static int targetFrameRate; public static string persistentDataPath, version = "1.0"; public static bool Quitting; public static void Quit() { Quitting = true; } }
    public static class Debug
    {
        public static readonly List<string> Problems = new List<string>();
        public static void LogError(object o) { Problems.Add("error: " + o); }
        public static void LogWarning(object o) { Problems.Add("warning: " + o); }
    }
    public enum KeyCode { Escape }
    public static class Input { public static bool Escape; public static bool GetKeyDown(KeyCode k) => Escape; }
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rt, Vector2 screen, Camera cam, out Vector2 local) => rt.ToWorld().Inverse(World.ToCanvas(screen), out local);
    }
    public class Camera : Behaviour { }

    public class Sprite : Object { }
    public class TextAsset : Object { public string text; }
    public class AudioClip : Object { public float length = 0.3f; }
    public static class AudioSettings { public static event Action<bool> OnAudioConfigurationChanged; public static void Change() => OnAudioConfigurationChanged?.Invoke(true); }
    public class AudioListener : Behaviour { public static float volume = 1; }
    public class AudioSource : Behaviour
    {
        public bool playOnAwake, loop; public float spatialBlend, volume; public AudioClip clip;
        float _from = -1;
        public void Play() { _from = Time.time; if (clip != null && !loop) World.Heard.Add(clip.name); }
        public void Stop() { _from = -1; }
        public void Pause() { _from = -1; }
        public bool isPlaying => _from >= 0 && clip != null && (loop || Time.time - _from < clip.length);
        public float time => isPlaying ? Time.time - _from : 0;
    }
    public class Font : Object
    {
        public Dictionary<int, float> Advance; public string Family;
        /// <summary>Height of one line for a font size of 1, from the font file.</summary>
        public float LineHeight;
        public string Wrap(string s, int size, float room)
        {
            var result = new System.Text.StringBuilder();
            var line = "";
            foreach (var word in s.Split(' '))
            {
                var longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Width(longer, size) > room) { result.Append(line).Append('\n'); line = word; }
                else line = longer;
            }
            return result.Append(line).ToString();
        }
        public float Width(string s, int size) { float best = 0; foreach (var line in s.Split('\n')) { float w = 0; foreach (var c in line) w += Advance.TryGetValue(c, out var a) ? a : throw new Exception("The font has no letter " + c); best = Math.Max(best, w); } return best * size; }
    }

    public class Canvas : Behaviour { public RenderMode renderMode; }
    public enum RenderMode { ScreenSpaceOverlay }
    public class CanvasRenderer : Component { public float Alpha = 1; public void SetAlpha(float a) { Alpha = a; } }
    public class CanvasGroup : Behaviour { public float alpha = 1; }
    public enum TextAnchor { UpperLeft, UpperCenter, MiddleLeft, MiddleCenter, MiddleRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Overflow }

    public static class World
    {
        internal static readonly List<Object> Doomed = new List<Object>();
        public static readonly List<MonoBehaviour> Behaviours = new List<MonoBehaviour>();
        public static readonly List<string> Heard = new List<string>();
        public static Transform CanvasRoot;
        /// <summary>Fills in what Unity would read from the scene file.</summary>
        public static Action<Component> BeforeAwake;
        static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();
        static readonly Dictionary<int, Finger> Fingers = new Dictionary<int, Finger>();

        sealed class Finger { public GameObject Pressed, Click, Drag; public PointerEventData E; public Vector2 From; public bool Dragging; }

        internal static void Alive(Object o) { if (o is null || o.Dead) throw new Exception("Used a destroyed object" + (o is null ? "" : ": " + o.name)); }
        internal static void Finite(float a, float b) { if (float.IsNaN(a + b) || float.IsInfinity(a + b)) throw new Exception("A position is not a number"); }

        internal static void Call(object o, string method)
        {
            var key = (o.GetType(), method);
            if (!Methods.TryGetValue(key, out var m)) Methods[key] = m = o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (m == null) return;
            try { m.Invoke(o, null); }
            catch (TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); }
        }

        public static void Frame(float dt)
        {
            Time.deltaTime = Time.unscaledDeltaTime = dt;
            Time.time += dt;
            Time.unscaledTime += dt;
            var first = Behaviours.ToArray();
            foreach (var step in new[] { "Update", "LateUpdate" })
                foreach (var b in first) if (!b.Dead && b.enabled && b.gameObject.activeInHierarchy) Call(b, step);
            foreach (var o in Doomed.ToArray())
            {
                if (o is GameObject g)
                {
                    if (g.Dead) continue;
                    g.transform.Parent?.Kids.Remove(g.transform);
                    foreach (var t in g.transform.All().ToArray()) { foreach (var p in t.gameObject.Parts) p.Dead = true; t.gameObject.Dead = true; }
                }
                else if (o is Component c) { c.Dead = true; c.gameObject.Parts.Remove(c); }
            }
            Doomed.Clear();
            Behaviours.RemoveAll(b => b.Dead);
        }

        // ---------- canvas: scaled like CanvasScaler with Expand

        public static float PerPixel => Math.Max(1280f / Screen.width, 720f / Screen.height);
        public static Vector2 ToCanvas(Vector2 screen) => new Vector2((screen.x - Screen.width / 2f) * PerPixel, (screen.y - Screen.height / 2f) * PerPixel);

        public static IEnumerable<(UI.Graphic g, float alpha)> Drawn()
        {
            IEnumerable<(UI.Graphic, float)> Walk(Transform t, float alpha)
            {
                if (!t.gameObject.activeSelf) yield break;
                var group = t.gameObject.GetComponent<CanvasGroup>();
                if (group != null) alpha *= group.alpha;
                var g = t.gameObject.Parts.OfType<UI.Graphic>().FirstOrDefault();
                if (g != null && g.enabled) yield return (g, alpha);
                foreach (var k in t.Kids) foreach (var x in Walk(k, alpha)) yield return x;
            }
            return Walk(CanvasRoot, 1);
        }

        public static GameObject Raycast(Vector2 screen)
        {
            var at = ToCanvas(screen);
            foreach (var (g, _) in Drawn().Reverse())
            {
                if (!g.raycastTarget || !g.rectTransform.ToWorld().Inverse(at, out var p)) continue;
                var r = g.rectTransform.Local; var pad = g.raycastPadding;
                if (p.x >= r.x + pad.x && p.y >= r.y + pad.y && p.x <= r.x + r.width - pad.z && p.y <= r.y + r.height - pad.w) return g.gameObject;
            }
            return null;
        }

        static GameObject Handler<T>(GameObject go) { for (var t = go?.transform; t is object; t = t.parent) if (t.gameObject.Parts.Any(p => p is T)) return t.gameObject; return null; }
        static void Send<T>(GameObject go, Action<T> f) { if (go is object && !go.Dead) foreach (var p in go.Parts.OfType<T>().ToArray()) f(p); }

        public static void Down(int id, Vector2 at)
        {
            var hit = Raycast(at);
            var e = new PointerEventData { pointerId = id, position = at };
            var down = Handler<IPointerDownHandler>(hit);
            var f = Fingers[id] = new Finger { Pressed = down, Click = Handler<IPointerClickHandler>(hit), Drag = Handler<IDragHandler>(hit), E = e, From = at };
            Send<IPointerDownHandler>(down, h => h.OnPointerDown(e));
            Send<IInitializePotentialDragHandler>(f.Drag, h => h.OnInitializePotentialDrag(e));
        }

        /// <summary>The app loses or gets back the screen, for example when a call comes in.</summary>
        public static void Focus(bool on)
        {
            foreach (var b in Behaviours.ToArray())
                if (!b.Dead) b.GetType().GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(b, new object[] { on });
        }

        public static void Move(int id, Vector2 at)
        {
            if (!Fingers.TryGetValue(id, out var f)) return;
            f.E.position = at;
            if (f.Drag is null || f.Drag.Dead) return;
            if (!f.Dragging)
            {
                if (f.E.useDragThreshold && (at - f.From).magnitude < 10) return;
                f.Dragging = true;
                // like Unity: a drag that belongs to another object ends the press
                if (!ReferenceEquals(f.Pressed, f.Drag)) { Send<IPointerUpHandler>(f.Pressed, h => h.OnPointerUp(f.E)); f.Pressed = f.Click = null; }
            }
            Send<IDragHandler>(f.Drag, h => h.OnDrag(f.E));
        }

        public static string Up(int id, Vector2 at)
        {
            if (!Fingers.TryGetValue(id, out var f)) return null;
            Fingers.Remove(id);
            var e = new PointerEventData { pointerId = id, position = at };
            Send<IPointerUpHandler>(f.Pressed, h => h.OnPointerUp(e));
            var over = Handler<IPointerClickHandler>(Raycast(at));
            if (over is null || !ReferenceEquals(over, f.Click)) return null;
            Send<IPointerClickHandler>(over, h => h.OnPointerClick(e));
            return over.name;
        }
    }
}

namespace UnityEngine.EventSystems
{
    public class PointerEventData { public int pointerId; public Vector2 position; public bool useDragThreshold = true; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); }
    public interface IInitializePotentialDragHandler { void OnInitializePotentialDrag(PointerEventData e); }
    public interface IDragHandler { void OnDrag(PointerEventData e); }
    public class EventSystem : Behaviour { }
    public class StandaloneInputModule : Behaviour { }
}

namespace UnityEngine.UI
{
    public class VertexHelper
    {
        int _verts;
        public int currentVertCount => _verts;
        public void Clear() { _verts = 0; }
        public void AddVert(Vector3 p, Color32 c, Vector4 uv) { World.Finite(p.x, p.y); if (++_verts > 65000) throw new Exception("Too many corners in one drawing"); }
        public void AddTriangle(int a, int b, int c) { if (Math.Max(a, Math.Max(b, c)) >= _verts || a < 0) throw new Exception("A triangle uses a corner that is not there"); }
    }
    public class GraphicRaycaster : Behaviour { }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ScaleWithScreenSize } public enum ScreenMatchMode { Expand } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public ScreenMatchMode screenMatchMode; }
    public abstract class Graphic : Behaviour
    {
        public Color color = Color.white; public bool raycastTarget = true; public Vector4 raycastPadding;
        public RectTransform rectTransform => (RectTransform)transform;
        public void SetVerticesDirty() { OnPopulateMesh(new VertexHelper()); }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
    }
    public class Image : Graphic { public enum Type { Simple, Sliced, Tiled } public Sprite sprite; public Type type; public bool preserveAspect; public float pixelsPerUnitMultiplier = 1; }
    public class Text : Graphic
    {
        public string text; public Font font; public int fontSize; public TextAnchor alignment; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public bool supportRichText; public float lineSpacing = 1;
        /// <summary>The lines as they are shown.</summary>
        public string Shown => horizontalOverflow == HorizontalWrapMode.Wrap ? font.Wrap(text, fontSize, rectTransform.sizeDelta.x) : text;
        public float preferredHeight => Shown.Split('\n').Length * font.LineHeight * fontSize;
        public float preferredWidth => font.Width(text, fontSize);
    }
}
