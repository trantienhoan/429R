var zF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var zHw = UnityEngine.Object.FindAnyObjectByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsInactive.Include);
var zTn = Game.Menus.TutorialNotice.Find();
var zSn = Game.Menus.SaveNotice.Find();
System.Action zTick = () => {
  foreach (var zk in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) typeof(Clover429.CloverNoticeSkin).GetMethod("Update", zF).Invoke(zk, null);
  UnityEngine.Canvas.ForceUpdateCanvases();
};
typeof(Game.Menus.HealthWarning).GetField("shownAt", zF).SetValue(zHw, UnityEngine.Time.unscaledTime - 2.2f);
typeof(Game.Menus.HealthWarning).GetMethod("Update", zF).Invoke(zHw, null);
zTick();
