foreach (var id in new[] { "Helmet", "Chest", "Bracers", "Boots" }) Game.Combat.KnightArmor.Equip(id);
if (Game.Menus.PauseMenu.IsPaused) pm.Resume();
pm.Pause();
var mk = (Clover429.CloverKnight)G("miniature");
var pieces = new System.Collections.Generic.List<UnityEngine.GameObject>(); foreach (var o in (System.Collections.IEnumerable)typeof(Clover429.CloverKnight).GetField("worn", F).GetValue(mk)) pieces.Add(((System.ValueTuple<string, UnityEngine.GameObject>)o).Item2);
sb.Append("found=" + string.Join(",", Game.Combat.KnightArmor.Found) + " | ");
var pg = Page();
foreach (var p in pieces) { var r = p.GetComponentInChildren<UnityEngine.Renderer>(); var c = r != null ? pg.InverseTransformPoint(r.bounds.center) : UnityEngine.Vector3.zero; sb.Append(p.name + (p.activeInHierarchy ? ":on" : ":off") + " at(" + c.x.ToString("F0") + "," + c.y.ToString("F0") + "," + c.z.ToString("F0") + ") "); }
return sb.ToString();
