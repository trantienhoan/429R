if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
int pc0 = (int)(dom.GetData("clover_pc") ?? 0);
var r = Key("Home/Resume"); Click(r); Click(r);
int pc1 = (int)(dom.GetData("clover_pc") ?? 0);
sb.Append("Resume x2 in one frame: pause events +" + (pc1 - pc0) + " " + State());
int pages0 = 0; foreach (UnityEngine.Transform t in panel.transform) if (t.name == "Clover UI") pages0++;
for (int i = 0; i < 20; i++) { pm.Pause(); pm.Resume(); }
int pages = 0, sources = panel.GetComponents<UnityEngine.AudioSource>().Length; foreach (UnityEngine.Transform t in panel.transform) if (t.name == "Clover UI") pages++;
int pc2 = (int)(dom.GetData("clover_pc") ?? 0);
sb.Append(" | 20 cycles: events +" + (pc2 - pc1) + " Clover pages " + pages0 + "->" + pages + " audio sources on panel=" + sources + " hidden list=" + ((System.Collections.IList)G("hidden")).Count + " " + State() + " " + Hud());
return sb.ToString();
