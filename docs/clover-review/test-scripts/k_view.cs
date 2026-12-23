if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var mk = (Clover429.CloverKnight)G("miniature");
var KT = typeof(Clover429.CloverKnight);
var root = (UnityEngine.Transform)KT.GetField("root", F).GetValue(mk);
var cam = UnityEngine.Camera.main.transform;
var stage = (UnityEngine.RectTransform)G("stage");
// where the feet (the model's origin) show on the shield's face, seen from the eyes
var e = stage.InverseTransformPoint(cam.position); var f = stage.InverseTransformPoint(root.position);
float t = e.z / (e.z - f.z); var seen = e + (f - e) * t;
sb.Append("rootLocal=" + root.localPosition.ToString("F1") + " rootScale=" + root.localScale.x.ToString("F1") + " (modelScale " + ((float)KT.GetField("modelScale", F).GetValue(mk)).ToString("F1") + ") depth=" + ((float)KT.GetField("depth", F).GetValue(mk)).ToString("F1") + " eyeKnown=" + KT.GetField("eyeKnown", F).GetValue(mk));
sb.Append(" | feet seen at (" + seen.x.ToString("F1") + "," + seen.y.ToString("F1") + ") want (-160,-130); eye in stage " + e.ToString("F0"));
return sb.ToString();
