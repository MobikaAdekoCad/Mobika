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
	double windowDepthBack = 6.0;
	
	
	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a" || p.name == "offset") offset = p.value;
		if (p.name == "aa" || p.name == "offset2") offset2 = p.value;
		if (p.name == "depth") depth = p.value;
		if (p.name == "windowDepthBack") windowDepthBack = p.value;
	}
	
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
    {
        // print("Part dimension too small")
        return new DoorResult(S.AdjustEdgeStrips(parameters));
    }

	var doorParts = S.AdjustEdgeStrips(parameters);
	depth = 19.0;
	var doorV1 = S.RectangleOperation(doorParts, depth, offset, offset, offset, offset);
	var doorFinal = S.AddGlass(doorV1, windowDepthBack, offset - 6);

	return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)