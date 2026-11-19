DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	double doorThickness = 18;
	
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    
	// extract model parameters, customizable USER SECTION
	// double ta = 0.0;
	// double sa = 0.0;
	// double tk = 0.0;
	// double sk = 0.0;
	double offset = 0.0;
	double offset2 = 0.0;
	double minimum = 150.0;
	double limit = 350.0;
	double depthGR = 3.0;
	double depthSV = 5.0;
	double distance1 = 26.0;
	double frameThickness = 6.0;
	double sunkenWidth = 5.0;
	
	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		// if (p.name == "limit") limit = p.value;
		if (p.name == "offset") offset = p.value;
		if (p.name == "offset2") offset2 = p.value;
		if (p.name == "depthGR") depthGR = p.value;
		if (p.name == "depthSV") depthSV = p.value;
		if (p.name == "distance1") distance1 = p.value;
		if (p.name == "frameThickness") frameThickness = p.value;
		if (p.name == "sunkenWidth") sunkenWidth = p.value;
	}

	var depth = 14.0;
	var glassDepth = 6;
	
	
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

	//DIS KANAL
    // var p1 = new Point3D(offset, ust, 0);
    // var p2 = new Point3D(S.BaseDoorWidth - offset, S.BaseDoorHeight - ust, 0);
	var p1 = new Point3D(offset, offset, 0);
    var p2 = new Point3D(S.BaseDoorWidth - offset, S.BaseDoorHeight - offset, 0);
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.FrameOperation(doorFinal, depthGR, p1, p2, frameThickness);
	
	doorFinal = S.SunkenFrameOperation(doorFinal,depthSV, sunkenWidth, (offset + distance1));
	
	depth = 19.0;
	var doorV1 = S.RectangleOperation(doorFinal, depth, offset+sunkenWidth,offset+sunkenWidth,offset+sunkenWidth,offset+sunkenWidth);
	doorFinal = S.AddGlass(doorV1,glassDepth, offset+sunkenWidth-6);
	
	DoorResult result = new DoorResult(doorFinal);
	return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)