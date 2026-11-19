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
	double frameThickness = 0.0;
	foreach (Par p in parameters)
	{
		if (p.name == "offset") offset = p.value;
		if (p.name == "frameThickness") frameThickness = p.value;
	}

	var depth = 3.0;
	var glassDepth = 6;
	
	var p1 = new Point3D(offset, offset, 0);
	var p2 = new Point3D(S.BaseDoorWidth - offset, S.BaseDoorHeight - offset, 0);
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.FrameOperation(doorFinal, depth, p1, p2, frameThickness);
	
	depth = 19.0;
	var doorV1 = S.RectangleOperation(doorFinal,depth, offset+frameThickness);
	doorFinal = S.AddGlass(doorV1,glassDepth, offset + frameThickness-6);
	
	return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)