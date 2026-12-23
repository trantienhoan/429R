var path = "Assets/Scenes/2 Game Scene.unity";
var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (s.path != path) s = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
var t = System.Type.GetType("Clover429.CloverPause, Assembly-CSharp");
return "scene=" + s.path + " dirty=" + s.isDirty + " cloverType=" + (t != null) + " compiling=" + UnityEditor.EditorApplication.isCompiling;
