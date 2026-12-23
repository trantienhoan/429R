using System.Linq;
using System.Text;
using Game.Combat;
using Game.Dreamland.EditorTools;
using Game.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.FaceWorkshop.EditorTools
{
    /// <summary>
    /// Builds the painting booth's prefab (Face Workshop > Rebuild The Booth). The player stands on its -Z side: in the middle
    /// the board with the 60 cm drawing, on the left the tools, on the right the snowman's head with what the fight is like.
    /// The wood is made of the bowling kit's palette (no new material); the panels are the game's usual world canvases,
    /// 1 unit = 1 mm. Anything moved in the prefab by hand is lost by a rebuild.
    /// </summary>
    internal static class FaceBoothBuilder
    {
        private const string PrefabPath = FaceWorkshopMenu.Root + "/Prefabs/Face_Booth.prefab";
        private const string Pictures = FaceWorkshopMenu.Root + "/Textures/";
        private const float BoardWide = 700f, BoardHigh = 780f, SideWide = 380f, Gap = 20f, SideTurn = 35f;

        private static readonly Color Panel = new(0.07f, 0.09f, 0.16f, 1f), Paper = new(0.8f, 0.87f, 0.95f, 1f), Quiet = new(0.16f, 0.2f, 0.32f, 1f),
            Orange = new(1f, 0.58f, 0.1f, 1f), Green = new(0.2f, 0.62f, 0.3f, 1f), Red = new(0.75f, 0.22f, 0.2f, 1f), Gold = new(1f, 0.86f, 0.35f, 1f);

        private static TMP_FontAsset font;
        private static Sprite round;

        public static GameObject Build(FaceWorkshopSettings settings, StringBuilder report)
        {
            font = settings.font != null ? settings.font : SetupUtility.ResolveFont();
            round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var root = new GameObject("Face_Booth");
            try
            {
                var booth = root.AddComponent<FaceBooth>();
                var folding = Empty(root.transform, "Folding", Vector3.zero);
                var rising = Empty(folding, "Rising", new Vector3(0f, 1.2f, 0f));
                booth.folding = folding;
                booth.rising = rising;
                Wood(folding, rising);

                // ---- the board
                var board = Canvas("Board", rising, new Vector2(BoardWide, BoardHigh), Vector3.zero, 0f);
                booth.title = Text(board, "Title", "", 40f, Gold, 20f, 12f, BoardWide - 250f, 62f, TextAlignmentOptions.Left);
                booth.status = Text(board, "Status", "", 24f, Color.white, BoardWide - 240f, 12f, 220f, 62f, TextAlignmentOptions.Right);
                booth.hint = Text(board, "Hint", "", 22f, new Color(0.75f, 0.82f, 0.95f), 20f, BoardHigh - 72f, BoardWide - 40f, 40f, TextAlignmentOptions.Center);
                var paper = Rect(board, "Paper", 50f, 90f, 600f, 600f);
                Sheet(paper.gameObject, Paper);
                booth.paper = paper.gameObject;
                var view = Rect(paper, "Drawing", 0f, 0f, 600f, 600f).gameObject.AddComponent<RawImage>();
                view.raycastTarget = false;
                booth.guide = Raw(paper, "Guide", "Board_Guide", 0f, 0f, 600f, 600f).gameObject;
                booth.mirrorLine = Raw(paper, "Mirror Line", "Board_Mirror", 291f, 0f, 18f, 600f).gameObject;
                var cursor = Raw(paper, "Cursor", "Board_Ring", 0f, 0f, 24f, 24f);
                cursor.rectTransform.anchorMin = cursor.rectTransform.anchorMax = cursor.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                cursor.gameObject.SetActive(false);
                var face = board.gameObject.AddComponent<FaceBoard>();
                face.area = paper;
                face.view = view;
                face.cursor = cursor.rectTransform;
                face.cursorLook = cursor;
                booth.board = face;

                // ---- its other pages, over the paper
                booth.stickersPage = Page(board, "Stickers", BoardWide, BoardHigh);
                for (int i = 0; i < 16; i++)
                {
                    var b = Button(booth.stickersPage.transform, FaceAction.Sticker, i, "", 20f, 26f + i % 4 * 164f, 92f + i / 4 * 164f, 156f, 156f, Paper);
                    b.off = Paper;
                    Image(b, 14f, 14f, 128f, 128f);
                    if (i < settings.stickers.Length)
                    {
                        b.picture.texture = settings.stickers[i].picture;
                        float wide = settings.stickers[i].picture.width, high = settings.stickers[i].picture.height, k = 128f / Mathf.Max(wide, high);
                        b.picture.rectTransform.sizeDelta = new Vector2(wide * k, high * k);
                        b.picture.rectTransform.anchoredPosition = new Vector2(78f - wide * k / 2f, -78f + high * k / 2f);
                    }
                    else b.gameObject.SetActive(false);
                }
                booth.photosPage = Page(board, "Photos", BoardWide, BoardHigh);
                booth.photosText = Text(booth.photosPage.transform, "Words", "", 26f, Color.white, 30f, 88f, 640f, 150f, TextAlignmentOptions.Center);
                for (int i = 0; i < 6; i++) Button(booth.photosPage.transform, FaceAction.Photo, i, "", 26f, 30f, 246f + i * 66f, 640f, 60f, Quiet);
                Button(booth.photosPage.transform, FaceAction.PhotoPage, -1, "<", 34f, 30f, 652f, 80f, 60f, Quiet);
                Button(booth.photosPage.transform, FaceAction.PhotoPage, 1, ">", 34f, 116f, 652f, 80f, 60f, Quiet);
                Button(booth.photosPage.transform, FaceAction.OpenFolder, 0, "OPEN THE FOLDER", 24f, 204f, 652f, 228f, 60f, Quiet);
                Button(booth.photosPage.transform, FaceAction.Refresh, 0, "LOOK AGAIN", 26f, 440f, 652f, 230f, 60f, Green);

                booth.galleryPage = Page(board, "Gallery", BoardWide, BoardHigh);
                var gallery = booth.galleryPage.transform;
                for (int i = 0; i < 9; i++)
                {
                    var b = Button(gallery, FaceAction.Face, i, "", 20f, 20f + i % 3 * 148f, 88f + i / 3 * 188f, 142f, 182f, Quiet);
                    Sheet(Rect(b.transform, "Snow", 9f, 9f, 124f, 124f).gameObject, Paper);
                    Image(b, 9f, 9f, 124f, 124f);
                    Place(b.label.rectTransform, 4f, 134f, 134f, 46f);
                }
                Button(gallery, FaceAction.Page, -1, "<", 34f, 20f, 656f, 90f, 60f, Quiet);
                booth.pageText = Text(gallery, "Page", "", 28f, Color.white, 116f, 656f, 240f, 60f, TextAlignmentOptions.Center);
                Button(gallery, FaceAction.Page, 1, ">", 34f, 362f, 656f, 90f, 60f, Quiet);
                float at = 88f;
                void Do(FaceAction what, string words, Color colour, float high = 66f)
                {
                    Button(gallery, what, 0, words, 26f, 476f, at, 206f, high, colour);
                    at += high + 8f;
                }
                Do(FaceAction.Edit, "DRAW ON IT", Green, 84f);
                Do(FaceAction.New, "NEW FACE", Green, 66f);
                Do(FaceAction.Favourite, "FAVOURITE", Quiet);
                Do(FaceAction.Wear, "PLAYS ALONG", Quiet);
                Do(FaceAction.Pick, "PICK THIS", Quiet);
                Do(FaceAction.NewName, "NEW NAME", Quiet);
                Do(FaceAction.Copy, "COPY", Quiet);
                Do(FaceAction.Delete, "DELETE", Red);

                // ---- the tools, on the left
                var turned = Quaternion.Euler(0f, -SideTurn, 0f);
                var tools = Canvas("Tools", rising, new Vector2(SideWide, BoardHigh), new Vector3(-(BoardWide + Gap) * 0.0005f, 0f, 0f) - turned * Vector3.right * (SideWide * 0.0005f), -SideTurn);
                Button(tools, FaceAction.ToDrawing, 0, "DRAW", 26f, 10f, 10f, 177f, 56f, Quiet);
                Button(tools, FaceAction.ToStickers, 0, "STICKERS", 26f, 193f, 10f, 177f, 56f, Quiet);
                Button(tools, FaceAction.ToPhotos, 0, "PHOTOS", 26f, 10f, 72f, 177f, 56f, Quiet);
                Button(tools, FaceAction.ToGallery, 0, "MY FACES", 26f, 193f, 72f, 177f, 56f, Quiet);

                booth.drawPage = Page(tools, "Drawing Tools", SideWide, BoardHigh);
                var draw = booth.drawPage.transform;
                for (int i = 0; i < settings.inks.Length && i < 12; i++)
                {
                    var b = Button(draw, FaceAction.Ink, i, "", 10f, 14f + i % 4 * 90f, 142f + i / 4 * 84f, 82f, 78f, settings.inks[i]);
                    b.off = b.on = settings.inks[i];
                    b.mark = Raw(b.transform, "Chosen", "Board_Ring", 9f, 7f, 64f, 64f).gameObject;
                    b.mark.GetComponent<RawImage>().color = i == 1 ? new Color(0.15f, 0.2f, 0.35f) : Color.white;
                }
                for (int i = 0; i < settings.brushes.Length && i < 3; i++)
                {
                    var b = Button(draw, FaceAction.Pen, i, "", 10f, 14f + i * 90f, 400f, 82f, 70f, Quiet);
                    float dot = Mathf.Clamp(settings.brushes[i] * 600f / 512f, 8f, 48f);
                    Raw(b.transform, "Dot", "Board_Dot", 41f - dot / 2f, 35f - dot / 2f, dot, dot);
                }
                Button(draw, FaceAction.Eraser, 0, "RUB", 24f, 284f, 400f, 82f, 70f, Quiet);
                Button(draw, FaceAction.Mirror, 0, "MIRROR", 24f, 14f, 478f, 172f, 54f, Quiet);
                Button(draw, FaceAction.Guide, 0, "GUIDE", 24f, 194f, 478f, 172f, 54f, Quiet);
                Button(draw, FaceAction.Undo, 0, "UNDO", 24f, 14f, 540f, 112f, 54f, Quiet);
                Button(draw, FaceAction.Redo, 0, "REDO", 24f, 134f, 540f, 112f, 54f, Quiet);
                Button(draw, FaceAction.Clear, 0, "CLEAR", 24f, 254f, 540f, 112f, 54f, Red);
                Button(draw, FaceAction.Save, 0, "SAVE", 36f, 14f, 606f, 352f, 84f, Quiet).on = Green;
                Button(draw, FaceAction.SaveNew, 0, "SAVE AS A NEW ONE", 24f, 14f, 698f, 352f, 60f, Quiet);

                booth.placePage = Page(tools, "Placing", SideWide, BoardHigh);
                var place = booth.placePage.transform;
                void Pair(int row, FaceAction a, string left, FaceAction b, string right)
                {
                    Button(place, a, 0, left, 26f, 14f, 146f + row * 76f, 172f, 68f, Quiet);
                    Button(place, b, 0, right, 26f, 194f, 146f + row * 76f, 172f, 68f, Quiet);
                }
                Pair(0, FaceAction.Smaller, "SMALLER", FaceAction.Bigger, "BIGGER");
                Pair(1, FaceAction.TurnLeft, "TURN LEFT", FaceAction.TurnRight, "TURN RIGHT");
                Pair(2, FaceAction.Narrower, "CLOSER", FaceAction.Wider, "APART");
                Pair(3, FaceAction.Oval, "OVAL", FaceAction.NoWhite, "NO WHITE");
                Button(place, FaceAction.Flip, 0, "FLIP", 26f, 14f, 450f, 352f, 68f, Quiet);
                Button(place, FaceAction.Stamp, 0, "STAMP IT", 36f, 14f, 540f, 352f, 96f, Green).on = Green;
                Button(place, FaceAction.Cancel, 0, "NOT THIS ONE", 26f, 14f, 648f, 352f, 68f, Red);

                booth.galleryTools = Page(tools, "Who Wears Them", SideWide, BoardHigh);
                var who = booth.galleryTools.transform;
                Text(who, "Heading", "SNOWBALLS WEAR", 28f, Gold, 14f, 138f, 352f, 40f, TextAlignmentOptions.Center);
                string[] modes = { "THE GAME'S FACES", "BOTH, MIXED", "ONLY MY DRAWINGS", "THE PICKED ONE" };
                for (int i = 0; i < modes.Length; i++) Button(who, FaceAction.Mode, i, modes[i], 26f, 14f, 184f + i * 66f, 352f, 60f, Quiet);
                Button(who, FaceAction.StockOnly, 0, "HIDE MY DRAWINGS\n<size=70%>(FOR STREAMS)</size>", 24f, 14f, 460f, 352f, 74f, Quiet);
                booth.galleryText = Text(who, "Words", "", 21f, new Color(0.8f, 0.86f, 0.96f), 14f, 544f, 352f, 224f, TextAlignmentOptions.Top);

                // ---- the snowman's head and the fight, on the right
                turned = Quaternion.Euler(0f, SideTurn, 0f);
                var right = new Vector3((BoardWide + Gap) * 0.0005f, 0f, 0f) + turned * Vector3.right * (SideWide * 0.0005f);
                const float fightHigh = 396f;
                var fight = Canvas("Fight", rising, new Vector2(SideWide, fightHigh), right + Vector3.down * ((BoardHigh - fightHigh) * 0.0005f), SideTurn);
                Button(fight, FaceAction.BustLeft, 0, "<", 30f, 14f, 12f, 82f, 50f, Quiet);
                Button(fight, FaceAction.CalmFace, 0, "CALM FACE", 22f, 104f, 12f, 172f, 50f, Quiet);
                Button(fight, FaceAction.BustRight, 0, ">", 30f, 284f, 12f, 82f, 50f, Quiet);
                string[] sizes = { "SMALL", "NORMAL", "BIG" }, levels = { "EASY", "HARD", "EXPERT" };
                for (int i = 0; i < 3; i++)
                {
                    Button(fight, FaceAction.Size, i, sizes[i], 23f, 14f + i * 120f, 80f, 112f, 62f, Quiet);
                    Button(fight, FaceAction.Level, i, levels[i], 23f, 14f + i * 120f, 150f, 112f, 62f, Quiet);
                }
                Button(fight, FaceAction.Fight, 0, "LET'S FIGHT!", 46f, 14f, 232f, 352f, 148f, Red);

                booth.bustAt = Empty(rising, "Snowman Head Here", right + new Vector3(0f, 0.09f, 0.03f));
                booth.bustAt.localRotation = Quaternion.Euler(0f, 180f + SideTurn * 0.6f, 0f);
                booth.lamp = DreamKit.Lamp(rising, "Lamp", new Vector3(right.x * 0.4f, 0.55f, -0.95f), new Color(1f, 0.93f, 0.82f), 0.75f, 2.4f);

                // ---- a question over it all, and the results
                var ask = Canvas("Question", rising, new Vector2(600f, 340f), new Vector3(0f, 0.02f, -0.07f), 0f);
                booth.question = ask.gameObject;
                booth.questionText = Text(ask, "Words", "", 38f, Color.white, 20f, 20f, 560f, 180f, TextAlignmentOptions.Center);
                Button(ask, FaceAction.Yes, 0, "YES", 38f, 30f, 220f, 260f, 96f, Red);
                Button(ask, FaceAction.No, 0, "NO", 38f, 310f, 220f, 260f, 96f, Green);

                var results = Canvas("Results", root.transform, new Vector2(620f, 560f), new Vector3(0f, 1.3f, 0f), 0f);
                booth.results = results.gameObject;
                booth.resultText = Text(results, "Words", "", 58f, Gold, 20f, 16f, 580f, 220f, TextAlignmentOptions.Center);
                Button(results, FaceAction.Rematch, 0, "REMATCH!", 42f, 40f, 246f, 540f, 100f, Red);
                Button(results, FaceAction.EditFace, 0, "DRAW ON THIS FACE", 32f, 40f, 356f, 540f, 84f, Green);
                Button(results, FaceAction.Leave, 0, "BACK TO THE ROOFTOP", 32f, 40f, 450f, 540f, 84f, Quiet);

                face.tools = new[] { Pen(rising), Eraser(rising) };

                foreach (var page in new[] { booth.stickersPage, booth.photosPage, booth.galleryPage, booth.galleryTools, booth.placePage, booth.question, booth.results }) page.SetActive(false);
                booth.mirrorLine.SetActive(false);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                report.AppendLine($"  the booth is built: {saved.GetComponentsInChildren<FaceButton>(true).Length} buttons, {saved.GetComponentsInChildren<MeshFilter>(true).Sum(m => m.sharedMesh != null ? m.sharedMesh.triangles.Length / 3 : 0)} triangles of wood");
                return saved;
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ------------------------------------------------------------------------------------------------ wood

        private static void Wood(Transform folding, Transform rising)
        {
            const float w = BoardWide * 0.0005f, h = BoardHigh * 0.0005f;
            var frame = new DreamMesh();
            // Round the board; its legs go on down through the floor, so it can stand at any height.
            frame.Box(new(0f, h + 0.02f, 0.02f), new(w * 2f + 0.08f, 0.04f, 0.05f), DreamMesh.Wood);
            frame.Box(new(0f, -h - 0.02f, 0.02f), new(w * 2f + 0.08f, 0.04f, 0.05f), DreamMesh.Wood);
            foreach (int s in new[] { -1, 1 })
            {
                frame.Box(new(s * (w + 0.02f), -0.75f, 0.03f), new(0.045f, 1.5f + h * 2f, 0.045f), DreamMesh.Brown);
                // The side panels' backs, and what carries them.
                var side = Quaternion.Euler(0f, s * SideTurn, 0f);
                var middle = new Vector3(s * (w + Gap * 0.0005f), 0f, 0f) + side * (Vector3.right * (s * SideWide * 0.0005f));
                float high = s < 0 ? h : 0.198f, y = s < 0 ? 0f : -h + 0.198f;
                frame.At(middle + Vector3.up * y, new Vector3(0f, s * SideTurn, 0f));
                frame.Box(new(0f, 0f, 0.014f), new(SideWide * 0.001f + 0.03f, high * 2f + 0.03f, 0.022f), DreamMesh.Brown);
                frame.At(Vector3.zero);
            }
            frame.Box(new(0f, 0f, 0.014f), new(w * 2f, h * 2f, 0.022f), DreamMesh.DarkWood);
            // The ledge for the pen and the eraser.
            frame.Box(new(0f, -h - 0.012f, -0.045f), new(0.5f, 0.016f, 0.1f), DreamMesh.Wood);
            frame.Box(new(0f, -h + 0.002f, -0.092f), new(0.5f, 0.018f, 0.01f), DreamMesh.Brown);
            // A little striped awning.
            const int stripes = 7;
            float wide = (w * 2f + 0.16f) / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float x = (i - (stripes - 1) * 0.5f) * wide;
                int colour = i % 2 == 0 ? DreamMesh.Red : DreamMesh.Cream;
                frame.At(new Vector3(x, h + 0.105f, -0.035f), new Vector3(-32f, 0f, 0f));
                frame.Box(Vector3.zero, new(wide, 0.014f, 0.2f), colour, 0.95f, 0.6f);
                frame.At(new Vector3(x, h + 0.035f, -0.122f));
                frame.Box(Vector3.zero, new(wide * 0.96f, 0.05f, 0.01f), colour, 0.95f, 0.65f, 0.3f);
                frame.At(Vector3.zero);
            }
            // The snowman's stand.
            var turned = Quaternion.Euler(0f, SideTurn, 0f);
            var right = new Vector3(w + Gap * 0.0005f, 0f, 0f) + turned * Vector3.right * (SideWide * 0.0005f);
            frame.At(right + new Vector3(0f, 0.075f, 0.03f));
            frame.Lathe(12, DreamMesh.Wood, 0.4f, 0.95f, new(0f, -0.07f), new(0.05f, -0.07f), new(0.05f, -0.018f), new(0.11f, -0.018f), new(0.12f, 0f), new(0.12f, 0.012f), new(0f, 0.012f));
            frame.At(Vector3.zero);
            Model(rising, "Wood", Save("Booth_Wood", frame));

            // On the floor.
            var feet = new DreamMesh();
            foreach (int s in new[] { -1, 1 })
            {
                feet.Box(new(s * (w + 0.02f), 0.03f, 0.03f), new(0.09f, 0.06f, 0.5f), DreamMesh.Wood, 0.9f, 0.4f, 0.12f);
                feet.Box(new(s * (w + 0.02f), 0.1f, 0.03f), new(0.075f, 0.1f, 0.09f), DreamMesh.DarkWood);
            }
            feet.Box(new(0f, 0.045f, 0.06f), new(w * 2f, 0.04f, 0.05f), DreamMesh.Brown);
            Model(folding, "Feet", Save("Booth_Feet", feet));
        }

        // Its tip looks along +Z.
        private static FaceMarker Pen(Transform rising)
        {
            var barrel = new DreamMesh();
            barrel.Stick(new(0f, 0f, -0.085f), new(0f, 0f, 0.045f), 0.0125f, 0.0125f, 10, DreamMesh.Cream);
            barrel.Stick(new(0f, 0f, 0.045f), new(0f, 0f, 0.064f), 0.0115f, 0.007f, 10, DreamMesh.Coal);
            var ink = new DreamMesh();
            ink.Stick(new(0f, 0f, 0.064f), new(0f, 0f, 0.085f), 0.0065f, 0.0025f, 8, DreamMesh.White, 0.9f, 0.95f);
            ink.Stick(new(0f, 0f, -0.105f), new(0f, 0f, -0.085f), 0.0105f, 0.0135f, 10, DreamMesh.White, 0.9f, 0.95f);
            var pen = Tool(rising, "Pen", new Vector3(-0.13f, -BoardHigh * 0.0005f + 0.014f, -0.045f), Save("Pen_Barrel", barrel), new Vector3(0f, 0f, 0.085f), 0.045f);
            pen.inkLook = Model(pen.transform, "Ink", Save("Pen_Ink", ink));
            return pen;
        }

        private static FaceMarker Eraser(Transform rising)
        {
            var block = new DreamMesh();
            block.Box(new(0f, 0f, 0.045f), new(0.05f, 0.026f, 0.05f), DreamMesh.GlowPeach, 0.9f, 0.6f);
            block.Box(new(0f, 0f, -0.02f), new(0.054f, 0.03f, 0.085f), DreamMesh.Slate, 0.95f, 0.5f);
            var it = Tool(rising, "Eraser", new Vector3(0.13f, -BoardHigh * 0.0005f + 0.014f, -0.045f), Save("Eraser", block), new Vector3(0f, 0f, 0.07f), 0.045f);
            it.eraser = true;
            return it;
        }

        // Held at its back end with its tip ahead and a little up, so the hand isn't in front of the line. A solid ball for the hands to find that touches nothing.
        private static FaceMarker Tool(Transform rising, string name, Vector3 at, Mesh mesh, Vector3 tip, float reach)
        {
            var go = Empty(rising, name, at).gameObject;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Model(go.transform, "Look", mesh);
            var ball = go.AddComponent<SphereCollider>();
            ball.radius = reach;
            ball.excludeLayers = ~0;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.mass = 0.05f;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = false;
            grab.attachEaseInTime = 0.1f;
            grab.farAttachMode = InteractableFarAttachMode.Near;
            var hold = Empty(go.transform, "Attach", new Vector3(0f, 0f, -0.06f));
            hold.localRotation = Quaternion.Euler(20f, 0f, 0f);
            grab.attachTransform = hold;
            go.AddComponent<NoThrowAssist>();
            var marker = go.AddComponent<FaceMarker>();
            marker.tip = Empty(go.transform, "Tip", tip);
            return marker;
        }

        private static Mesh Save(string name, DreamMesh shape)
        {
            string path = $"{FaceWorkshopMenu.Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = name };
            shape.Make(mesh);
            if (made) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static MeshRenderer Model(Transform parent, string name, Mesh mesh)
        {
            var go = Empty(parent, name, Vector3.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = DreamKit.Palette;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // ------------------------------------------------------------------------------------------------ panels

        private static Transform Empty(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        private static RectTransform Canvas(string name, Transform parent, Vector2 size, Vector3 at, float yaw)
        {
            var c = SetupUtility.CreateWorldCanvas(name, parent, size, Panel);
            c.localPosition = at;
            c.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return c;
        }

        private static GameObject Page(Transform parent, string name, float wide, float high) => Rect(parent, name, 0f, 0f, wide, high).gameObject;

        // x and y from the parent's top left corner.
        private static RectTransform Rect(Transform parent, string name, float x, float y, float wide, float high)
        {
            var r = SetupUtility.CreateRect(name, parent);
            Place(r, x, y, wide, high);
            return r;
        }

        private static void Place(RectTransform r, float x, float y, float wide, float high)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(wide, high);
        }

        private static Image Sheet(GameObject go, Color colour)
        {
            var i = go.AddComponent<Image>();
            i.sprite = round;
            i.type = UnityEngine.UI.Image.Type.Sliced;
            i.pixelsPerUnitMultiplier = 0.5f;
            i.color = colour;
            i.raycastTarget = false;
            return i;
        }

        private static RawImage Raw(Transform parent, string name, string picture, float x, float y, float wide, float high)
        {
            var i = Rect(parent, name, x, y, wide, high).gameObject.AddComponent<RawImage>();
            i.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures + picture + ".png");
            i.raycastTarget = false;
            return i;
        }

        private static void Image(FaceButton b, float x, float y, float wide, float high)
        {
            b.picture = Rect(b.transform, "Picture", x, y, wide, high).gameObject.AddComponent<RawImage>();
            b.picture.raycastTarget = false;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string words, float size, Color colour, float x, float y, float wide, float high, TextAlignmentOptions how)
        {
            var t = SetupUtility.CreateText(name, parent, words, size, how, FontStyles.Normal, font);
            Place(t.rectTransform, x, y, wide, high);
            t.color = colour;
            SetupUtility.ShrinkToFit(t, size * 0.55f);
            return t;
        }

        private static FaceButton Button(Transform parent, FaceAction action, int value, string words, float size, float x, float y, float wide, float high, Color colour)
        {
            var r = Rect(parent, action + (value != 0 ? " " + value : ""), x, y, wide, high);
            var fill = Sheet(r.gameObject, colour);
            fill.raycastTarget = true;
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var colours = button.colors;
            colours.highlightedColor = new Color(0.78f, 0.86f, 1f, 1f);
            colours.pressedColor = new Color(0.55f, 0.6f, 0.75f, 1f);
            colours.selectedColor = Color.white;
            colours.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.45f);
            colours.fadeDuration = 0.06f;
            button.colors = colours;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var b = r.gameObject.AddComponent<FaceButton>();
            b.action = action;
            b.value = value;
            b.fill = fill;
            b.off = colour;
            b.on = colour == Quiet ? Orange : colour;
            b.label = Text(r, "Label", words, size, Color.white, 6f, 2f, wide - 12f, high - 4f, TextAlignmentOptions.Center);
            return b;
        }
    }
}
