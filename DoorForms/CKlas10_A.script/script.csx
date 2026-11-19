// 115_CKLAS10_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 350;
	double a = 65;
	double aa = 30;
	double cT = 6;
	double gaps = 70;
	double topGrooveExist = 2;
	double extEdgeRtoolExist = 0;
	double edgeCornerRExist = 2;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "gaps") gaps = p.value;
		if (p.name == "topGrooveExist") topGrooveExist = p.value;
		if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

	double intGrooveExist = 1;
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

	var doorFinal = S.AdjustEdgeStrips(parameters);

	if (topGrooveExist > 0 && cT > 0)
	{
		double distance = a + cT / 2;
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, new Point3D(distance, 0, 0), new Point3D(distance, S.BaseDoorHeight, 0), cT);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, new Point3D(S.BaseDoorWidth - distance, 0, 0), new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight, 0), cT);
	}

	if (intGrooveExist > 0 && gaps > 0 && cT > 0)
	{
		double gobekGenislik = S.BaseDoorHeight;
		int stepX = (int)Math.Floor(gobekGenislik / gaps);
		if (((gobekGenislik / gaps) - stepX) >= 0.5)
		{
			stepX++;
		}

		if (stepX > 0)
		{
			double aprxGaps = gobekGenislik / stepX;
			double startY = aprxGaps;
			double offset = a;
			double lineDepth = topGrooveExist;

			for (int i = 0; i <= stepX - 2; i++)
			{
				double y = startY + i * aprxGaps;
				doorFinal = S.LineOperation(
					doorFinal,
					lineDepth,
					new Point3D(offset + cT / 2, y, 0),
					new Point3D(S.BaseDoorWidth - (offset + cT / 2), y, 0),
					cT);
			}
		}
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)