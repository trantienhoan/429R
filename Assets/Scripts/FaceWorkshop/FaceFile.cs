using System;
using System.IO;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// Reads picture files with care: what a file says about itself (kind, size, which way up) is read from its first bytes
    /// before anything is unpacked, so a broken or huge one is refused at once with words the player can read.
    /// </summary>
    public static class FaceFile
    {
        public enum Kind { Unknown, Png, Jpg }

        public struct Info
        {
            public Kind kind;
            public int width, height;
            /// <summary>How a camera held it (the EXIF number 1 to 8; 1 = upright).</summary>
            public int turn;
        }

        private static readonly byte[] PngStart = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        /// <summary>One of our own drawings: a png of exactly our size.</summary>
        public static bool IsFace(string path)
        {
            try
            {
                using var file = File.OpenRead(path);
                var head = new byte[Mathf.Min(64, (int)Mathf.Min(file.Length, 64))];
                int n = file.Read(head, 0, head.Length);
                return n >= 33 && file.Length > 60 && Look(head, out var info) && info.kind == Kind.Png && info.width == FaceCanvas.Size && info.height == FaceCanvas.Size;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>What the file is, from its bytes alone (never from its name).</summary>
        public static bool Look(byte[] b, out Info info)
        {
            info = new Info { turn = 1 };
            if (b == null || b.Length < 24) return false;
            bool png = true;
            for (int i = 0; i < PngStart.Length; i++) png &= b[i] == PngStart[i];
            if (png)
            {
                if (b[12] != 'I' || b[13] != 'H' || b[14] != 'D' || b[15] != 'R') return false;
                info.kind = Kind.Png;
                info.width = Big(b, 16, 4);
                info.height = Big(b, 20, 4);
                return info.width > 0 && info.height > 0;
            }
            if (b[0] != 0xFF || b[1] != 0xD8) return false;
            info.kind = Kind.Jpg;
            int at = 2;
            while (at + 4 <= b.Length)
            {
                if (b[at] != 0xFF) return false;
                int mark = b[at + 1];
                if (mark == 0xFF) { at++; continue; }
                if (mark is 0x01 or >= 0xD0 and <= 0xD8) { at += 2; continue; }
                if (mark is 0xD9 or 0xDA) return false;   // (the picture starts and it never said its size)
                int length = Big(b, at + 2, 2);
                if (length < 2 || at + 2 + length > b.Length) return false;
                if (mark == 0xE1) info.turn = Turn(b, at + 4, length - 2, info.turn);
                if (mark is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
                {
                    if (length < 7) return false;
                    info.height = Big(b, at + 5, 2);
                    info.width = Big(b, at + 7, 2);
                    return info.width > 0 && info.height > 0;
                }
                at += 2 + length;
            }
            return false;
        }

        private static int Big(byte[] b, int at, int count)
        {
            int v = 0;
            for (int i = 0; i < count; i++) v = v << 8 | b[at + i];
            return v;
        }

        // The EXIF block's Orientation.
        private static int Turn(byte[] b, int at, int length, int was)
        {
            if (length < 14 || b[at] != 'E' || b[at + 1] != 'x' || b[at + 2] != 'i' || b[at + 3] != 'f') return was;
            int start = at + 6, end = at + length;
            bool little = b[start] == 'I';
            int Num(int p, int n)
            {
                if (p < start || p + n > end) return -1;
                int v = 0;
                for (int i = 0; i < n; i++) v |= b[p + i] << 8 * (little ? i : n - 1 - i);
                return v;
            }
            int list = Num(start + 4, 4);
            if (list < 8 || list > length) return was;
            int count = Num(start + list, 2);
            for (int i = 0; i < count && i < 64; i++)
            {
                int entry = start + list + 2 + i * 12;
                if (Num(entry, 2) != 0x0112) continue;
                int v = Num(entry + 8, 2);
                return v is >= 1 and <= 8 ? v : was;
            }
            return was;
        }

        /// <summary>
        /// A player's own picture, unpacked and stood upright. Null with Why when it can't be used. Biggest: the longest side
        /// kept (it's halved until it fits); the full-size copy is gone when this returns.
        /// </summary>
        public static FacePicture Open(string path, long mostBytes, int mostSide, long mostPixels, int biggest, out string why)
        {
            why = null;
            byte[] bytes;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists) { why = "the file is gone"; return null; }
                if ((file.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0) { why = "a link, not a picture"; return null; }
                if (file.Length > mostBytes) { why = $"too big a file ({file.Length / 1048576f:F1} MB; at most {mostBytes / 1048576f:F0} MB)"; return null; }
                bytes = File.ReadAllBytes(path);
            }
            catch (Exception e)
            {
                why = e is UnauthorizedAccessException ? "no permission to read it" : "it can't be read";
                return null;
            }
            if (!Look(bytes, out var info)) { why = "not a PNG or JPG picture, or it's broken"; return null; }
            if (info.width > mostSide || info.height > mostSide || (long)info.width * info.height > mostPixels)
            {
                why = $"too many pixels ({info.width} x {info.height}; at most {mostPixels / 1000000f:F1} million)";
                return null;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (!texture.LoadImage(bytes) || texture.width != info.width || texture.height != info.height)
                {
                    why = "the picture is broken";
                    return null;
                }
                return Upright(new FacePicture(texture.width, texture.height, texture.GetPixels32()).NoBiggerThan(biggest), info.turn);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Face Workshop] " + Path.GetFileName(path) + ": " + e.Message);
                why = "the picture is broken";
                return null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Turned and mirrored as the camera's number says (rows from the bottom).</summary>
        public static FacePicture Upright(FacePicture p, int turn)
        {
            if (turn is < 2 or > 8) return p;
            int w = p.Width, h = p.Height;
            bool side = turn >= 5;
            int nw = side ? h : w, nh = side ? w : h;
            var to = new Color32[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {
                    // (Where this upright pixel is in the file, both counted from the top left corner.)
                    int ty = nh - 1 - y, fx, fy;
                    switch (turn)
                    {
                        case 2: fx = w - 1 - x; fy = ty; break;
                        case 3: fx = w - 1 - x; fy = h - 1 - ty; break;
                        case 4: fx = x; fy = h - 1 - ty; break;
                        case 5: fx = ty; fy = x; break;
                        case 6: fx = ty; fy = h - 1 - x; break;
                        case 7: fx = w - 1 - ty; fy = h - 1 - x; break;
                        default: fx = w - 1 - ty; fy = x; break;
                    }
                    to[y * nw + x] = p.Pixels[(h - 1 - fy) * w + fx];
                }
            return new FacePicture(nw, nh, to);
        }

        /// <summary>One of our own drawings from the disk (null: gone, broken or not one of ours).</summary>
        public static Color32[] ReadFace(string path)
        {
            if (path == null || !IsFace(path)) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)) || texture.width != FaceCanvas.Size || texture.height != FaceCanvas.Size) return null;
                return texture.GetPixels32();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Face Workshop] A drawing can't be read: " + e.Message);
                return null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
