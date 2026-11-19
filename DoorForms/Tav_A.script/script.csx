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
	double lineWidth = 0.0;
	foreach (Par p in parameters)
	{
		if (p.name == "offset") offset = p.value;
		if (p.name == "lineWidth") lineWidth = p.value;
	}
	
	var depth = 3;

	var p1 = new Point3D(offset, 0, 0);
	var p2 = new Point3D(offset, S.BaseDoorHeight, 0);
	var doorFinal = S.AdjustEdgeStrips(parameters);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	p1 = new Point3D(S.BaseDoorWidth - offset, 0, 0);
	p2 = new Point3D(S.BaseDoorWidth - offset, S.BaseDoorHeight, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	p1 = new Point3D(0, offset, 0);
	p2 = new Point3D(S.BaseDoorWidth, offset, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	p1 = new Point3D(0, S.BaseDoorHeight - offset, 0);
	p2 = new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - offset, 0);
	doorFinal = S.LineOperation(doorFinal, depth, p1, p2, lineWidth);
	
	return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)