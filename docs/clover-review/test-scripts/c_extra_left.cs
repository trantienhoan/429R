int keys = 0; foreach (UnityEngine.Transform t in Page().Find("Home")) if (t.name.StartsWith("Extra ")) keys++;
return "extra keys left=" + keys + " tracked=" + ((System.Collections.IList)G("extras")).Count + " title y=" + ((UnityEngine.RectTransform)G("title")).anchoredPosition.y + " | " + Parts();
