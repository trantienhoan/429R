var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var hw = UnityEngine.Object.FindAnyObjectByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsInactive.Include);
var tn = Game.Menus.TutorialNotice.Find();
var sn = Game.Menus.SaveNotice.Find();
System.Action Tick = () => {
  foreach (var k in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) typeof(Clover429.CloverNoticeSkin).GetMethod("Update", F).Invoke(k, null);
  UnityEngine.Canvas.ForceUpdateCanvases();
};
