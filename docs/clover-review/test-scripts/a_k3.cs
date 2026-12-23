var c = UnityEngine.Object.FindObjectsByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var so = new UnityEditor.SerializedObject(c[0]);
var ks = UnityEngine.Object.FindObjectsByType<Clover429.CloverKnight>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var ko = new UnityEditor.SerializedObject(ks[0]);
var s = "clovers=" + c.Length + " knights=" + ks.Length + " redream=" + so.FindProperty("redream").objectReferenceValue + " rest=" + so.FindProperty("rest").objectReferenceValue + " menu=" + so.FindProperty("menu").objectReferenceValue + " hold=" + so.FindProperty("confirmHoldSeconds").floatValue;
var arm = ko.FindProperty("armor");
for (int i = 0; i < arm.arraySize; i++) { var e = arm.GetArrayElementAtIndex(i); var cu = e.FindPropertyRelative("cuffs"); s += " | " + e.FindPropertyRelative("id").stringValue + " cuffs=" + cu.arraySize; for (int j = 0; j < cu.arraySize; j++) { var m = cu.GetArrayElementAtIndex(j).objectReferenceValue as UnityEngine.Mesh; s += " " + (m != null ? m.name + " v" + m.vertexCount + " b" + m.bounds.size.ToString("F3") : "null"); } }
s += " | swordAt=" + ko.FindProperty("swordAt").vector3Value + " bright=" + ko.FindProperty("brightAtLeast").floatValue;
return s;
