// 114_No3_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 350;
	double a = 60;
	double aa = 30;
	double aV = 120;
	double b = 2;
	double extGrooveExist = 2;
	double extEdgeVtoolExist = 0;
	double edgeCornerRExist = 3;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "b") b = p.value;
		if (p.name == "extGrooveExist") extGrooveExist = p.value;
		if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

	double ust = a;
	if (aa <= 0) aa = a;

	if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit)
	{
		ust = aa;
		a = aa;
	}
	else if (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
	{
		ust = aa;
	}
	else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
	{
		a = aa;
	}

	double lineWidth = Math.Max(extGrooveExist * 2, 0.1);
	double vGrooveWidth = (extGrooveExist > 0 && aV > 0) ? 2 * extGrooveExist * Math.Tan((Math.PI * aV / 180.0) / 2.0) : 0;

	Func<double, double, List<Point3D>> rectanglePath = (offsetX, offsetY) => new List<Point3D>
	{
		new Point3D(offsetX, offsetY, 0),
		new Point3D(S.BaseDoorWidth - offsetX, offsetY, 0),
		new Point3D(S.BaseDoorWidth - offsetX, S.BaseDoorHeight - offsetY, 0),
		new Point3D(offsetX, S.BaseDoorHeight - offsetY, 0),
		new Point3D(offsetX, offsetY, 0)
	};

	var doorFinal = S.AdjustEdgeStrips(parameters);

	if (extGrooveExist > 0)
	{
		doorFinal = S.LineOperation(doorFinal, extGrooveExist, new Point3D(a, 0, 0), new Point3D(a, S.BaseDoorHeight, 0), lineWidth);
		doorFinal = S.LineOperation(doorFinal, extGrooveExist, new Point3D(S.BaseDoorWidth - a, 0, 0), new Point3D(S.BaseDoorWidth - a, S.BaseDoorHeight, 0), lineWidth);
	}

	if (extGrooveExist > 0 && vGrooveWidth > 0)
	{
		double offsetX = a + b;
		double offsetY = ust + b;
		if (offsetX > 0 && offsetY > 0 && S.BaseDoorWidth > 2 * offsetX && S.BaseDoorHeight > 2 * offsetY)
		{
			doorFinal = S.PolylineOperationV2(doorFinal, rectanglePath(offsetX, offsetY), vGrooveWidth, extGrooveExist, "V-Shape", aV);
		}
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)