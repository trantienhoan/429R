pm.Resume(); float ts0 = UnityEngine.Time.timeScale; var who = "clover test hold";
Game.Menus.PauseMenu.Hold(who); sb.Append("held{" + State() + "}");
pm.Pause(); sb.Append(" paused{" + State() + " page=" + Page().gameObject.activeSelf + "}");
Click(Key("Home/Resume")); sb.Append(" resumed{" + State() + "}");
Game.Menus.PauseMenu.Release(who); sb.Append(" released{" + State() + "} start ts=" + ts0);
return sb.ToString();
