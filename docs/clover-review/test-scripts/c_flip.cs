var img = (UnityEngine.UI.RawImage)G("knight"); var front = (UnityEngine.Texture2D)G("front");
sb.Append("start=" + img.texture.name);
Click(Key("Home/Knight")); sb.Append(" | knight clicked -> " + img.texture.name);
Click(Key("Home/My Knight")); sb.Append(" | My Knight -> " + img.texture.name);
return sb.ToString();
