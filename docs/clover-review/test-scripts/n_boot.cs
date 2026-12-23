var p = hw.transform.Find("Health Warning Panel");
var bar = p.Find("Clover Read Bar");
sb.Append("warn=" + Game.Menus.HealthWarning.IsShowing + " panelOn=" + p.gameObject.activeSelf + " alpha=" + p.GetComponent<UnityEngine.CanvasGroup>().alpha.ToString("F2") + " cut=" + Game.Menus.OpeningCutscene.IsPlaying + " pauseBlocked=" + Game.Menus.PauseMenu.IsOpeningBlocked + " read=" + hw.ReadProgress.ToString("F2") + " bar=" + (bar != null && bar.gameObject.activeSelf) + " panelH=" + ((UnityEngine.RectTransform)p).rect.height.ToString("F0") + " t=" + UnityEngine.Time.unscaledTime.ToString("F1"));
sb.Append(" || " + Txt(p, "Body") + " " + Txt(p, "Continue") + " " + Txt(p, "Title"));
sb.Append(" || face=" + (p.Find("Clover Face") != null) + " badge=" + (p.Find("Clover Badge") != null) + " bgAlpha=" + p.Find("Background").GetComponent<UnityEngine.UI.Graphic>().color.a);
return sb.ToString();
