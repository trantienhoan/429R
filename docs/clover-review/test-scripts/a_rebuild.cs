var k = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverKnight>(UnityEngine.FindObjectsInactive.Include);
if (k != null) UnityEngine.Object.DestroyImmediate(k.gameObject);
var r = Clover429.EditorTools.CloverInstaller.Run(true);
k = UnityEngine.Object.FindAnyObjectByType<Clover429.CloverKnight>(UnityEngine.FindObjectsInactive.Include);
var so = new UnityEditor.SerializedObject(k);
return r + " standOut=" + so.FindProperty("standOut").floatValue + " badge0=" + so.FindProperty("badges").GetArrayElementAtIndex(0).FindPropertyRelative("at").vector3Value + " armor=" + so.FindProperty("armor").arraySize + " count=" + UnityEngine.Object.FindObjectsByType<Clover429.CloverKnight>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Length;
