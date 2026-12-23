var d2 = System.AppDomain.CurrentDomain;
return (string)d2.GetData("k_log") + " maxNod=" + ((float)(d2.GetData("k_nod") ?? 0f)).ToString("F1") + " deg";
