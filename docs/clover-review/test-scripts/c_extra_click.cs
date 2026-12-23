var key = Page().Find("Home/Extra Leave the Game").gameObject;
Click(key);
return "clicked once -> owner's action ran " + dom.GetData("clover_extra_hits") + " time(s); " + State();
