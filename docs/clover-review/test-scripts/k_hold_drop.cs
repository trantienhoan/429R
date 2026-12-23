if (Game.Menus.PauseMenu.IsPaused) pm.Resume();
var mgr = UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
var made = (System.Collections.Generic.List<UnityEngine.GameObject>)System.AppDomain.CurrentDomain.GetData("k_made");
int n = 0; if (made != null) foreach (var go in made) { if (go == null) continue; var g = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(); if (g.isSelected) mgr.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)g); UnityEngine.Object.Destroy(go); n++; }
return "dropped and destroyed " + n;
