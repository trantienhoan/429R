if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
// lean: the eyes 0.15 m right and 0.05 m down of where the menu was opened (moving the menu the other way is the same)
var t = cp.transform; var cam = UnityEngine.Camera.main.transform;
t.position += -cam.right * 0.15f + cam.up * 0.05f;
return "menu moved 0.15 m (as a lean); next frame the figure is placed again";
