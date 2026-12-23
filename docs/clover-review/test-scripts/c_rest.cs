if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var cpNow = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include);
var qp = (UnityEngine.GameObject)PG("quitPanel");
if (cpNow != null) Click(Key("Home/Rest & Exit")); else PT.GetMethod("AskQuit", F).Invoke(pm, null);
var rest = qp.transform.Find("Buttons/Get a Rest").gameObject;
sb.Append("clover=" + (cpNow != null) + " quit open=" + qp.activeSelf + " restShown=" + rest.activeSelf);
Click(rest);
return sb + " -> Get a Rest pressed; playing=" + UnityEditor.EditorApplication.isPlaying;
