UnityEngine.PlayerPrefs.DeleteKey("Clover Test Marker");
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
Click(Key("Home/Rest & Exit"));
sb.Append("text=[" + ((TMPro.TMP_Text)G("leaveText")).text.Replace("\n", " / ") + "] ");
Click(Key("Rest & Exit/Get a Rest"));
return sb + "Get a Rest pressed -> playing=" + UnityEditor.EditorApplication.isPlaying + " restHealth=" + Game.Saving.Checkpoints.RestHealth;
