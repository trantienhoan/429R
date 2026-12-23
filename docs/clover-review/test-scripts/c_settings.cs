var labels = (TMPro.TMP_Text[])G("labels"); var values = (TMPro.TMP_Text[])G("values"); var mirrors = (UnityEngine.UI.Button[])G("mirrors");
Click(Key("Home/Settings"));
sb.Append("settingsShown=" + Page().Find("Settings").gameObject.activeSelf + " | ");
var start = new string[8]; for (int i = 0; i < 8; i++) start[i] = labels[i].text;
System.Func<string> Match = () => { for (int i = 0; i < 8; i++) if (values[i].text != labels[i].text) return "MISMATCH row " + i; return "match"; };
// toggles: click round to where they started
int[] cyc = { 0, 3, 4, 5, 6, 7 }; int[] row = { 0, 2, 3, 4, 5, 6 }; int[] len = { 3, 4, 2, 2, 2, 2 };
for (int k = 0; k < cyc.Length; k++) {
  var seen = new System.Collections.Generic.List<string>();
  for (int c = 0; c < len[k]; c++) { Click(mirrors[cyc[k]].gameObject); seen.Add(labels[row[k]].text + (values[row[k]].text == labels[row[k]].text ? "" : "!")); }
  sb.Append("row" + row[k] + ": " + string.Join(" > ", seen) + (labels[row[k]].text == start[row[k]] ? " (back)" : " (NOT BACK)") + " | ");
}
// height: up, down (panel moves with it)
var y0 = panel.transform.position.y;
Click(mirrors[2].gameObject); var y1 = panel.transform.position.y; var h1 = labels[1].text;
Click(mirrors[1].gameObject); var y2 = panel.transform.position.y;
sb.Append("height: +" + " '" + h1 + "' panel dy=" + (y1 - y0).ToString("F3") + " then - back dy=" + (y2 - y0).ToString("F3") + " '" + labels[1].text + "' | ");
// volume: to 0 (minus goes grey), back up to the start (plus grey at 100%)
float v0 = Game.Menus.GameVolume.Level; int downs = 0;
while (mirrors[8].interactable && downs < 12) { Click(mirrors[8].gameObject); downs++; }
sb.Append("volume down x" + downs + " -> " + labels[7].text + " minusOn=" + mirrors[8].interactable + " plusOn=" + mirrors[9].interactable);
int ups = 0; while (Game.Menus.GameVolume.Level < v0 - 0.001f && ups < 12) { Click(mirrors[9].gameObject); ups++; }
sb.Append(" up x" + ups + " -> " + labels[7].text + " plusOn=" + mirrors[9].interactable + " (start " + v0.ToString("F2") + ") | ");
bool same = true; for (int i = 0; i < 8; i++) if (labels[i].text != start[i]) { same = false; sb.Append("CHANGED " + start[i] + " -> " + labels[i].text + " "); }
sb.Append("all back as they were=" + same + " values " + Match());
return sb.ToString();
