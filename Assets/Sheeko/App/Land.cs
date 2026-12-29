using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sheeko.App
{
    /// <summary>
    /// The landscape behind the screens: sky, stars, clouds and four rows of hills. It can scroll, with near hills
    /// moving faster, and change from day to dusk to night.
    /// </summary>
    public sealed class Land : MonoBehaviour
    {
        const float Tile = Stage.Width;
        // four tiles per row: every other one is mirrored, so the edges meet, and the row repeats without a jump
        const int Tiles = 4;
        const float Loop = Tile * Tiles;
        const float Overlap = 2;

        static readonly float[] Tops = { 330, 430, 500, 590 };
        static readonly float[] Speeds = { 50, 110, 190, 300 };
        static readonly Vector3[] Trees = { new Vector3(150, 330, 150), new Vector3(700, 356, 110), new Vector3(1080, 296, 190) };
        static readonly Vector3[] Stars =
        {
            new Vector3(56, 40, 18), new Vector3(210, 150, 12), new Vector3(340, 50, 14), new Vector3(470, 120, 20), new Vector3(400, 250, 12), new Vector3(700, 170, 14),
            new Vector3(1160, 130, 18), new Vector3(1220, 190, 12), new Vector3(1090, 230, 14), new Vector3(60, 260, 12), new Vector3(-90, 90, 16), new Vector3(1380, 110, 16)
        };

        sealed class Row
        {
            public float Speed;
            public readonly RectTransform[] Nodes = new RectTransform[Tiles];
            public readonly Image[] Hills = new Image[Tiles];
        }

        readonly Row[] _rows = new Row[4];
        readonly List<Image> _trees = new List<Image>(), _mounds = new List<Image>(), _tufts = new List<Image>();
        Image _sky, _nextSky, _below;
        CanvasGroup _stars, _clouds;
        SkyColours _colours;
        Motion _motion;
        Motion.Job _skyJob;
        float _offset, _speed, _wanted;

        /// <summary>How far the ground itself has moved, for things that stand on it.</summary>
        public float GroundSpeed => Speeds[3] * _speed;

        public static Land Create(Transform parent, Motion motion, string sky)
        {
            var land = Ui.Node(parent, "Land", 0, 0, Stage.Width, Stage.Height).gameObject.AddComponent<Land>();
            land._motion = motion;
            land.Build(SkyColours.Named(sky));
            return land;
        }

        void Build(SkyColours colours)
        {
            // its own canvas, so moving hills do not rebuild the rest of the screen
            gameObject.AddComponent<Canvas>();
            var t = transform;
            _sky = Ui.Picture(t, "sky_" + colours.Name, -900, -500, 3080, 1220);
            _nextSky = Ui.Picture(t, "sky_" + colours.Name, -900, -500, 3080, 1220, Palette.Fade(Color.white, 0));
            _nextSky.enabled = false;

            _stars = Ui.Node(t, "Stars", 0, 0, Stage.Width, Stage.Height).gameObject.AddComponent<CanvasGroup>();
            for (var i = 0; i < Stars.Length; i++) Idle.Add(Ui.Picture(_stars.transform, "star", Stars[i].x, Stars[i].y, Stars[i].z, Stars[i].z), Idle.Kind.Twinkle, 2.4f + i % 4 * 0.5f, i);
            _clouds = Ui.Node(t, "Clouds", 0, 0, Stage.Width, Stage.Height).gameObject.AddComponent<CanvasGroup>();
            Idle.Add(Ui.Picture(_clouds.transform, "cloud", 250, 90, 170, 99, Palette.Fade(Color.white, 0.55f)), Idle.Kind.Wander, 38);
            Idle.Add(Ui.Picture(_clouds.transform, "cloud", 800, 160, 130, 76, Palette.Fade(Color.white, 0.55f)), Idle.Kind.Wander, 31, 2);
            Idle.Add(Ui.Picture(_clouds.transform, "cloud", 1090, 60, 140, 82, Palette.Fade(Color.white, 0.55f)), Idle.Kind.Wander, 35, 4);

            for (var r = 0; r < 4; r++)
            {
                _rows[r] = new Row { Speed = Speeds[r] };
                var band = Stage.Height - Tops[r];
                for (var k = 0; k < Tiles; k++)
                {
                    var node = Ui.Node(t, "Hill " + (r + 1), 0, Tops[r], Tile, band);
                    _rows[r].Nodes[k] = node;
                    var hill = Ui.Picture(node, "hill_" + (r + 1), -Overlap / 2, 0, Tile + Overlap, band);
                    if (k % 2 == 1) hill.rectTransform.localScale = new Vector3(-1, 1, 1);
                    _rows[r].Hills[k] = hill;
                    if (r == 1)
                    {
                        foreach (var tree in Trees) _trees.Add(Ui.Picture(node, "tree_" + colours.Name, tree.x, tree.y - Tops[r], tree.z, tree.z));
                        _mounds.Add(Ui.Picture(node, "mound", 440, 440 - Tops[r], 74, 48));
                    }
                    if (r == 3)
                    {
                        _tufts.Add(Ui.Picture(node, "tuft", 80, 606 - Tops[r], 36, 44));
                        _tufts.Add(Ui.Picture(node, "tuft", 1010, 606 - Tops[r], 34, 40));
                    }
                }
            }
            _below = Ui.Picture(t, "circle", -900, Stage.Height - 1, 3080, 520);
            _below.sprite = null;
            _colours = colours;
            Paint(colours, colours, 1);
            Place();
        }

        /// <summary>0 stands still, 1 is a galloping camel. The land speeds up and slows down softly.</summary>
        public void Scroll(float speed) { _wanted = speed; }

        public void ChangeSky(string name, float seconds)
        {
            if (_colours.Name == name) return;
            if (_skyJob != null && !_skyJob.Stopped)
            {
                // the last change is still running: finish it at once
                _skyJob.Stop();
                _sky.sprite = _nextSky.sprite;
            }
            var from = _colours;
            var to = SkyColours.Named(name);
            _colours = to;
            _nextSky.sprite = App.Current.Assets.Sprite("sky_" + name);
            _nextSky.color = Palette.Fade(Color.white, 0); // it may still be there from the last change, and would flash
            _nextSky.enabled = true;
            var swapped = false;
            _skyJob = _motion.Play(seconds, t =>
            {
                if (t > 0.5f && !swapped)
                {
                    swapped = true;
                    var tree = App.Current.Assets.Sprite("tree_" + name);
                    foreach (var i in _trees) i.sprite = tree;
                }
                _nextSky.color = Palette.Fade(Color.white, t);
                Paint(from, to, t);
            }, Ease.InOut, 0, () =>
            {
                _sky.sprite = _nextSky.sprite;
                _nextSky.enabled = false;
            });
        }

        void Paint(SkyColours a, SkyColours b, float t)
        {
            Tint(_rows[0].Hills, Color.Lerp(a.Far, b.Far, t));
            Tint(_rows[1].Hills, Color.Lerp(a.Mid, b.Mid, t));
            Tint(_rows[2].Hills, Color.Lerp(a.Near, b.Near, t));
            var ground = Color.Lerp(a.Ground, b.Ground, t);
            Tint(_rows[3].Hills, ground);
            _below.color = ground;
            var bush = Color.Lerp(a.Bush, b.Bush, t);
            for (var i = 0; i < _mounds.Count; i++) _mounds[i].color = bush;
            var tuft = Color.Lerp(a.Tuft, b.Tuft, t);
            for (var i = 0; i < _tufts.Count; i++) _tufts[i].color = tuft;
            _stars.alpha = Mathf.Lerp(a.Stars ? 1 : 0, b.Stars ? 1 : 0, t);
            _clouds.alpha = Mathf.Lerp(a.Clouds ? 1 : 0, b.Clouds ? 1 : 0, t);
        }

        static void Tint(Image[] images, Color c) { for (var i = 0; i < images.Length; i++) images[i].color = c; }

        void Update()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            _speed = Mathf.MoveTowards(_speed, _wanted, dt * 2.2f);
            if (_speed <= 0) return;
            _offset += _speed * dt;
            Place();
        }

        void Place()
        {
            for (var r = 0; r < _rows.Length; r++)
            {
                var row = _rows[r];
                for (var k = 0; k < Tiles; k++)
                {
                    // the row starts at least one tile left of the stage, because wide phones show past its edges
                    var x = Mathf.Repeat((k + 2) * Tile - _offset * row.Speed, Loop) - 2 * Tile;
                    row.Nodes[k].anchoredPosition = new Vector2(x + Tile / 2, row.Nodes[k].anchoredPosition.y);
                }
            }
        }
    }
}
