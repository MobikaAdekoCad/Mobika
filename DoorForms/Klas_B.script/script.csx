// 113_KLAS_B

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 350;
	double g = 40;
	double h = 40;
	double ad = 6;
	double aV = 90;
	double cW = 20;
	double cT = 10;
	double windowDepthFront = 12;
	double windowDepthBack = 6;
	double extEdgeVtoolExist = 0;
	double edgeCornerRExist = 3;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "g") g = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "cW") cW = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "windowDepthFront") windowDepthFront = p.value;
		if (p.name == "windowDepthBack") windowDepthBack = p.value;
		if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

	double offset = 5;
	double notchWidth = 2.5;
	double notchDepth = 2.5;
	double sunkenDepth1 = 2.5;
	double sunkenDepth2 = 5;

	double sunkenWidth1 = sunkenDepth1 * Math.Tan((Math.PI * aV / 180.0) / 2.0);
	double sunkenWidth2 = sunkenDepth2 * Math.Tan((Math.PI * aV / 180.0) / 2.0);
	double lineDepth = notchDepth / 2;
	double lineWidth = 2 * lineDepth * Math.Tan((Math.PI * aV / 180.0) / 2.0);

	Func<double, double, List<Point3D>> rectanglePoints = (offsetX, offsetY) => new List<Point3D>
	{
		new Point3D(offsetX, offsetY, 0),
		new Point3D(S.BaseDoorWidth - offsetX, offsetY, 0),
		new Point3D(S.BaseDoorWidth - offsetX, S.BaseDoorHeight - offsetY, 0),
		new Point3D(offsetX, S.BaseDoorHeight - offsetY, 0)
	};

	var doorFinal = S.AdjustEdgeStrips(parameters);

	double firstNotchOffset = offset + sunkenWidth1 + notchWidth + g + sunkenWidth2;
	if (firstNotchOffset > 0 && S.BaseDoorWidth > 2 * firstNotchOffset && S.BaseDoorHeight > 2 * firstNotchOffset)
	{
		doorFinal = S.PocketOperation(doorFinal, rectanglePoints(firstNotchOffset, firstNotchOffset), notchDepth / 2 + sunkenDepth2);
	}

	double glassOffset = offset + sunkenWidth1 + notchWidth + g + sunkenWidth2 + 2 * notchWidth + sunkenWidth1;
	if (glassOffset > 0 && glassOffset > cW / 2 && S.BaseDoorWidth > 2 * glassOffset && S.BaseDoorHeight > 2 * glassOffset)
	{
		if (windowDepthFront > 0)
		{
			doorFinal = S.PocketOperation(doorFinal, rectanglePoints(glassOffset, glassOffset), windowDepthFront);
		}

		if (windowDepthBack > 0)
		{
            doorFinal = S.AddGlass(doorFinal, windowDepthBack, glassOffset - cW / 2);
		}
	}

	double firstFrameOffset = offset + sunkenWidth1 + notchWidth + g;
	if (firstFrameOffset > 0 && S.BaseDoorWidth > 2 * firstFrameOffset && S.BaseDoorHeight > 2 * firstFrameOffset)
	{
		doorFinal = S.SunkenFrameByAngleOperation(doorFinal, sunkenDepth2, aV, firstFrameOffset, firstFrameOffset, firstFrameOffset, firstFrameOffset);

		if (lineWidth > 0)
		{
			doorFinal = S.PolylineOperationV2(doorFinal, new List<Point3D> { new Point3D(firstFrameOffset, 0, 0), new Point3D(firstFrameOffset, firstFrameOffset, 0) }, lineWidth, lineDepth, "V-Shape", aV);
			doorFinal = S.PolylineOperationV2(doorFinal, new List<Point3D> { new Point3D(S.BaseDoorWidth - firstFrameOffset, 0, 0), new Point3D(S.BaseDoorWidth - firstFrameOffset, firstFrameOffset, 0) }, lineWidth, lineDepth, "V-Shape", aV);
			doorFinal = S.PolylineOperationV2(doorFinal, new List<Point3D> { new Point3D(firstFrameOffset, S.BaseDoorHeight, 0), new Point3D(firstFrameOffset, S.BaseDoorHeight - firstFrameOffset, 0) }, lineWidth, lineDepth, "V-Shape", aV);
			doorFinal = S.PolylineOperationV2(doorFinal, new List<Point3D> { new Point3D(S.BaseDoorWidth - firstFrameOffset, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth - firstFrameOffset, S.BaseDoorHeight - firstFrameOffset, 0) }, lineWidth, lineDepth, "V-Shape", aV);
		}
	}

	double secondFrameOffset = offset + sunkenWidth1 + notchWidth + g + sunkenWidth2 + 2 * notchWidth;
	if (secondFrameOffset > 0 && S.BaseDoorWidth > 2 * secondFrameOffset && S.BaseDoorHeight > 2 * secondFrameOffset)
	{
		doorFinal = S.SunkenFrameByAngleOperation(doorFinal, sunkenDepth1, aV, secondFrameOffset, secondFrameOffset, secondFrameOffset, secondFrameOffset);
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)