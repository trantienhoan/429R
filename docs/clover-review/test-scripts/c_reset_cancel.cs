var rp = (UnityEngine.GameObject)PG("resetConfirmPanel");
Click(((UnityEngine.UI.Button)PG("resetCancelButton")).gameObject);
return "Cancel pressed: reset open=" + rp.activeSelf + " " + State();
