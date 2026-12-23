var head = UnityEngine.Camera.main.transform;
var cube = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
cube.name = "Clover Test Target"; UnityEngine.Object.Destroy(cube.GetComponent<UnityEngine.Collider>());
var fwd = UnityEngine.Vector3.ProjectOnPlane(head.forward, UnityEngine.Vector3.up).normalized;
cube.transform.position = head.position + fwd * 2.2f + UnityEngine.Vector3.down * 0.5f; cube.transform.localScale = UnityEngine.Vector3.one * 0.4f;
var pages = new System.Collections.Generic.List<Game.Menus.TutorialNotice.Page> {
  new Game.Menus.TutorialNotice.Page("THE BACK ROAD", "Something big is coming for you. RUN down the green road!\nThe road carries you. Swing your arms or push the stick to go faster. No teleport here.\nBarrels block the way. Candies make you faster and give points.", null),
  new Game.Menus.TutorialNotice.Page("THIS IS YOUR ENEMY!", "Punch it, or throw stuff at it.", null, cube.transform),
  new Game.Menus.TutorialNotice.Page("WORKING SITE", "Love u! I'll finish it soon.", null),
  new Game.Menus.TutorialNotice.Page("GLOVES!", "", null),
};
tn.Show(pages, "Pull a trigger to go");
return "shown pages=" + pages.Count + " showing=" + tn.IsShowing;
