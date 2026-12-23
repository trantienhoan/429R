var made = (System.Collections.Generic.List<UnityEngine.GameObject>)System.AppDomain.CurrentDomain.GetData("k_made");
foreach (var kgo in made) foreach (var r in kgo.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.enabled = false;
