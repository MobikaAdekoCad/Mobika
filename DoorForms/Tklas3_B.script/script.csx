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
	double sunkenWidth = 0.0;
	foreach (Par p in parameters)
	{
		if (p.name == "offset") offset = p.value;
		if (p.name == "sunkenWidth") sunkenWidth = p.value;
	}
	
	var depth = 14.0;
	var glassDepth = 6;

	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.SunkenFrameOperation(doorFinal,depth, sunkenWidth, offset);
	doorFinal = S.AddGlass(doorFinal,glassDepth, offset-6);
	
	DoorResult result = new DoorResult(doorFinal);
	return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)