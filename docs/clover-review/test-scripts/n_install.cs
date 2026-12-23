var r1 = Clover429.EditorTools.CloverInstaller.InstallSkins();
var r2 = Clover429.EditorTools.CloverInstaller.InstallSkins();
var all = UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var s = new System.Text.StringBuilder();
foreach (var k in all) s.Append(k.gameObject.name + ":" + k.Notice + ":" + (k.BodyFont != null ? k.BodyFont.name : "none") + ":" + k.GetComponents<Clover429.CloverNoticeSkin>().Length + " ");
return "1) " + r1 + " || 2) " + r2 + " || skins=" + all.Length + " " + s;
