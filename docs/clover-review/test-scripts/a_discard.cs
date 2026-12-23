var s = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/2 Game Scene.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
var c = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include);
if (s.isDirty || c != null) return "NOT CLEAN dirty=" + s.isDirty + " clover=" + (c != null);
UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0);
return "scene reopened from disk: dirty=False clover=False; exit queued";
