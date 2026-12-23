int n = 0; foreach (var k in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) { k.ShowClover = true; n++; } Tick(); return "skins on " + n;
