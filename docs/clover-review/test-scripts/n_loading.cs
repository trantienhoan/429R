var l = sn.transform.Find("Loading Screen");
sb.Append("loadingOn=" + l.gameObject.activeSelf + " alpha=" + l.GetComponent<UnityEngine.CanvasGroup>().alpha.ToString("F2") + " text='" + l.Find("Loading").GetComponent<TMPro.TMP_Text>().text + "' icon=" + l.Find("Save Icon").GetComponent<UnityEngine.UI.Graphic>().canvasRenderer.GetAlpha().ToString("F2"));
sb.Append(" || " + Txt(l, "Loading") + " " + Txt(l, "Reminder") + " face=" + (l.Find("Clover Face") != null));
return sb.ToString();
