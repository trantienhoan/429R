pm.Resume();
foreach (var oc in UnityEngine.Object.FindObjectsByType<Game.Leveling.UnlockCard>(UnityEngine.FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(oc.gameObject);
var ln = UnityEngine.Object.FindAnyObjectByType<Game.Leveling.LevelUpNotice>(UnityEngine.FindObjectsInactive.Include);
ln.Show(1, true); dom.SetData("clover_ln", ln);
return "level-up card shown: " + State();
