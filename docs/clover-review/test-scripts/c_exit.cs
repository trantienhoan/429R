var rest = (UnityEngine.UI.Button)PG("restButton");
Click(Key("Home/Rest & Exit"));
sb.Append("label='" + ((TMPro.TMP_Text)G("exitLabel")).text + "' quit open=" + ((UnityEngine.GameObject)PG("quitPanel")).activeSelf + " restShown=" + rest.gameObject.activeSelf + " msg='" + ((UnityEngine.GameObject)PG("quitPanel")).transform.Find("Message").GetComponent<TMPro.TMP_Text>().text.Replace("\n", " / ") + "' " + State());
return sb.ToString();
