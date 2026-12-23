var a = (UnityEngine.UI.Button)dom.GetData("clover_extra_a"); var b = (UnityEngine.UI.Button)dom.GetData("clover_extra_b");
UnityEngine.Object.Destroy(a.gameObject); UnityEngine.Object.Destroy(b.gameObject);
return "owner destroyed both";
