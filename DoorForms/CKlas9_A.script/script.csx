// 102_CKLAS2_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 250;
	double a = 70;
	double aa = 30;
	double outerGrooveToolDia = 6;
	double outerGrooveDepth = 3;
	double centerGrooveDist = 10;
	double centerLinesGap = 10;
	double centerLinesPaddingFromPocket = 12;
	double centerLineToolDia = 6;
	double centerLinesDepth = 3;
	double vBitAngle1 = 90;
	double extEdgeRtoolExist = 6;
	double edgeCornerRExist = 3;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "outerGrooveToolDia") outerGrooveToolDia = p.value;
		if (p.name == "outerGrooveDepth") outerGrooveDepth = p.value;
		if (p.name == "vBitAngle1") vBitAngle1 = p.value;
		if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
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

	var doorFinal = S.AdjustEdgeStrips(parameters);

	// Local function to calculate width
	double CalculateWidth(double ang, double d, double tol) => (2.0 * d * System.Math.Tan((ang / 2.0) * (System.Math.PI / 180.0)) - tol);

	double vGrooveWidth = CalculateWidth(vBitAngle1, centerLinesDepth, 0.01);

	double distance = a + outerGrooveToolDia / 2;
	double distance2 = ust + outerGrooveToolDia / 2;

	// left vertical
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, new Point3D(distance, 0, 0), new Point3D(distance, S.BaseDoorHeight, 0), outerGrooveToolDia);
	
	// right vertical
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, new Point3D(S.BaseDoorWidth - distance, 0, 0), new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight, 0), outerGrooveToolDia);

	// bottom horizontal
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, new Point3D(distance, distance2, 0), new Point3D(S.BaseDoorWidth - distance, distance2, 0), outerGrooveToolDia);

	// top horizontal
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, new Point3D(distance, S.BaseDoorHeight - distance2, 0), new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight - distance2, 0), outerGrooveToolDia);
	
	double innerPocketCenterDistance = a + outerGrooveToolDia;
	double outerVGrooveDistance = a + outerGrooveToolDia;

	// Center area calculation logic
	double totalInset = (centerLineToolDia + a + outerGrooveToolDia);
	double innerWidth = S.BaseDoorWidth - (2.0 * (totalInset + centerLinesPaddingFromPocket));
	double minX = totalInset + centerLinesPaddingFromPocket;
	double maxX = S.BaseDoorWidth - totalInset - centerLinesPaddingFromPocket;
	double minY = totalInset + centerLinesPaddingFromPocket;
	double maxY = S.BaseDoorHeight - totalInset - centerLinesPaddingFromPocket;
	
	int lineCount = (int)System.Math.Floor(innerWidth / centerLinesGap);
	double usedWidth = lineCount * centerLinesGap;
	double remainingSpace = innerWidth - usedWidth;
	double startX = minX + (remainingSpace / 2.0);

	for (int i = 0; i <= lineCount; i++)
	{
		double currentX = startX + (i * centerLinesGap);
		if (currentX > maxX + 0.001) break; 
		
		// Corrected line vertexes for the V-Groove operation
		var vLinePoints = new List<Point3D> {
			new Point3D(currentX, minY, 0),
			new Point3D(currentX, maxY, 0)
		};

		// Running both the standard line and the V-Shape profile if needed
		doorFinal = S.LineOperation(doorFinal, centerLinesDepth, vLinePoints[0], vLinePoints[1], centerLineToolDia);
		doorFinal = S.PolylineOperationV2(doorFinal, vLinePoints, vGrooveWidth, centerLinesDepth, "V-Shape", vBitAngle1, null, false);
	}
	
	var innerPocketPtList = new List<Point3D> {
		new Point3D(innerPocketCenterDistance, innerPocketCenterDistance, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance, innerPocketCenterDistance, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance, S.BaseDoorHeight - innerPocketCenterDistance, 0),
		new Point3D(innerPocketCenterDistance, S.BaseDoorHeight - innerPocketCenterDistance, 0),
		new Point3D(innerPocketCenterDistance, innerPocketCenterDistance, 0)
	};	
	
	var outerVGroovePtList = new List<Point3D> {
		new Point3D(outerVGrooveDistance, outerVGrooveDistance, 0),
		new Point3D(S.BaseDoorWidth - outerVGrooveDistance, outerVGrooveDistance, 0),
		new Point3D(S.BaseDoorWidth - outerVGrooveDistance, S.BaseDoorHeight - outerVGrooveDistance, 0),
		new Point3D(outerVGrooveDistance, S.BaseDoorHeight - outerVGrooveDistance, 0),
		new Point3D(outerVGrooveDistance, outerVGrooveDistance, 0)
	};

	doorFinal = S.PolylineOperationV2(doorFinal, innerPocketPtList, vGrooveWidth, centerLinesDepth, "V-Shape", vBitAngle1, null, false);
	doorFinal = S.PolylineOperationV2(doorFinal, outerVGroovePtList, vGrooveWidth, centerLinesDepth, "V-Shape", vBitAngle1, null, false);

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)