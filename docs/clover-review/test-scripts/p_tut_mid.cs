var zF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var zHw = UnityEngine.Object.FindAnyObjectByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsInactive.Include);
var zTn = Game.Menus.TutorialNotice.Find();
var zSn = Game.Menus.SaveNotice.Find();
System.Action zTick = () => {
  foreach (var zk in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) typeof(Clover429.CloverNoticeSkin).GetMethod("Update", zF).Invoke(zk, null);
  UnityEngine.Canvas.ForceUpdateCanvases();
};
typeof(Game.Menus.TutorialNotice).GetField("shownAt", zF).SetValue(zTn, UnityEngine.Time.unscaledTime - 0.8f);
typeof(Game.Menus.TutorialNotice).GetMethod("Update", zF).Invoke(zTn, null);
zTick();
