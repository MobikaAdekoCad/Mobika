// 104__CKLAS4_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 250;
	double a = 70;
	double aa = 30;
	double ad = 6;
	double aV = 120;
	double cT = 6;
	double extEdgeRtoolExist = 6;
	double topGrooveExist = 2;
	double edgeCornerRExist = 3;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "ad") ad = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
		if (p.name == "topGrooveExist") topGrooveExist = p.value;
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

	double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
	if (S.BaseDoorWidth < 2 * a + 2 * sunkenWidth || S.BaseDoorHeight < 2 * ust + 2 * sunkenWidth)
		return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

	if (topGrooveExist > 0 && cT > 0)
	{
		double distance = a + cT / 2;
		double distance2 = ust + cT / 2;

		var p1 = new Point3D(distance, 0, 0);
		var p2 = new Point3D(distance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(S.BaseDoorWidth - distance, 0, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(distance, distance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, distance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(distance, S.BaseDoorHeight - distance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight - distance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);
	}

	if (ad > 0)
	{
		doorFinal = S.SunkenFrameByAngleOperation(doorFinal, ad, aV, a, ust, a, ust);
		doorFinal = S.RectangleOperation(doorFinal, ad, a + sunkenWidth, ust + sunkenWidth, a + sunkenWidth, ust + sunkenWidth);
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)