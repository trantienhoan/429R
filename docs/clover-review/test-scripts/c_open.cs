sb.Append("before{" + State() + " " + Hud() + "}");
if (!Game.Menus.PauseMenu.IsPaused) pm.Pause();
var cam = UnityEngine.Camera.main.transform;
sb.Append(" after{" + State() + "} built=" + G("built") + " parts: " + Parts());
var fwd = UnityEngine.Vector3.ProjectOnPlane(cam.forward, UnityEngine.Vector3.up).normalized;
var d = panel.transform.position - cam.position;
sb.Append(" | ahead=" + UnityEngine.Vector3.Dot(d, fwd).ToString("F3") + "m up=" + d.y.ToString("F3") + "m dist=" + d.magnitude.ToString("F3") + " pageScale=" + Page().localScale.x.ToString("F3"));
return sb.ToString();
