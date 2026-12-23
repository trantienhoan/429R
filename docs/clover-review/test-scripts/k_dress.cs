var mk = (Clover429.CloverKnight)G("miniature");
try { mk.Dress(); } catch (System.Exception e) { return "Dress threw " + e.GetType().Name + ": " + e.Message + " @ " + e.StackTrace.Split('\n')[0]; }
var held = (System.Collections.IDictionary)typeof(Clover429.CloverKnight).GetField("held", F).GetValue(mk);
sb.Append("held=" + held.Count + " ");
foreach (var g in UnityEngine.Object.FindObjectsByType<Game.Weapons.LegendaryGear>(UnityEngine.FindObjectsSortMode.None)) { var gr = g.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(); sb.Append(g.name + " sel=" + gr.isSelected + (gr.isSelected ? " by=" + gr.interactorsSelecting[0].GetType().Name + " hand=" + gr.interactorsSelecting[0].handedness : "") + "; "); }
foreach (System.Collections.DictionaryEntry e in held) sb.Append(" copy " + (e.Value == null ? "null" : ((UnityEngine.GameObject)e.Value).name + "@" + ((UnityEngine.GameObject)e.Value).transform.parent.name));
return sb.ToString();
