using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// The drawing itself (docs/429-Face-Workshop.md): one 512 x 512 see-through picture kept in plain memory, row 0 at the
    /// bottom as in a texture. No Unity objects, so the tests run it as it is.
    /// - A stroke is Begin, Add (as often as the pen moves), End. Each piece is a round-ended bar as wide as the brush, so a
    ///   fast hand leaves no gaps, and a stroke that crosses itself (or its own mirror image) is never darker there.
    /// - Every stroke, clear, sticker or photo is one step of undo: only the 64 x 64 tiles it touched are kept, at most Steps.
    /// - A sticker or photo is placed first (Place, as often as it moves), then kept (Keep) or taken off again (Drop).
    /// Empty pixels are white with alpha 0, so the edge of light ink never gets a dark rim on the snow.
    /// </summary>
    public sealed class FaceCanvas
    {
        public const int Size = 512;
        /// <summary>This many pixels round the outside always stay empty (so nothing is smeared outwards from the edge).</summary>
        public const int Edge = 2;
        private const int Tile = 64;
        private const int Across = Size / Tile;
        private static readonly Color32 Empty = new(255, 255, 255, 0);

        private sealed class Step
        {
            public readonly List<int> tiles = new();
            public readonly List<Color32[]> pixels = new();
        }

        /// <summary>The picture (row 0 at the bottom). Change it only through this class.</summary>
        public Color32[] Pixels { get; } = new Color32[Size * Size];
        /// <summary>Goes up with every change to the picture.</summary>
        public int Revision { get; private set; }
        public int Steps { get; }
        public bool CanUndo => done.Count > 0 && now == null;
        public bool CanRedo => undone.Count > 0 && now == null;
        public int UndoCount => done.Count;
        /// <summary>A stroke is being drawn.</summary>
        public bool Drawing { get; private set; }
        /// <summary>A sticker or photo is on it that isn't kept yet.</summary>
        public bool Placing { get; private set; }

        private readonly List<Step> done = new(), undone = new();
        private readonly Stack<Color32[]> spare = new();
        private readonly byte[] cover = new byte[Size * Size];
        private readonly int[] slot = new int[Across * Across];
        private Step now;
        private bool changed;
        private Color32 ink;
        private float radius;
        private bool erase, mirror;
        private Vector2 last;

        public FaceCanvas(int steps = 12)
        {
            Steps = Mathf.Max(1, steps);
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = Empty;
            for (int i = 0; i < slot.Length; i++) slot[i] = -1;
        }

        // ------------------------------------------------------------------------------------------------ strokes

        /// <summary>Starts a stroke with a dot at this point (pixels from the lower left corner).</summary>
        public void Begin(Vector2 at, Color32 colour, float diameter, bool erasing, bool mirrored)
        {
            if (Drawing) End();
            if (Placing) Drop();
            Open();
            Drawing = true;
            ink = new Color32(colour.r, colour.g, colour.b, 255);
            radius = Mathf.Max(0.5f, diameter * 0.5f);
            erase = erasing;
            mirror = mirrored;
            last = at;
            Bar(at, at);
        }

        /// <summary>The pen went on to here.</summary>
        public void Add(Vector2 to)
        {
            if (!Drawing || (to - last).sqrMagnitude < 0.04f) return;
            Bar(last, to);
            last = to;
        }

        /// <summary>The pen is up. True if the stroke changed anything (then it's one step of undo).</summary>
        public bool End()
        {
            if (!Drawing) return false;
            Drawing = false;
            foreach (int t in now.tiles)
            {
                int row = t / Across * Tile, col = t % Across * Tile;
                for (int y = 0; y < Tile; y++) Array.Clear(cover, (row + y) * Size + col, Tile);
            }
            return Close();
        }

        private void Bar(Vector2 a, Vector2 b)
        {
            OneBar(a, b);
            // (Pixel x and Size - 1 - x are each other's mirror: their middles are at x + 0.5.)
            if (mirror) OneBar(new Vector2(Size - a.x, a.y), new Vector2(Size - b.x, b.y));
        }

        private void OneBar(Vector2 a, Vector2 b)
        {
            float r = radius + 0.5f;
            int x0 = Mathf.Max(Edge, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r)), x1 = Mathf.Min(Size - 1 - Edge, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r));
            int y0 = Mathf.Max(Edge, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r)), y1 = Mathf.Min(Size - 1 - Edge, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r));
            if (x0 > x1 || y0 > y1) return;
            float dx = b.x - a.x, dy = b.y - a.y, length = dx * dx + dy * dy, per = length > 0f ? 1f / length : 0f;
            for (int ty = y0 / Tile; ty <= y1 / Tile; ty++)
                for (int tx = x0 / Tile; tx <= x1 / Tile; tx++)
                {
                    Color32[] was = null;
                    int left = tx * Tile, low = ty * Tile;
                    int xa = Mathf.Max(x0, left), xb = Mathf.Min(x1, left + Tile - 1), ya = Mathf.Max(y0, low), yb = Mathf.Min(y1, low + Tile - 1);
                    for (int y = ya; y <= yb; y++)
                    {
                        float py = y + 0.5f - a.y;
                        for (int x = xa; x <= xb; x++)
                        {
                            float px = x + 0.5f - a.x;
                            float along = (px * dx + py * dy) * per;
                            along = along < 0f ? 0f : along > 1f ? 1f : along;
                            float ox = px - along * dx, oy = py - along * dy, d = ox * ox + oy * oy;
                            if (d >= r * r) continue;
                            float share = r - Mathf.Sqrt(d);
                            byte c = share >= 1f ? (byte)255 : (byte)(share * 255f);
                            int i = y * Size + x;
                            if (c <= cover[i]) continue;
                            cover[i] = c;
                            was ??= Touch(ty * Across + tx);
                            Put(i, erase ? Fade(was[(y - low) * Tile + x - left], c) : Over(was[(y - low) * Tile + x - left], ink, c));
                        }
                    }
                }
        }

        private void Put(int i, Color32 c)
        {
            var p = Pixels[i];
            if (p.r == c.r && p.g == c.g && p.b == c.b && p.a == c.a) return;
            Pixels[i] = c;
            changed = true;
            Revision++;
        }

        private static Color32 Fade(Color32 under, int share)
        {
            int a = under.a * (255 - share) / 255;
            return a == 0 ? Empty : new Color32(under.r, under.g, under.b, (byte)a);
        }

        /// <summary>Ink over what was there, Share of 255 of it. Plain (not multiplied) alpha.</summary>
        private static Color32 Over(Color32 under, Color32 top, int share)
        {
            int ta = top.a * share / 255;
            if (ta >= 255) return top;
            if (ta <= 0) return under;
            int ua = under.a * (255 - ta) / 255, a = ta + ua;
            if (ua == 0) return new Color32(top.r, top.g, top.b, (byte)a);
            return new Color32((byte)((top.r * ta + under.r * ua) / a), (byte)((top.g * ta + under.g * ua) / a), (byte)((top.b * ta + under.b * ua) / a), (byte)a);
        }

        // ------------------------------------------------------------------------------------------------ undo

        private void Open()
        {
            now = new Step();
            changed = false;
        }

        // This tile as it was before the step (kept the first time it's touched).
        private Color32[] Touch(int t)
        {
            if (slot[t] >= 0) return now.pixels[slot[t]];
            var keep = spare.Count > 0 ? spare.Pop() : new Color32[Tile * Tile];
            int row = t / Across * Tile, col = t % Across * Tile;
            for (int y = 0; y < Tile; y++) Array.Copy(Pixels, (row + y) * Size + col, keep, y * Tile, Tile);
            slot[t] = now.tiles.Count;
            now.tiles.Add(t);
            now.pixels.Add(keep);
            return keep;
        }

        private bool Close()
        {
            foreach (int t in now.tiles) slot[t] = -1;
            bool keep = changed;
            if (keep)
            {
                Forget(undone);
                done.Add(now);
                if (done.Count > Steps)
                {
                    Recycle(done[0]);
                    done.RemoveAt(0);
                }
            }
            else Recycle(now);
            now = null;
            return keep;
        }

        private void Recycle(Step s)
        {
            foreach (var p in s.pixels)
                if (spare.Count < 128) spare.Push(p);
            s.pixels.Clear();
            s.tiles.Clear();
        }

        private void Forget(List<Step> steps)
        {
            foreach (var s in steps) Recycle(s);
            steps.Clear();
        }

        public bool Undo() => Swap(done, undone);
        public bool Redo() => Swap(undone, done);

        // Changes places with what a step kept: the same step then goes the other way.
        private bool Swap(List<Step> from, List<Step> to)
        {
            if (now != null || from.Count == 0) return false;
            var s = from[^1];
            from.RemoveAt(from.Count - 1);
            for (int n = 0; n < s.tiles.Count; n++)
            {
                int row = s.tiles[n] / Across * Tile, col = s.tiles[n] % Across * Tile;
                var keep = s.pixels[n];
                for (int y = 0; y < Tile; y++)
                    for (int x = 0; x < Tile; x++)
                    {
                        int i = (row + y) * Size + col + x, k = y * Tile + x;
                        (Pixels[i], keep[k]) = (keep[k], Pixels[i]);
                    }
            }
            to.Add(s);
            Revision++;
            return true;
        }

        /// <summary>Everything off; one step of undo. False when it was empty already.</summary>
        public bool Clear()
        {
            if (Drawing) End();
            if (Placing) Drop();
            Open();
            for (int t = 0; t < slot.Length; t++)
            {
                int row = t / Across * Tile, col = t % Across * Tile;
                bool any = false;
                for (int y = 0; y < Tile && !any; y++)
                    for (int x = 0; x < Tile; x++)
                        if (Pixels[(row + y) * Size + col + x].a != 0) { any = true; break; }
                if (!any) continue;
                Touch(t);
                for (int y = 0; y < Tile; y++)
                    for (int x = 0; x < Tile; x++) Pixels[(row + y) * Size + col + x] = Empty;
                changed = true;
            }
            if (changed) Revision++;
            return Close();
        }

        public bool IsEmpty
        {
            get
            {
                foreach (var p in Pixels) if (p.a != 0) return false;
                return true;
            }
        }

        /// <summary>Another picture (null = an empty one): the undo steps go.</summary>
        public void Load(Color32[] picture)
        {
            if (Drawing) End();
            if (Placing) Drop();
            Forget(done);
            Forget(undone);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    bool edge = x < Edge || y < Edge || x >= Size - Edge || y >= Size - Edge;
                    Pixels[i] = picture == null || edge || picture[i].a == 0 ? Empty : picture[i];
                }
            Revision++;
        }

        // ------------------------------------------------------------------------------------------------ stickers and photos

        /// <summary>
        /// Puts a picture on it for now, in place of where it was a moment ago: nothing is kept yet. Spots: where its middle
        /// goes (one, or two for a pair), Width in pixels, Turn in degrees to the left.
        /// </summary>
        public void Place(FaceStamp stamp)
        {
            if (Drawing) End();
            if (!Placing)
            {
                Open();
                Placing = true;
            }
            else PutBack();
            Stamp(stamp, stamp.at, false);
            if (stamp.pair) Stamp(stamp, stamp.at, true);
            Revision++;
        }

        /// <summary>The sticker stays: one step of undo. False when it left no mark.</summary>
        public bool Keep()
        {
            if (!Placing) return false;
            Placing = false;
            return Close();
        }

        /// <summary>The sticker goes again, as if it had never been there.</summary>
        public void Drop()
        {
            if (!Placing) return;
            PutBack();
            Placing = false;
            changed = false;
            Close();
            Revision++;
        }

        private void PutBack()
        {
            for (int n = 0; n < now.tiles.Count; n++)
            {
                int row = now.tiles[n] / Across * Tile, col = now.tiles[n] % Across * Tile;
                for (int y = 0; y < Tile; y++) Array.Copy(now.pixels[n], y * Tile, Pixels, (row + y) * Size + col, Tile);
            }
            changed = false;
        }

        // Second: the other one of a pair, a mirror image across the pair's own middle line.
        private void Stamp(FaceStamp s, Vector2 middle, bool second)
        {
            var picture = s.picture;
            if (picture == null || s.width < 1f) return;
            float turn = s.turn * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            float w = s.width, h = s.width * picture.Height / picture.Width;
            float apart = s.pair ? s.apart * 0.5f * (second ? 1f : -1f) : 0f;
            middle += new Vector2(cos, sin) * apart;
            bool flip = s.flip != second;
            float ex = (Mathf.Abs(cos) * w + Mathf.Abs(sin) * h) * 0.5f + 1f, ey = (Mathf.Abs(sin) * w + Mathf.Abs(cos) * h) * 0.5f + 1f;
            int x0 = Mathf.Max(Edge, Mathf.FloorToInt(middle.x - ex)), x1 = Mathf.Min(Size - 1 - Edge, Mathf.CeilToInt(middle.x + ex));
            int y0 = Mathf.Max(Edge, Mathf.FloorToInt(middle.y - ey)), y1 = Mathf.Min(Size - 1 - Edge, Mathf.CeilToInt(middle.y + ey));
            if (x0 > x1 || y0 > y1) return;
            var level = picture.For(w);
            for (int ty = y0 / Tile; ty <= y1 / Tile; ty++)
                for (int tx = x0 / Tile; tx <= x1 / Tile; tx++)
                {
                    Touch(ty * Across + tx);
                    int left = tx * Tile, low = ty * Tile;
                    for (int y = Mathf.Max(y0, low); y <= Mathf.Min(y1, low + Tile - 1); y++)
                        for (int x = Mathf.Max(x0, left); x <= Mathf.Min(x1, left + Tile - 1); x++)
                        {
                            float px = x + 0.5f - middle.x, py = y + 0.5f - middle.y;
                            float u = (px * cos + py * sin) / w + 0.5f, v = (py * cos - px * sin) / h + 0.5f;
                            if (u <= 0f || u >= 1f || v <= 0f || v >= 1f) continue;
                            var c = level.At(flip ? 1f - u : u, v);
                            if (c.a == 0) continue;
                            int share = 255;
                            if (s.oval)
                            {
                                // A soft oval in the middle of the face: outside it nothing shows.
                                float ox = (x + 0.5f - Size * 0.5f) / (Size * 0.36f), oy = (y + 0.5f - Size * 0.5f) / (Size * 0.42f);
                                share = (int)(Mathf.Clamp01((1.06f - Mathf.Sqrt(ox * ox + oy * oy)) / 0.12f) * 255f);
                                if (share == 0) continue;
                            }
                            int i = y * Size + x;
                            var to = Over(Pixels[i], c, share);
                            if (to.r == Pixels[i].r && to.g == Pixels[i].g && to.b == Pixels[i].b && to.a == Pixels[i].a) continue;
                            Pixels[i] = to;
                            changed = true;
                        }
                }
        }
    }

    /// <summary>How a sticker or a photo sits on the drawing.</summary>
    [Serializable]
    public struct FaceStamp
    {
        public FacePicture picture;
        /// <summary>Its middle, in pixels from the lower left corner.</summary>
        public Vector2 at;
        /// <summary>How wide it is, in pixels.</summary>
        public float width;
        /// <summary>Turned to the left by this, in degrees.</summary>
        public float turn;
        public bool flip;
        /// <summary>Two of them, the second a mirror image, Apart from each other (eyes).</summary>
        public bool pair;
        public float apart;
        /// <summary>Cut to a soft oval in the middle of the face (photos).</summary>
        public bool oval;
    }

    /// <summary>A small picture in plain memory with half-size copies, for stickers and photos.</summary>
    public sealed class FacePicture
    {
        public int Width { get; }
        public int Height { get; }
        public Color32[] Pixels { get; }
        private FacePicture half;

        public FacePicture(int width, int height, Color32[] pixels)
        {
            if (width < 1 || height < 1 || pixels == null || pixels.Length != width * height) throw new ArgumentException("not a picture");
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        /// <summary>The copy to sample when it's drawn this many pixels wide.</summary>
        public FacePicture For(float drawn)
        {
            var p = this;
            while (p.Width >= drawn * 2f && p.Width > 2 && p.Height > 2) p = p.Half();
            return p;
        }

        /// <summary>Half as wide and high, seen-through pixels not counted in its colours.</summary>
        public FacePicture Half()
        {
            if (half != null) return half;
            int w = Mathf.Max(1, Width / 2), h = Mathf.Max(1, Height / 2);
            var to = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var c = Pixels[Mathf.Min(y * 2 + k / 2, Height - 1) * Width + Mathf.Min(x * 2 + k % 2, Width - 1)];
                        r += c.r * c.a;
                        g += c.g * c.a;
                        b += c.b * c.a;
                        a += c.a;
                    }
                    to[y * w + x] = a == 0 ? new Color32(255, 255, 255, 0) : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / 4));
                }
            return half = new FacePicture(w, h, to);
        }

        /// <summary>The colour at u, v (0 to 1), blended between its pixels.</summary>
        public Color32 At(float u, float v)
        {
            float x = u * Width - 0.5f, y = v * Height - 0.5f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            int fx = (int)((x - x0) * 256f), fy = (int)((y - y0) * 256f);
            int xa = x0 < 0 ? 0 : x0, xb = x0 + 1 >= Width ? Width - 1 : x0 + 1, ya = y0 < 0 ? 0 : y0, yb = y0 + 1 >= Height ? Height - 1 : y0 + 1;
            var p = Pixels[ya * Width + xa];
            var q = Pixels[ya * Width + xb];
            var s = Pixels[yb * Width + xa];
            var t = Pixels[yb * Width + xb];
            int wp = (256 - fx) * (256 - fy) / 256 * p.a, wq = fx * (256 - fy) / 256 * q.a, ws = (256 - fx) * fy / 256 * s.a, wt = fx * fy / 256 * t.a;
            int a = wp + wq + ws + wt;
            if (a < 256) return new Color32(255, 255, 255, 0);
            return new Color32((byte)((p.r * wp + q.r * wq + s.r * ws + t.r * wt) / a), (byte)((p.g * wp + q.g * wq + s.g * ws + t.g * wt) / a),
                (byte)((p.b * wp + q.b * wq + s.b * ws + t.b * wt) / a), (byte)Mathf.Min(255, a / 255));
        }

        /// <summary>
        /// Without the near-white around it: from the edges inwards only, so white eyes and teeth inside the face stay. Its
        /// own copy; this one isn't changed.
        /// </summary>
        public FacePicture WithoutWhiteBackground(int near = 232)
        {
            var to = (Color32[])Pixels.Clone();
            var seen = new bool[to.Length];
            var next = new Queue<int>();
            void Look(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                int i = y * Width + x;
                if (seen[i]) return;
                var c = to[i];
                if (c.a > 0 && (c.r < near || c.g < near || c.b < near)) return;
                seen[i] = true;
                to[i] = new Color32(255, 255, 255, 0);
                next.Enqueue(i);
            }
            for (int x = 0; x < Width; x++) { Look(x, 0); Look(x, Height - 1); }
            for (int y = 0; y < Height; y++) { Look(0, y); Look(Width - 1, y); }
            while (next.Count > 0)
            {
                int i = next.Dequeue(), x = i % Width, y = i / Width;
                Look(x - 1, y);
                Look(x + 1, y);
                Look(x, y - 1);
                Look(x, y + 1);
            }
            return new FacePicture(Width, Height, to);
        }

        /// <summary>Halved until neither side is longer than Most.</summary>
        public FacePicture NoBiggerThan(int most)
        {
            var p = this;
            while (p.Width > most || p.Height > most) p = p.Half();
            return p;
        }
    }
}
