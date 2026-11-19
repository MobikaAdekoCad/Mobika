DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	double doorThickness = 18;
	
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    
	// extract model parameters, customizable USER SECTION
	
	// double ta = 35.0;
	// double sa = offset/2;
	// double sk = 0.0;
	// double tk = 0.0;

	double offset = 0.0;
	double offset2 = 0.0;
	double minimum = 150.0;
	double limit = 350.0;
	double glassDepth = 6;
	
	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a" || p.name == "offset") offset = p.value;
		if (p.name == "aa" || p.name == "offset2") offset2 = p.value;
		if (p.name == "glassDepth" || p.name == "windowDepthBack") glassDepth = p.value;
	}

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
    {
        // print("Part dimension too small")
        return new DoorResult(baseDoor);
    }
	
	//kenarlardan mesafe minimum degerinin altına düstügünde offset2 degerini kullan
	
   var ust = offset;
  
	if (offset2 <= 0) 
	{	
		offset2 = offset;
	}
	if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit) 
	{	
		ust = offset2;
		offset = offset2;
	}
	else if  (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
	{	
		ust = offset2;
	}
	else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
	{	
		offset = offset2;
	}
	
	var depth = 19.0;
	var doorParts = S.AdjustEdgeStrips(parameters);
	var doorV1 = S.RectangleOperation(doorParts, depth, offset, ust, offset, ust);
	var doorFinal = S.AddGlass(doorV1, glassDepth, offset - 6);

	return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)