dom.SetData("clover_extra_hits", 0);
var a = pm.ExtraButton("Leave the Game", new UnityEngine.Color(0.3f, 0.55f, 0.85f, 1f), () => dom.SetData("clover_extra_hits", (int)dom.GetData("clover_extra_hits") + 1));
var b = pm.ExtraButton("Leave the Fight", new UnityEngine.Color(0.8f, 0.3f, 0.25f, 1f), () => { });
dom.SetData("clover_extra_a", a); dom.SetData("clover_extra_b", b);
return "added " + a.name + ", " + b.name + " | " + Parts();
