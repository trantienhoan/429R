UnityEngine.Application.runInBackground = true;
Game.Saving.SaveManager.Profile = "_claude_test";
var p = typeof(Game.Steam.SteamBootstrap).GetProperty("Initialized");
bool was = Game.Steam.SteamBootstrap.Initialized; p.SetValue(null, false);
return "playing=" + UnityEditor.EditorApplication.isPlaying + " profile=" + Game.Saving.SaveManager.Profile + " folder=" + Game.Saving.SaveManager.SaveFolder + " steamWas=" + was + " now=" + Game.Steam.SteamBootstrap.Initialized + " cut=" + Game.Menus.OpeningCutscene.IsPlaying;
