var ln = UnityEngine.Object.FindAnyObjectByType<Game.Leveling.LevelUpNotice>(UnityEngine.FindObjectsInactive.Include);
var lt = typeof(Game.Leveling.LevelUpNotice);
var s = new System.Text.StringBuilder("notice go active=" + ln.gameObject.activeInHierarchy + " enabled=" + ln.enabled + " showing=" + ln.IsShowing + " | fields: ");
foreach (var f in lt.GetFields(F)) if (f.FieldType == typeof(bool) || f.FieldType == typeof(float) || f.FieldType == typeof(int)) s.Append(f.Name + "=" + f.GetValue(ln) + " ");
return s.ToString();
