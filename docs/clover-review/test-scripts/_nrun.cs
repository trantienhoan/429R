var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var hw = UnityEngine.Object.FindAnyObjectByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsInactive.Include);
var tn = Game.Menus.TutorialNotice.Find();
var sn = Game.Menus.SaveNotice.Find();
System.Func<UnityEngine.Component, Clover429.CloverNoticeSkin> Skin = c => c.GetComponent<Clover429.CloverNoticeSkin>();
System.Action Tick = () => {
  foreach (var k in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) typeof(Clover429.CloverNoticeSkin).GetMethod("Update", F).Invoke(k, null);
  UnityEngine.Canvas.ForceUpdateCanvases();
};
System.Func<TMPro.TMP_Text, int> Vis = t => { int v = 0; for (int i = 0; i < t.textInfo.characterCount; i++) if (t.textInfo.characterInfo[i].isVisible) v++; return v; };
System.Func<UnityEngine.Transform, string, string> Txt = (p, n) => {
  var t = p.Find(n)?.GetComponent<TMPro.TMP_Text>(); if (t == null) return n + "=none";
  t.ForceMeshUpdate(); var r = t.rectTransform;
  return n + "[" + (t.enabled ? "on" : "off") + " font=" + t.font.name + " size=" + t.fontSize.ToString("F1") + " vis=" + Vis(t) + " lines=" + t.textInfo.lineCount + " over=" + t.isTextOverflowing + " top=" + (-r.offsetMax.y).ToString("F0") + " h=" + r.rect.height.ToString("F0") + " pref=" + t.preferredHeight.ToString("F0") + " col=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(t.color) + "]";
};
var sb = new System.Text.StringBuilder();
return "resumed=" + Game.Saving.Checkpoints.HasResumed + " notice=" + tn.IsShowing + " ts=" + UnityEngine.Time.timeScale + " held=" + Game.Menus.PauseMenu.IsHeld + " saved=" + sn.transform.Find("Saved Sign").gameObject.activeSelf;
