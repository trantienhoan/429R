pm.Resume(); sb.Append("after close with Clover off: " + Parts());
S("showClover", true); pm.Pause();
return sb + " | Clover back on: " + Parts() + " " + State();
