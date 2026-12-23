var r1 = Clover429.EditorTools.CloverInstaller.Run(false);
var r2 = Clover429.EditorTools.CloverInstaller.Run(true);
var r3 = Clover429.EditorTools.CloverInstaller.Run(true);
var all = UnityEngine.Object.FindObjectsByType<Clover429.CloverPause>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
var sb = new System.Text.StringBuilder("check=" + r1 + " | install=" + r2 + " | again=" + r3 + " | components=" + all.Length);
var so = new UnityEditor.SerializedObject(all[0]);
var it = so.GetIterator(); it.NextVisible(true);
while (it.NextVisible(false)) {
  if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference) sb.Append(" | " + it.name + "=" + (it.objectReferenceValue ? it.objectReferenceValue.name : "NONE"));
  else if (it.isArray && it.propertyType == UnityEditor.SerializedPropertyType.Generic) { sb.Append(" | " + it.name + "[" + it.arraySize + "]:"); for (int i = 0; i < it.arraySize; i++) { var e = it.GetArrayElementAtIndex(i).objectReferenceValue; sb.Append((e ? e.name : "NONE") + ","); } }
}
foreach (var n in new[] { "KnightFront", "KnightBack" }) {
  var im = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Clover429/" + n + ".png");
  var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/Clover429/" + n + ".png");
  sb.Append(" | " + n + ": type=" + im.textureType + " alphaT=" + im.alphaIsTransparency + " sRGB=" + im.sRGBTexture + " mips=" + im.mipmapEnabled + " wrap=" + im.wrapMode + " max=" + im.maxTextureSize + " size=" + tex.width + "x" + tex.height + " fmt=" + tex.format);
}
sb.Append(" | sceneDirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty);
return sb.ToString();
