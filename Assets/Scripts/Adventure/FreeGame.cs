using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Dreamland;
using Game.Locomotion;
using Game.Runner;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace Game.Adventure
{
    /// <summary>
    /// One Free Play game: how it starts, when it's over, what it scored, and what it has to put back itself (Free Play clears
    /// everything it made). A new one is made for every try, so nothing of the try before is left in it.
    /// </summary>
    public abstract class FreeGame
    {
        protected FreePlay Play { get; private set; }
        protected AdventureSettings.Activity A { get; private set; }

        /// <summary>It fades and travels itself, from where the player stands (the gates' bonus stages do).</summary>
        public virtual bool OwnTravel => false;
        /// <summary>It's built round the world's middle: the rooftop goes aside meanwhile.</summary>
        public virtual bool NeedsMiddle => false;
        public abstract bool Over { get; }
        public virtual int Score => 0;
        /// <summary>This try's score counts for the best (and a medal).</summary>
        public virtual bool Scored => true;
        /// <summary>Its round really ran to its own end, won or lost (Dreamland's three gates go by this): never one that was left
        /// or stopped early, that couldn't start, or that a test bent.</summary>
        public virtual bool PlayedOut => false;
        /// <summary>What it says on the results, one or two lines.</summary>
        public virtual string Line => "";
        /// <summary>Bests are kept apart by this: the game, its difficulty and its help.</summary>
        public virtual string BestKey => A.id;
        /// <summary>Seconds from its end to the results.</summary>
        public virtual float ResultsAfter => 1f;
        /// <summary>One more button on the results ("OTHER LEVEL"), or null.</summary>
        public virtual string Extra => null;
        /// <summary>The small line under AGAIN; null = the game's own time.</summary>
        public virtual string AgainLine => null;
        /// <summary>That button: what it changes for the next try.</summary>
        public virtual void OnExtra() { }
        /// <summary>AGAIN was pressed: what the next try keeps.</summary>
        public virtual void OnAgain() { }
        /// <summary>The one other game to go to straight from this one's results and the pause menu ("SWITCH WEAPON"), or null: the
        /// gate's other games, picked on a board.</summary>
        public virtual AdventureSettings.Activity Switch => null;
        /// <summary>It has no end of its own: leaving by the pause menu shows its results first.</summary>
        public virtual bool Endless => false;

        protected abstract string Start();
        /// <summary>Still in the dark: seconds for things to come up.</summary>
        public virtual IEnumerator Settle() { yield return null; }
        /// <summary>Every frame while it's played.</summary>
        public virtual void Tick() { }
        /// <summary>What Free Play's clearing can't know about.</summary>
        public virtual void End() { }

        /// <summary>Starts it; what's wrong, or null.</summary>
        public string Begin(FreePlay play)
        {
            Play = play;
            return Start();
        }

        /// <summary>Games from other files, by their kind: if one can be played now, and a new one (Gate Games List fills it).</summary>
        public static readonly Dictionary<AdventureSettings.Kind, (System.Func<AdventureSettings.Activity, bool> can, System.Func<FreeGame> make)> More = new();

        /// <summary>This game can be played in this scene now (its parts are there).</summary>
        public static bool Can(AdventureSettings.Activity a)
        {
            if (a == null || !a.on) return false;
            if (More.TryGetValue(a.kind, out var more)) return more.can(a);
            switch (a.kind)
            {
                case AdventureSettings.Kind.DrawOpponent: return Object.FindAnyObjectByType<Game.FaceWorkshop.FaceBooth>() != null;
                case AdventureSettings.Kind.BackRoad: return Object.FindObjectsByType<BackRoadRunner>(FindObjectsSortMode.None).Any(r => r.isActiveAndEnabled);
                case AdventureSettings.Kind.Barrels6:
                case AdventureSettings.Kind.Barrels7: return true;
                case AdventureSettings.Kind.Archery:
                case AdventureSettings.Kind.Gallery: return AdventureSettings.I.games.bow != null;
                case AdventureSettings.Kind.KitchenToss: return AdventureSettings.I.games.pot != null;
                case AdventureSettings.Kind.DestructionYard: return AdventureSettings.I.games.stack.Length > 0;
                case AdventureSettings.Kind.RangeBow: return WinterRangeSettings.I != null && AdventureSettings.I.games.bow != null;
                case AdventureSettings.Kind.RangeHammer: return WinterRangeSettings.I != null;
                default: return a.prefab != null;
            }
        }

        public static FreeGame Make(AdventureSettings.Activity a)
        {
            FreeGame game = a.kind switch
            {
                AdventureSettings.Kind.QuickFight => new QuickFightGame(),
                AdventureSettings.Kind.Workout => new WorkoutGame(),
                AdventureSettings.Kind.TotemTower => new TotemTowerGame(),
                AdventureSettings.Kind.SnowmanBridge => new BridgeGame(),
                AdventureSettings.Kind.Cooking => new CookingGame(),
                AdventureSettings.Kind.ShootingSlimes => new ShootingSlimesGame(),
                AdventureSettings.Kind.Whack => new WhackGame(),
                AdventureSettings.Kind.Barrels6 => new BarrelsGame("6"),
                AdventureSettings.Kind.Barrels7 => new BarrelsGame("7"),
                AdventureSettings.Kind.PaintBees => new PaintBeesGame(),
                AdventureSettings.Kind.BallValley => new BallValleyGame(false),
                AdventureSettings.Kind.PeacefulSnooker => new BallValleyGame(true),
                AdventureSettings.Kind.Bowling => new BowlingGame(),
                AdventureSettings.Kind.BackRoad => new BackRoadGame(),
                AdventureSettings.Kind.Archery => new ArcheryGame(),
                AdventureSettings.Kind.Gallery => new GalleryGame(),
                AdventureSettings.Kind.KitchenToss => new TossGame(),
                AdventureSettings.Kind.DestructionYard => new DestructionGame(),
                AdventureSettings.Kind.JustPunch => new JustPunchGame(),
                AdventureSettings.Kind.RangeBow => new FieldBowGame(),
                AdventureSettings.Kind.RangeHammer => new FieldHammerGame(),
                _ => More.TryGetValue(a.kind, out var more) ? more.make() : null,
            };
            if (game == null) throw new System.InvalidOperationException("no game for " + a.kind);
            game.A = a;
            return game;
        }

        // ------------------------------------------------------------------------------------------------ helpers

        protected static T Make<T>(GameObject prefab, Vector3 at, float turn = 0f) where T : class
        {
            var made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, turn, 0f), FreePlay.Holder());
            return made.GetComponentInChildren<T>(true);
        }

        protected void Put(Vector3 at, float yaw)
        {
            DreamTravel.Place(Play.Origin, at, yaw);
            FallOutOfWorld.ReturnSpot = at;
            FallOutOfWorld.ReturnYaw = yaw;
        }

        protected Transform Head => Play.Origin.Camera.transform;

        /// <summary>A floor to teleport and walk on, with a lamp over it.</summary>
        // Solid: loose things lie on it too (nothing on the Default layer meets the teleport layer's floor: they'd fall through).
        protected static GameObject Floor(Vector3 at, float size, bool lamp = true, bool seen = true, bool solid = false)
        {
            var place = new GameObject("Free Play Place");
            place.transform.SetParent(FreePlay.Holder(), false);
            place.transform.position = at;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Free Play Floor";
            floor.transform.SetParent(place.transform, false);
            floor.transform.localScale = new Vector3(size, 1f, size);
            floor.transform.localPosition = Vector3.down * 0.5f;
            floor.layer = LayerMask.NameToLayer("Teleport");
            if (solid)
            {
                var ground = new GameObject("Free Play Ground") { layer = LayerMask.NameToLayer("Ground") };
                ground.transform.SetParent(place.transform, false);
                ground.transform.localPosition = Vector3.down * 0.51f;
                ground.AddComponent<BoxCollider>().size = new Vector3(size, 1f, size);
            }
            var look = floor.GetComponent<MeshRenderer>();
            look.enabled = seen;
            var gates = AdventureSettings.I.gates;
            bool snow = gates.snowGround != null && Game.Themes.ThemeState.Is("Christmas");
            if (snow || gates.ground != null) look.sharedMaterial = snow ? gates.snowGround : gates.ground;
            if (snow)
            {
                // (Its texture every few metres, however big the floor.)
                var tiled = new MaterialPropertyBlock();
                tiled.SetVector("_BaseMap_ST", new Vector4(size / gates.snowTile, size / gates.snowTile, 0f, 0f));
                look.SetPropertyBlock(tiled);
            }
            // (As the game's own teleport floors: this layer bit, no turn.)
            var area = floor.AddComponent<TeleportationArea>();
            area.interactionLayers = unchecked((int)0x80000000);
            area.matchOrientation = MatchOrientation.None;
            if (!lamp) return place;
            var light = new GameObject("Free Play Lamp").AddComponent<Light>();
            light.transform.SetParent(place.transform, false);
            light.transform.localPosition = new Vector3(0f, 4.5f, -3f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.85f, 0.65f);
            light.range = 16f;
            light.intensity = 25f;
            return place;
        }

        /// <summary>A house round on a floor of its own, its field copied from the scene, with level-0 stats as the run gives it.</summary>
        protected T House<T>(string field, float back, out string why) where T : Component
        {
            why = null;
            var place = Floor(A.at, 16f);
            if (field != null)
            {
                var from = SceneThing(field);
                if (from == null)
                {
                    why = "no " + field + " in the scene";
                    return null;
                }
                var copy = Object.Instantiate(from.gameObject, A.at, from.rotation, place.transform);
                copy.name = field;
                copy.SetActive(true);
            }
            var round = Make<T>(A.prefab, A.at);
            if (round == null)
            {
                why = "no round in " + A.prefab.name;
                return null;
            }
            round.gameObject.AddComponent<Game.Leveling.SpecialStageStats>();
            Put(A.at + Vector3.back * back, 0f);
            return round;
        }

        /// <summary>An object of the scene, on or off.</summary>
        protected static Transform SceneThing(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var found = Under(root.transform, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform Under(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform child in t)
            {
                var found = Under(child, name);
                if (found != null) return found;
            }
            return null;
        }

        protected static string Clock(float seconds)
        {
            int whole = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return whole / 60 + ":" + (whole % 60).ToString("00");
        }
    }
}
