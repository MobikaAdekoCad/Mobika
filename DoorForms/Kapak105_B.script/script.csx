DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	double doorThickness = 18;
	
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    // double X = S.BaseDoorWidth
    // double Y = S.BaseDoorHeight
	// extract model parameters, customizable USER SECTION
	// double ta = 0.0;
	// double sa = 0.0;
	// double tk = 0.0;
	// double sk = 0.0;
	double offset = 0.0;
	double offset2 = 0.0;
	double minimum = 150.0;
	double limit = 350.0;
	double depth = 3.0;
	double lineWidth = 6.0;
	var glassDepth = 6;
	
	
	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "offset") offset = p.value;
		if (p.name == "offset2") offset2 = p.value;
		if (p.name == "depth") depth = p.value;
		if (p.name == "lineWidth") lineWidth = p.value;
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

	//sag sol kanallar
	var p1 = new Point3D(offset+lineWidth/2, 0, 0);
	var p2 = new Point3D(offset+lineWidth/2, S.BaseDoorHeight, 0);
	
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	p1 = new Point3D(S.BaseDoorWidth-offset-lineWidth/2, 0, 0);
	p2 = new Point3D(S.BaseDoorWidth-offset-lineWidth/2, S.BaseDoorHeight, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	//alt ust kanallar
	p1 = new Point3D(offset+lineWidth/2, ust+lineWidth/2, 0);
	p2 = new Point3D(S.BaseDoorWidth-offset-lineWidth/2, ust+lineWidth/2, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	p1 = new Point3D(offset+lineWidth/2, S.BaseDoorHeight-ust-lineWidth/2, 0);
	p2 = new Point3D(S.BaseDoorWidth-offset-lineWidth/2, S.BaseDoorHeight-ust-lineWidth/2, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	depth = 19.0;
	var doorV1 = S.RectangleOperation(doorFinal, depth, offset+lineWidth/2,ust+lineWidth/2,offset+lineWidth/2,ust+lineWidth/2);
	doorFinal = S.AddGlass(doorV1,glassDepth, offset-3);
	
	var __result = new List<Brep> { doorFinal }; DoorResult result = new DoorResult(__result);
	return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)