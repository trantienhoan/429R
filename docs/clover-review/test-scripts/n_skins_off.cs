int n = 0; foreach (var k in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) { k.ShowClover = false; n++; } Tick(); return "skins off " + n;
