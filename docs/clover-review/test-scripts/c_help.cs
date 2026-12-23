Click(Key("Settings/Help"));
var helpText = (TMPro.TMP_Text)G("helpText"); var tip = (TMPro.TMP_Text)G("tip");
sb.Append("help shown: " + Parts() + " text='" + helpText.text + "' original tip='" + tip.text + "'");
return sb.ToString();
