var k = Key("Home/Resume").transform;
foreach (var g in k.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) sb.Append(g.name + " a=" + g.color.a + " cullT=" + g.canvasRenderer.cullTransparentMesh + " cull=" + g.canvasRenderer.cull + " depth=" + g.depth + " rt=" + g.raycastTarget + "; ");
var mkg = ((Clover429.CloverKnight)G("miniature")).GetComponent<UnityEngine.UI.Graphic>();
sb.Append(" | knightArea cullT=" + mkg.canvasRenderer.cullTransparentMesh + " depth=" + mkg.depth);
return sb.ToString();
