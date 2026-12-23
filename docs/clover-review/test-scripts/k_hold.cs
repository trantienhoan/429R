// The right hand picks up a legendary sword and the left a legendary shield (scripted selects), then the menu opens.
if (Game.Menus.PauseMenu.IsPaused) pm.Resume();
foreach (var pc in UnityEngine.Object.FindObjectsByType<UnityEngine.MonoBehaviour>(UnityEngine.FindObjectsSortMode.None)) if (pc.GetType().Name == "PcControls") pc.enabled = false;
var mgr = UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor left = null, right = null;
foreach (var i in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(UnityEngine.FindObjectsSortMode.None)) {
  if (i.handedness == UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Left) left = i; else if (i.handedness == UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Right) right = i; }
if (mgr == null || left == null || right == null) return "no manager/hands " + (mgr != null) + (left != null) + (right != null);
var made = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var (path, hand) in new[] { ("Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab", right), ("Assets/Prefabs/Items/Pie_Knight_Shield_Legendary.prefab", left) }) {
  var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
  var go = UnityEngine.Object.Instantiate(pf, hand.transform.position + hand.transform.forward * 0.1f, hand.transform.rotation);
  go.name = "CLAUDE_TEST " + pf.name; made.Add(go);
  var grab = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
  hand.selectInput.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue;
  hand.selectInput.QueueManualState(true, 1f, true, false);
  mgr.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand, (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
  sb.Append(pf.name + " selected=" + grab.isSelected + " by=" + (grab.isSelected ? grab.interactorsSelecting[0].transform.name : "-") + " | ");
}
System.AppDomain.CurrentDomain.SetData("k_made", made);
Clover429.CloverKnight.Holding(out bool sw, out bool sh);
sb.Append("Holding sword=" + sw + " shield=" + sh);
return sb.ToString();
