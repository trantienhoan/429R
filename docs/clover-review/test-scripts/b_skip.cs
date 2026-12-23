var cut = UnityEngine.Object.FindAnyObjectByType<Game.Menus.OpeningCutscene>();
if (cut == null || !Game.Menus.OpeningCutscene.IsPlaying) return "OK opening over";
var t = typeof(Game.Menus.OpeningCutscene); var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sk = t.GetField("skipping", fl); if ((bool)sk.GetValue(cut)) return "skipping already";
sk.SetValue(cut, true); cut.StopAllCoroutines(); cut.StartCoroutine((System.Collections.IEnumerator)t.GetMethod("SkipOut", fl).Invoke(cut, null));
return "skip started";
