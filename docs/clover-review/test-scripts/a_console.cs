var logEntries = System.Type.GetType("UnityEditor.LogEntries, UnityEditor");
var getCount = logEntries.GetMethod("GetCountsByType", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
var args = new object[] { 0, 0, 0 }; getCount.Invoke(null, args);
return "errors=" + args[0] + " warnings=" + args[1] + " logs=" + args[2];
