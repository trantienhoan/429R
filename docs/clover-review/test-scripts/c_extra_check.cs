var a = (UnityEngine.UI.Button)dom.GetData("clover_extra_a"); var b = (UnityEngine.UI.Button)dom.GetData("clover_extra_b");
var home = Page().Find("Home");
foreach (UnityEngine.Transform t in home) if (t.name.StartsWith("Extra ") || t.name == "Resume" || t.name == "Settings" || t.name == "Rest & Exit") { var r = (UnityEngine.RectTransform)t; sb.Append(t.name + (t.gameObject.activeSelf ? "" : "(off)") + " y=" + r.anchoredPosition.y.ToString("F0") + " " + r.sizeDelta.x.ToString("F0") + "x" + r.sizeDelta.y.ToString("F0") + " face=" + t.Find("Face").GetComponent<UnityEngine.UI.Graphic>().color + "; "); }
foreach (var src in new[] { a, b }) { if (src == null) continue; var g = src.GetComponent<UnityEngine.CanvasGroup>(); sb.Append(" | source " + src.name + " active=" + src.gameObject.activeSelf + " veil=" + (g != null ? g.alpha + "/" + g.blocksRaycasts : "none")); }
sb.Append(" | title y=" + ((UnityEngine.RectTransform)G("title")).anchoredPosition.y);
return sb.ToString();
