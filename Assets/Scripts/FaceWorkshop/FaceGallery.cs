using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.FaceWorkshop
{
    /// <summary>Which faces the snowballs of the game wear.</summary>
    public enum FaceMode
    {
        /// <summary>The game's own, exactly as without the workshop.</summary>
        Original,
        /// <summary>Some drawn ones (Mixed Share), some of the game's own.</summary>
        Mixed,
        /// <summary>Only drawn ones (those that are switched on).</summary>
        CustomOnly,
        /// <summary>The one that was picked.</summary>
        Selected,
    }

    /// <summary>
    /// The player's drawings on this computer (docs/429-Face-Workshop.md): one folder per game profile beside the saves, never
    /// inside them, and nothing of it is ever sent anywhere.
    ///   FaceWorkshop/(profile)/Faces/(id).png, gallery.json, gallery.bak.json, Import/ (the player's own pictures: only read),
    ///   Thumbs/ (small copies, made again when missing).
    /// Every file is written beside the old one first and takes its place only when it's complete. A broken or missing list is
    /// made again from the pictures. The writing itself is done one after another, away from the game's own thread.
    /// </summary>
    public sealed class FaceGallery
    {
        public const int Version = 1;

        [Serializable]
        public class Face
        {
            public string id = "";
            public string name = "";
            /// <summary>When it was last saved (UTC, ticks).</summary>
            public long modified;
            public bool favourite;
            /// <summary>Snowballs may wear it (Mixed, Custom Only).</summary>
            public bool enabled = true;
        }

        [Serializable]
        private class List
        {
            public int version = Version;
            public List<Face> faces = new();
            public string mode = nameof(FaceMode.Original);
            public string selected = "";
            public bool stockOnly;
        }

        /// <summary>One thing being written: done, and why not if it failed.</summary>
        public sealed class Job
        {
            public bool Done { get; internal set; }
            public string Error { get; internal set; }
            public bool Failed => Done && Error != null;
            public string Id { get; internal set; }
            /// <summary>The drawing's revision that was written.</summary>
            public int Revision { get; internal set; }
        }

        /// <summary>Tests: called before each write with the file; what it throws is what the disk "said".</summary>
        public static Action<string> TestFault;
        /// <summary>Tests: another folder than the player's.</summary>
        public static string TestRoot;

        public string Profile { get; }
        public string Folder { get; }
        public string FacesFolder => Path.Combine(Folder, "Faces");
        public string ImportFolder => Path.Combine(Folder, "Import");
        public string ThumbsFolder => Path.Combine(Folder, "Thumbs");
        private string ListPath => Path.Combine(Folder, "gallery.json");
        private string BackupPath => Path.Combine(Folder, "gallery.bak.json");

        private readonly List list;
        private Task queue = Task.CompletedTask;

        /// <summary>What was put right while reading it (empty: nothing).</summary>
        public string Repaired { get; private set; } = "";
        public IReadOnlyList<Face> Faces => list.faces;

        /// <summary>Goes up when the list, the mode or a drawing changes.</summary>
        public int Changes { get; private set; }

        /// <summary>The mode kept in the list; what the snowballs really do is Mode Now.</summary>
        public FaceMode Mode
        {
            get => Enum.TryParse(list.mode, out FaceMode m) && Enum.IsDefined(typeof(FaceMode), m) ? m : FaceMode.Original;
            set { list.mode = value.ToString(); Changed(); }
        }

        /// <summary>Only the game's own faces everywhere, whatever the mode (streaming, lending the headset).</summary>
        public bool StockOnly
        {
            get => list.stockOnly;
            set { list.stockOnly = value; Changed(); }
        }

        public FaceMode ModeNow => list.stockOnly ? FaceMode.Original : Mode;

        /// <summary>The face picked for Selected ("" = none).</summary>
        public string Selected
        {
            get => Find(list.selected) != null ? list.selected : "";
            set { list.selected = value ?? ""; Changed(); }
        }

        public static string RootFolder => TestRoot ?? Path.Combine(Application.persistentDataPath, "FaceWorkshop");

        public FaceGallery(string profile)
        {
            Profile = SafeName(profile);
            Folder = Path.Combine(RootFolder, Profile);
            list = Read();
        }

        /// <summary>Only letters, digits, - and _; anything else gets a number of its own, so two profiles never share a folder.</summary>
        public static string SafeName(string profile)
        {
            if (string.IsNullOrEmpty(profile)) return "Local";
            var safe = new StringBuilder();
            bool same = profile.Length <= 64;
            foreach (char c in profile)
            {
                bool ok = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_';
                same &= ok;
                if (safe.Length < 64) safe.Append(ok ? c : '_');
            }
            if (same) return safe.ToString();
            uint hash = 2166136261;
            foreach (char c in profile) hash = (hash ^ c) * 16777619;
            return safe + "-" + hash.ToString("x8");
        }

        public static string NewId() => Guid.NewGuid().ToString("N");

        /// <summary>One of ours: 32 small hex letters, so an id can never point outside the folder.</summary>
        public static bool IsId(string id)
        {
            if (id == null || id.Length != 32) return false;
            foreach (char c in id) if (c is not (>= '0' and <= '9' or >= 'a' and <= 'f')) return false;
            return true;
        }

        public Face Find(string id) => IsId(id) ? list.faces.FirstOrDefault(f => f.id == id) : null;
        public string PathOf(string id) => IsId(id) ? Path.Combine(FacesFolder, id + ".png") : null;
        public string ThumbOf(string id) => IsId(id) ? Path.Combine(ThumbsFolder, id + ".png") : null;

        /// <summary>The faces snowballs may wear, the favourites first, then the newest.</summary>
        public List<Face> Enabled() => list.faces.Where(f => f.enabled).OrderByDescending(f => f.favourite).ThenByDescending(f => f.modified).ToList();

        /// <summary>All of them as the gallery shows them: the favourites first, then the newest.</summary>
        public List<Face> Sorted() => list.faces.OrderByDescending(f => f.favourite).ThenByDescending(f => f.modified).ToList();

        // ------------------------------------------------------------------------------------------------ reading

        private List Read()
        {
            var found = TryRead(ListPath, out string why);
            var said = new List<string>();
            if (found == null && why != null) said.Add("the list was unreadable (" + why + ")");
            if (found == null)
            {
                found = TryRead(BackupPath, out _);
                if (found != null) said.Add("the list came back from its last good copy");
            }
            bool made = found == null;
            found ??= new List();
            found.faces ??= new List<Face>();
            // Only real ids, each once, each with its picture.
            var seen = new HashSet<string>();
            var keep = new List<Face>();
            foreach (var f in found.faces)
            {
                if (f == null || !IsId(f.id) || !seen.Add(f.id)) { said.Add("an entry without a proper id was left out"); continue; }
                if (!File.Exists(Path.Combine(FacesFolder, f.id + ".png"))) { said.Add("'" + f.name + "' has no picture any more"); continue; }
                f.name = CleanName(f.name);
                keep.Add(f);
            }
            found.faces = keep;
            // Pictures the list doesn't know (it was lost, or the game stopped between the two writes).
            if (Directory.Exists(FacesFolder))
                foreach (string path in Directory.GetFiles(FacesFolder, "*.png"))
                {
                    string id = Path.GetFileNameWithoutExtension(path);
                    if (!IsId(id) || seen.Contains(id) || !FaceFile.IsFace(path)) continue;
                    keep.Add(new Face { id = id, name = FaceNames.For(id), modified = File.GetLastWriteTimeUtc(path).Ticks, enabled = !made });
                    said.Add("'" + keep[^1].name + "' was found again");
                }
            if (found.faces.All(f => f.id != found.selected)) found.selected = "";
            Repaired = string.Join("; ", said.Distinct());
            return found;
        }

        private static List TryRead(string path, out string why)
        {
            why = null;
            try
            {
                if (!File.Exists(path)) return null;
                var read = JsonUtility.FromJson<List>(File.ReadAllText(path));
                if (read == null || read.version < 1) { why = "empty"; return null; }
                if (read.version > Version) why = "made by a newer game";
                return read;
            }
            catch (Exception e)
            {
                why = e.GetType().Name;
                return null;
            }
        }

        public static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Face";
            var clean = new StringBuilder();
            foreach (char c in name.Trim())
                if (!char.IsControl(c) && c != '<' && c != '>' && clean.Length < 24) clean.Append(c);
            return clean.Length > 0 ? clean.ToString() : "Face";
        }

        // ------------------------------------------------------------------------------------------------ changing

        private void Changed()
        {
            Changes++;
            WriteList();
        }

        /// <summary>
        /// Writes a drawing: Pixels are the caller's own copy (they aren't touched by anyone else meanwhile). Id null: a new
        /// one. The list knows it only once the picture is on the disk; a failure leaves the old picture as it was.
        /// </summary>
        public Job Save(string id, string name, Color32[] pixels, int revision, Action<Job> done = null)
        {
            bool fresh = Find(id) == null;
            if (fresh) id = NewId();
            var job = new Job { Id = id, Revision = revision };
            string path = PathOf(id);
            Run(job, () =>
            {
                var bytes = ImageConversion.EncodeArrayToPNG(pixels, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, FaceCanvas.Size, FaceCanvas.Size);
                Write(path, bytes, null);
                TryDelete(ThumbOf(id));
            }, j =>
            {
                if (!j.Failed)
                {
                    var face = Find(id);
                    if (face == null) list.faces.Add(face = new Face { id = id });
                    face.name = CleanName(name);
                    face.modified = DateTime.UtcNow.Ticks;
                    Changed();
                }
                done?.Invoke(j);
            });
            return job;
        }

        public void Rename(string id, string name) => Change(id, f => f.name = CleanName(name));
        public void SetFavourite(string id, bool on) => Change(id, f => f.favourite = on);
        public void SetEnabled(string id, bool on) => Change(id, f => f.enabled = on);

        private void Change(string id, Action<Face> set)
        {
            var f = Find(id);
            if (f == null) return;
            set(f);
            Changed();
        }

        /// <summary>
        /// Takes a drawing away for good. Whoever pointed at it is put right: picked = none, and with nothing left to wear the
        /// mode goes back to Original.
        /// </summary>
        public bool Delete(string id)
        {
            var f = Find(id);
            if (f == null) return false;
            list.faces.Remove(f);
            if (list.selected == id)
            {
                list.selected = "";
                if (Mode == FaceMode.Selected) list.mode = nameof(FaceMode.Original);
            }
            if (!list.faces.Any(x => x.enabled) && Mode is FaceMode.Mixed or FaceMode.CustomOnly) list.mode = nameof(FaceMode.Original);
            string path = PathOf(id), thumb = ThumbOf(id);
            Changed();
            Run(new Job { Id = id }, () => { TryDelete(path); TryDelete(thumb); }, null);
            return true;
        }

        private void WriteList()
        {
            string text = JsonUtility.ToJson(list, true);
            LastList = new Job();
            Run(LastList, () => Write(ListPath, Encoding.UTF8.GetBytes(text), BackupPath), null);
        }

        /// <summary>The list's last write.</summary>
        public Job LastList { get; private set; }

        public void SaveThumb(string id, byte[] png)
        {
            string path = ThumbOf(id);
            if (path != null) Run(new Job(), () => Write(path, png, null), null);
        }

        /// <summary>The Import folder, made when it isn't there. Null when it can't be.</summary>
        public string MakeImportFolder()
        {
            try { return Directory.CreateDirectory(ImportFolder).FullName; }
            catch (Exception e)
            {
                Debug.LogWarning("[Face Workshop] No Import folder: " + e.Message);
                return null;
            }
        }

        // ------------------------------------------------------------------------------------------------ writing

        private readonly List<(Task task, Job job, Action<Job> then)> running = new();

        // One after another, in the order asked for.
        private void Run(Job job, Action work, Action<Job> then)
        {
            queue = queue.ContinueWith(_ =>
            {
                try { work(); }
                catch (Exception e) { job.Error = e is IOException or UnauthorizedAccessException ? e.Message : e.GetType().Name + ": " + e.Message; }
            }, TaskScheduler.Default);
            running.Add((queue, job, then));
        }

        /// <summary>Once a frame from the game's own thread: what's finished is reported.</summary>
        public void Tick()
        {
            while (running.Count > 0 && running[0].task.IsCompleted)
            {
                var (_, job, then) = running[0];
                running.RemoveAt(0);
                job.Done = true;
                if (job.Error != null) Debug.LogWarning("[Face Workshop] Not written: " + job.Error);
                then?.Invoke(job);
            }
        }

        public bool Busy => running.Count > 0;

        /// <summary>Waits until everything asked for is on the disk (leaving the game, tests).</summary>
        public bool Finish(int milliseconds = 3000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (running.Count > 0)
            {
                int left = (int)(until - DateTime.UtcNow).TotalMilliseconds;
                if (left <= 0 || !running[0].task.Wait(left)) return false;
                Tick();
            }
            return true;
        }

        // The whole file beside its place first; then it takes the place (and the old one becomes the backup).
        private static void Write(string path, byte[] bytes, string backup)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string part = path + ".part";
            try
            {
                using (var file = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    TestFault?.Invoke(path);
                    file.Flush(true);
                }
                if (File.Exists(path)) File.Replace(part, path, backup);
                else File.Move(part, path);
            }
            catch
            {
                TryDelete(part);
                throw;
            }
        }

        private static void TryDelete(string path)
        {
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch (Exception) { /* (it stays; nothing points at it) */ }
        }
    }

    /// <summary>Names for drawings: nobody types in a headset.</summary>
    public static class FaceNames
    {
        private static readonly string[] First =
        {
            "Grumpy", "Wonky", "Sir", "Smug", "Dizzy", "Captain", "Tiny", "Angry", "Sleepy", "Soggy", "Lord", "Cheeky", "Frosty", "Wobbly",
            "Mister", "Spooky", "Salty", "Mad", "Uncle", "Silly", "Doctor", "Fancy", "Rude", "Lucky",
        };
        private static readonly string[] Second =
        {
            "Noodle", "Snowball", "Potato", "Pickle", "Biscuit", "Turnip", "Bonk", "Waffle", "Muffin", "Carrot", "Pudding", "Snowflake",
            "Pancake", "Boop", "Dumpling", "Nugget", "Slush", "Puddle", "Meatball", "Gherkin", "Button", "Crumpet", "Snorkel", "Wedgie",
        };

        /// <summary>Always the same one for the same id.</summary>
        public static string For(string id)
        {
            uint hash = 2166136261;
            foreach (char c in id ?? "") hash = (hash ^ c) * 16777619;
            return First[hash % First.Length] + " " + Second[hash / 131 % Second.Length];
        }

        public static string Any() => For(Guid.NewGuid().ToString());
    }
}
