DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	double doorThickness = 18;
	
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
	// extract model parameters, customizable USER SECTION
	// double tk = 0.0;
	// double sk = 0.0;
	double offset = 0.0;
	double sunkenWidth = 0.0;
	foreach (Par p in parameters)
	{
		if (p.name == "offset") offset = p.value;
		if (p.name == "sunkenWidth") sunkenWidth = p.value;
	}
	double ta = 50.0;
	double sa = offset/2;
	// if((parameters.Find(x=> x.name == "isReversable")).value == 1) {};

	var depth = 9;
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.RectangleOperation(doorFinal,depth, offset);

	DoorResult result = new DoorResult(doorFinal, ta:ta, sa:sa);
	return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)