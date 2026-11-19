DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	double doorThickness = 18;
	
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    
	// extract model parameters, customizable USER SECTION
	// double ta = 0.0;
	// double sa = 0.0;
	// double tk = 0.0;
	// double sk = 0.0;
	double a = 70.0;
	double aa = 30.0;
	double minimum = 150.0;
	double limit = 350.0;
	double ad = 6.0;
	
	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a" || p.name == "offset") a = p.value;
		if (p.name == "aa" || p.name == "offset2") aa = p.value;
		if (p.name == "ad" || p.name == "depth") ad = p.value;
	}
	
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
    {
        // print("Part dimension too small")
        return new DoorResult(baseDoor);
    }
	
	//kenarlardan mesafe minimum degerinin altına düstügünde offset2 degerini kullan
	
   var ust = a;
  
	if (aa <= 0) 
	{	
		aa = a;
	}
	if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit) 
	{	
		ust = aa;
		a = aa;
	}
	else if  (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
	{	
		ust = aa;
	}
	else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
	{	
		a = aa;
	}
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.RectangleOperation(doorFinal, ad, a, ust, a, ust);

	DoorResult result = new DoorResult(doorFinal);
	return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)
