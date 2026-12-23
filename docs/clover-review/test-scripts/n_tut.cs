var p = tn.transform.Find("Tutorial Notice Panel");
var r = (UnityEngine.RectTransform)p;
var cont = p.Find("Continue").GetComponent<UnityEngine.RectTransform>();
var body = p.Find("Body").GetComponent<TMPro.TMP_Text>();
float h = r.rect.height;
float bodyBottom = -body.rectTransform.offsetMin.y; float footTop = h - (cont.offsetMax.y);
body.ForceMeshUpdate(); float inkBottom = 0f; var ti = body.textInfo; if (ti.lineCount > 0) { var li = ti.lineInfo[ti.lineCount - 1]; var w = body.rectTransform.TransformPoint(new UnityEngine.Vector3(0, li.descender, 0)); inkBottom = -r.InverseTransformPoint(w).y + h * 0.5f; }
var bar = p.Find("Clover Read Bar");
sb.Append("page=" + typeof(Game.Menus.TutorialNotice).GetField("page", F).GetValue(tn) + " above=" + tn.IsAbove + " alpha=" + p.GetComponent<UnityEngine.CanvasGroup>().alpha.ToString("F2") + " panelH=" + h.ToString("F0") + " bodyBoxBottom=" + bodyBottom.ToString("F0") + " inkBottom=" + inkBottom.ToString("F0") + " footerTop=" + footTop.ToString("F0") + " gap=" + (footTop - inkBottom).ToString("F0") + " read=" + tn.ReadProgress.ToString("F2") + " bar=" + (bar != null && bar.gameObject.activeSelf) + " arrow=" + p.Find("Arrow").gameObject.activeSelf + " dist=" + UnityEngine.Vector3.Distance(p.position, UnityEngine.Camera.main.transform.position).ToString("F2"));
sb.Append(" || " + Txt(p, "Title") + " " + Txt(p, "Body") + " " + Txt(p, "Continue") + " " + Txt(p, "Page"));
return sb.ToString();
