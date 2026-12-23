UnityEditor.SessionState.SetString("UIA_DIR", @"K:\Repository\429R\docs\clover-review\screenshots\");
UnityEditor.SessionState.SetString("UIA_NAME", "p4_11_tutorial_clover_on_again");
UnityEditor.SessionState.SetString("UIA_TARGET", "Tutorial Notice Panel");
UnityEditor.SessionState.SetString("UIA_EYE", "0");
UnityEditor.SessionState.SetString("UIA_MARGIN", "1.12");
UnityEditor.SessionState.SetString("UIA_FWD", "");
var zF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var zHw = UnityEngine.Object.FindAnyObjectByType<Game.Menus.HealthWarning>(UnityEngine.FindObjectsInactive.Include);
var zTn = Game.Menus.TutorialNotice.Find();
var zSn = Game.Menus.SaveNotice.Find();
System.Action zTick = () => {
  foreach (var zk in UnityEngine.Object.FindObjectsByType<Clover429.CloverNoticeSkin>(UnityEngine.FindObjectsSortMode.None)) typeof(Clover429.CloverNoticeSkin).GetMethod("Update", zF).Invoke(zk, null);
  UnityEngine.Canvas.ForceUpdateCanvases();
};
typeof(Game.Menus.TutorialNotice).GetField("shownAt", zF).SetValue(zTn, UnityEngine.Time.unscaledTime - 5f);
typeof(Game.Menus.TutorialNotice).GetMethod("Update", zF).Invoke(zTn, null);
zTick();
// UI audit capture. Inputs (SessionState): UIA_TARGET = GameObject name or path ("" = player's view only),
// UIA_NAME = file name, UIA_DIR = output folder, UIA_MARGIN = framing margin (default 1.25), UIA_W/UIA_H = size.
// Writes <name>.png (close-up of the target, or the player's view) and <name>_eye.png (Camera.main view), returns
// measurements: panel size, distance from the head, every active text's em height (mm) and dmm, overflow flags.
var dir = UnityEditor.SessionState.GetString("UIA_DIR", @"K:\Repository\429R\docs\ui-audit\screenshots\");
var name = UnityEditor.SessionState.GetString("UIA_NAME", "shot");
var target = UnityEditor.SessionState.GetString("UIA_TARGET", "");
float margin = float.Parse(UnityEditor.SessionState.GetString("UIA_MARGIN", "1.25"), System.Globalization.CultureInfo.InvariantCulture);
int W = int.Parse(UnityEditor.SessionState.GetString("UIA_W", "1280")), H = int.Parse(UnityEditor.SessionState.GetString("UIA_H", "800"));
bool eye = UnityEditor.SessionState.GetString("UIA_EYE", "1") == "1";
System.IO.Directory.CreateDirectory(dir);
var main = UnityEngine.Camera.main;
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.Camera, string, string> render = (cam, file) => {
    var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32);
    rt.antiAliasing = 4;
    var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    UnityEngine.RenderTexture.active = null; cam.targetTexture = prev;
    System.IO.File.WriteAllBytes(dir + file + ".png", tex.EncodeToPNG());
    UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
    return file + ".png";
};
UnityEngine.GameObject go = null;
if (target != "") {
    go = UnityEngine.GameObject.Find(target);
    if (go == null) foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) {
        if (t.gameObject.scene.IsValid() && (t.name == target) && t.gameObject.activeInHierarchy) { go = t.gameObject; break; }
    }
    if (go == null) return "NOT FOUND " + target;
}
if (go != null) {
    // bounds of every active graphic / renderer under the target
    var b = new UnityEngine.Bounds(); bool has = false;
    UnityEngine.Transform face = go.transform;
    var rts = go.GetComponentsInChildren<UnityEngine.RectTransform>(false);
    var corners = new UnityEngine.Vector3[4];
    foreach (var r in rts) {
        if (r.GetComponent<UnityEngine.UI.Graphic>() == null && r != go.transform) continue;
        r.GetWorldCorners(corners);
        foreach (var c in corners) { if (!has) { b = new UnityEngine.Bounds(c, UnityEngine.Vector3.zero); has = true; } else b.Encapsulate(c); }
    }
    foreach (var rr in go.GetComponentsInChildren<UnityEngine.Renderer>(false)) {
        if (rr is UnityEngine.ParticleSystemRenderer) continue;
        if (!has) { b = rr.bounds; has = true; } else b.Encapsulate(rr.bounds);
    }
    if (!has) return "NO BOUNDS " + target;
    var canvas = go.GetComponentInParent<UnityEngine.Canvas>();
    UnityEngine.Vector3 fwd, up;
    if (canvas != null && rts.Length > 0) { fwd = canvas.transform.forward; up = canvas.transform.up; }
    else { fwd = (b.center - main.transform.position).normalized; up = UnityEngine.Vector3.up; }
    string over = UnityEditor.SessionState.GetString("UIA_FWD", "");
    if (over == "head") { fwd = (b.center - main.transform.position).normalized; up = UnityEngine.Vector3.up; }
    var camGo = new UnityEngine.GameObject("UIAuditCam");
    var cam = camGo.AddComponent<UnityEngine.Camera>();
    cam.CopyFrom(main); cam.enabled = false; cam.stereoTargetEye = UnityEngine.StereoTargetEyeMask.None;
    cam.fieldOfView = 40f; cam.aspect = (float)W / H; cam.nearClipPlane = 0.01f;
    // size in the camera's plane
    var right = UnityEngine.Vector3.Cross(up, fwd).normalized;
    float hw = 0f, hh = 0f;
    foreach (var r in rts) { if (r.GetComponent<UnityEngine.UI.Graphic>() == null) continue; r.GetWorldCorners(corners); foreach (var c in corners) { var d = c - b.center; hw = UnityEngine.Mathf.Max(hw, UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(d, right))); hh = UnityEngine.Mathf.Max(hh, UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(d, up))); } }
    if (hw == 0f) { hw = b.extents.magnitude; hh = b.extents.magnitude; }
    float tanV = UnityEngine.Mathf.Tan(cam.fieldOfView * 0.5f * UnityEngine.Mathf.Deg2Rad);
    float dist = UnityEngine.Mathf.Max(hh / tanV, hw / (tanV * cam.aspect)) * margin;
    cam.transform.position = b.center - fwd * dist;
    cam.transform.rotation = UnityEngine.Quaternion.LookRotation(fwd, up);
    cam.nearClipPlane = UnityEngine.Mathf.Max(0.005f, dist * 0.2f);
    sb.Append(render(cam, name));
    UnityEngine.Object.DestroyImmediate(camGo);
    float headDist = UnityEngine.Vector3.Distance(main.transform.position, b.center);
    sb.Append(" | size " + (hw * 2f).ToString("F3") + " x " + (hh * 2f).ToString("F3") + " m | head->centre " + headDist.ToString("F2") + " m");
    var toPanel = (b.center - main.transform.position).normalized;
    sb.Append(" | off-axis " + UnityEngine.Vector3.Angle(main.transform.forward, toPanel).ToString("F0") + " deg");
    sb.Append(" | below-eye " + (main.transform.position.y - b.center.y).ToString("F2") + " m");
    // texts
    foreach (var t in go.GetComponentsInChildren<TMPro.TMP_Text>(false)) {
        if (!t.enabled || string.IsNullOrEmpty(t.text)) continue;
        float em = t.fontSize * t.transform.lossyScale.y; // world metres per em (UGUI)
        if (t is TMPro.TextMeshPro) em = t.fontSize * 0.1f * t.transform.lossyScale.y;
        float d = UnityEngine.Vector3.Distance(main.transform.position, t.transform.position);
        sb.Append(" || " + t.name + ": \"" + t.text.Replace("\n", " ").Substring(0, UnityEngine.Mathf.Min(40, t.text.Length)) + "\" font=" + (t.font ? t.font.name : "?") + " size=" + t.fontSize.ToString("F0") + " em=" + (em * 1000f).ToString("F1") + "mm dmm=" + (em * 1000f / UnityEngine.Mathf.Max(0.05f, d)).ToString("F0") + (t.isTextOverflowing ? " OVERFLOW" : "") + (t.textInfo != null && t.textInfo.lineCount > 1 ? " lines=" + t.textInfo.lineCount : ""));
    }
}
if (eye) sb.Append(" | eye: " + render(main, name + "_eye"));
sb.Append(" | head " + main.transform.position.ToString("F2") + " t=" + UnityEngine.Time.time.ToString("F0"));
return sb.ToString();
