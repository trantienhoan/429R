using System.Collections.Generic;
using UnityEngine;

namespace Game.Castle
{
    /// <summary>
    /// The dark hallway between two castle rooms (the owner, 31 December 2026: "make it dark with a few lights hanging on the
    /// wall to lead player to go to the next room"): the kit's own walls, floor and roof, and wall lanterns that light ahead of
    /// the player, one after the other towards the next door, and go out behind. Its walls end in a doorway with a frame at both doors.
    /// This object's place is the first door's: the middle of its opening on the floor, its z along the hallway.
    /// </summary>
    public class CastleHall : MonoBehaviour
    {
        // Half as wide as it is between its walls, and how deep a doorway's own half is.
        private const float Half = 1.5f, Deep = 0.35f;

        /// <summary>From door to door (metres).</summary>
        public float Long { get; private set; }
        /// <summary>Lanterns that hang in it, and those that burn.</summary>
        public int Lanterns => lanterns.Count;
        public int Burning { get { int n = 0; foreach (var l in lanterns) if (l.burns) n++; return n; } }
        /// <summary>Those that have burnt so far.</summary>
        public int Burnt { get { int n = 0; foreach (var l in lanterns) if (l.burnt) n++; return n; } }

        private class Lantern
        {
            public Light light;
            public ParticleSystem flame;
            public float along, power;
            public bool burns, burnt;
        }

        private readonly List<Lantern> lanterns = new();
        private bool kindled;
        private float openAt;
        private Transform eyes;

        /// <summary>Puts it up behind this door, with this room's walls.</summary>
        public static CastleHall Make(CastleShell room, Transform door, float length)
        {
            var hall = new GameObject("Castle Hall").AddComponent<CastleHall>();
            hall.transform.SetParent(door.parent, false);
            hall.transform.SetPositionAndRotation(door.position, door.rotation);
            hall.Long = length;
            hall.Build(room);
            return hall;
        }

        private void Build(CastleShell room)
        {
            var set = CastleSettings.I;
            var here = transform;
            // Its two ends: a wall with a doorway, back to back with the room's own.
            room.Copy(room.DoorPiece, here, "Hall End", new Vector3(Half, 0f, Deep), 0f);
            room.Copy(room.DoorPiece, here, "Hall End", new Vector3(-Half, 0f, Long - Deep), 180f);
            float inside = Long - 2f * Deep;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(inside / 3f));
            float roof = (Long - 0.2f) / pieces;
            for (int i = 0; i < pieces; i++)
            {
                float from = Deep + 3f * i;
                room.Copy(room.PlainWall, here, "Hall Wall", new Vector3(-Half, 0f, from), 90f);
                room.Copy(room.PlainWall, here, "Hall Wall", new Vector3(Half, 0f, from + 3f), 270f);
                room.SmallRoof(here, "Hall Roof", new Vector3(0f, 0f, 0.1f + roof * (i + 0.5f)), 3.2f, roof);
                // (A tile lies from its pivot to -3 on both sides. A hair lower than the rooms' floors: they meet in the doorways.)
                room.Copy(room.Tile, here, "Hall Floor", new Vector3(Half, -0.0015f, from + 3f), 0f);
                Hang(set, i % 2 == 0 ? 1f : -1f, from + 1.5f);
            }
            room.Copy(room.Post, here, "Hall Post", new Vector3(-Half, 0f, Long - Deep), 180f);
            room.Copy(room.Post, here, "Hall Post", new Vector3(Half, 0f, Long - Deep), 270f);
            room.Copy(room.Post, here, "Hall Post", new Vector3(Half, 0f, Deep), 0f);
            room.Copy(room.Post, here, "Hall Post", new Vector3(-Half, 0f, Deep), 90f);
            room.WalkFloor(here, new Vector3(0f, 0f, Long * 0.5f), Half * 2f, Long);
            foreach (var look in GetComponentsInChildren<MeshRenderer>(true))
                if (look.transform.parent == here || look.name == "Castle_Frame") look.sharedMaterials = System.Array.ConvertAll(look.sharedMaterials, Darker);
            Physics.SyncTransforms();
        }

        // The rooms' own colours, darker: their even light (it's everywhere) shows less of them, a lantern's near light still does.
        private Material Darker(Material of)
        {
            if (of == null) return null;
            if (dark.TryGetValue(of, out var made)) return made;
            made = new Material(of) { name = of.name + " (hallway)" };
            if (made.HasProperty(BaseColour))
            {
                var c = made.GetColor(BaseColour) * CastleSettings.I.hallDark;
                c.a = of.GetColor(BaseColour).a;
                made.SetColor(BaseColour, c);
            }
            return dark[of] = made;
        }

        private readonly Dictionary<Material, Material> dark = new();
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        private void OnDestroy()
        {
            foreach (var made in dark.Values) Destroy(made);
        }

        // A wall lantern: the look and the flame of the real one. It can't be taken or broken.
        private void Hang(CastleSettings set, float side, float along)
        {
            if (set.hallLantern == null) return;
            var hung = new GameObject("Hall Lantern").transform;
            hung.SetParent(transform, false);
            hung.localPosition = new Vector3(side * (Half - 0.06f), set.lanternHigh, along);
            hung.localRotation = Quaternion.Euler(0f, side > 0f ? 270f : 90f, 0f);
            var from = set.hallLantern.transform;
            foreach (var look in set.hallLantern.GetComponentsInChildren<MeshRenderer>())
            {
                if (!look.enabled || !look.TryGetComponent(out MeshFilter shape)) continue;
                var part = new GameObject(look.name).transform;
                part.SetParent(hung, false);
                part.localPosition = from.InverseTransformPoint(look.transform.position);
                part.localRotation = Quaternion.Inverse(from.rotation) * look.transform.rotation;
                part.localScale = look.transform.lossyScale;
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = shape.sharedMesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = look.sharedMaterials;
            }
            var made = new Lantern { along = along };
            foreach (var smoke in set.hallLantern.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (smoke.name != "CandleFlame") continue;
                made.flame = Instantiate(smoke, hung);
                // (It has a light of its own, 8 m far.)
                foreach (var own in made.flame.GetComponentsInChildren<Light>(true)) own.gameObject.SetActive(false);
                made.flame.transform.localPosition = from.InverseTransformPoint(smoke.transform.position);
                made.flame.transform.localRotation = Quaternion.Inverse(from.rotation) * smoke.transform.rotation;
                made.flame.gameObject.SetActive(false);
            }
            made.light = new GameObject("Light").AddComponent<Light>();
            made.light.transform.SetParent(hung, false);
            made.light.transform.localPosition = new Vector3(0f, 0.25f, 0.35f);
            made.light.type = LightType.Point;
            made.light.color = set.lanternLight;
            made.light.range = set.lanternReach;
            made.light.intensity = 0f;
            made.light.enabled = false;
            made.light.shadows = LightShadows.None;
            lanterns.Add(made);
        }

        /// <summary>The first door opens: the lanterns light, one after the other, away from it.</summary>
        public void Kindle()
        {
            if (kindled) return;
            kindled = true;
            openAt = Time.time;
        }

        // Light ahead of the player, dark behind.
        private void Update()
        {
            var set = CastleSettings.I;
            if (eyes == null && Camera.main != null) eyes = Camera.main.transform;
            float at = eyes != null ? transform.InverseTransformPoint(eyes.position).z : 0f;
            for (int i = 0; i < lanterns.Count; i++)
            {
                var lantern = lanterns[i];
                bool ahead = i < 2 ? Time.time >= openAt + i * set.lanternGap : lantern.along - at < set.lanternAhead;
                // (A little back and forth doesn't make it flicker.)
                bool past = at - lantern.along > set.lanternBehind - (lantern.burnt && !lantern.burns ? 0.8f : 0f);
                Burn(lantern, kindled && (ahead || lantern.burnt) && !past);
                float full = lantern.burns ? set.lanternPower : 0f;
                if (lantern.power <= 0f && full <= 0f) continue;
                lantern.power = Mathf.MoveTowards(lantern.power, full, set.lanternPower * Time.deltaTime / 0.5f);
                // (A candle's small, slow unrest.)
                lantern.light.intensity = lantern.power * (0.9f + 0.2f * Mathf.PerlinNoise(lantern.along * 7f, Time.time * 2.2f));
                lantern.light.enabled = lantern.power > 0f;
            }
        }

        private static void Burn(Lantern lantern, bool on)
        {
            if (on == lantern.burns) return;
            lantern.burns = on;
            lantern.burnt |= on;
            if (lantern.flame != null) lantern.flame.gameObject.SetActive(on);
        }

        /// <summary>This point is between its walls.</summary>
        public bool Holds(Vector3 world)
        {
            var at = transform.InverseTransformPoint(world);
            return Mathf.Abs(at.x) < Half + 0.2f && at.z > 0f && at.z < Long && at.y > -2f && at.y < 3.3f;
        }
    }
}
