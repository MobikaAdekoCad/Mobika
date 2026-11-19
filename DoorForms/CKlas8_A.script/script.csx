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
	double vBitAngle2 = 120;
	double pocketToolDia = 20;
	double pocketDepth = 6;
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
		if (p.name == "vBitAngle2") vBitAngle2 = p.value;
		if (p.name == "pocketToolDia") pocketToolDia = p.value;
		if (p.name == "pocketDepth") pocketDepth = p.value;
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


	double CalculateWidth(double a, double d, double tol) => (2 * d * System.Math.Tan((a / 2) * (System.Math.PI / 180)) - 0.01);

	double distance = a + outerGrooveToolDia / 2;
	double distance2 = ust + outerGrooveToolDia / 2;
	double distance3 = ust + outerGrooveToolDia / 2 + pocketToolDia;

	// left vertical
	var p1 = new Point3D(distance, 0, 0);
	var p2 = new Point3D(distance, S.BaseDoorHeight, 0);
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, p1, p2, outerGrooveToolDia);
	
	// right vertical
	p1 = new Point3D(S.BaseDoorWidth - distance, 0, 0);
	p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight, 0);
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, p1, p2, outerGrooveToolDia);

	// bottom horizontal
	p1 = new Point3D(distance, distance2, 0);
	p2 = new Point3D(S.BaseDoorWidth - distance, distance2, 0);
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, p1, p2, outerGrooveToolDia);

	// top horizontal
	p1 = new Point3D(distance, S.BaseDoorHeight - distance2, 0);
	p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight - distance2, 0);
	doorFinal = S.LineOperation(doorFinal, outerGrooveDepth, p1, p2, outerGrooveToolDia);
	
	double innerPocketCenterDistance = a + outerGrooveToolDia + pocketToolDia / 2;
	double outerVGrooveDistance = a + outerGrooveToolDia;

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

	
	// Calculate the inset from the door edge to the start of the center area
	double totalInset = (pocketToolDia + a + outerGrooveToolDia);
	double innerWidth = S.BaseDoorWidth - (2.0 * (totalInset + centerLinesPaddingFromPocket));
	double innerHeight = S.BaseDoorHeight - (2.0 * (totalInset + centerLinesPaddingFromPocket));

	// Coordinates for the boundary of the center area
	double minX = totalInset + centerLinesPaddingFromPocket;
	double maxX = S.BaseDoorWidth - totalInset - centerLinesPaddingFromPocket;
	double minY = totalInset + centerLinesPaddingFromPocket;
	double maxY = S.BaseDoorHeight - totalInset - centerLinesPaddingFromPocket;
	
	// Determine how many gaps fit
	int lineCount = (int)System.Math.Floor(innerWidth / centerLinesGap);

	// Calculate the actual used width to center it
	double usedWidth = lineCount * centerLinesGap;
	double remainingSpace = innerWidth - usedWidth;
	double startX = minX + (remainingSpace / 2.0);

	for (int i = 0; i <= lineCount; i++)
	{
		double currentX = startX + (i * centerLinesGap);
		if (currentX > maxX + 0.001) break; // Small epsilon for float safety

		doorFinal = S.LineOperation(doorFinal, centerLinesDepth, new Point3D(currentX, minY, 0), new Point3D(currentX, maxY, 0), centerLineToolDia);
	};
	
	var centerSurroundingGroove = new List<Point3D> {
		new Point3D(totalInset+centerGrooveDist,totalInset+centerGrooveDist,0),
		new Point3D(S.BaseDoorWidth-totalInset-centerGrooveDist,totalInset+centerGrooveDist,0),
		new Point3D(S.BaseDoorWidth-totalInset-centerGrooveDist,S.BaseDoorHeight-totalInset-centerGrooveDist,0),
		new Point3D(totalInset,S.BaseDoorHeight-totalInset-centerGrooveDist,0),
		new Point3D(totalInset,totalInset,0)		
	};
	
	var centerSideGroovePtList = new List<Point3D> {
		new Point3D(innerPocketCenterDistance+pocketToolDia/2,innerPocketCenterDistance+pocketToolDia/2, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance-pocketToolDia/2, innerPocketCenterDistance+pocketToolDia/2, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance-pocketToolDia/2, S.BaseDoorHeight - innerPocketCenterDistance-pocketToolDia/2, 0),
		new Point3D(innerPocketCenterDistance+pocketToolDia/2, S.BaseDoorHeight - innerPocketCenterDistance-pocketToolDia/2, 0),
		new Point3D(innerPocketCenterDistance+pocketToolDia/2, innerPocketCenterDistance+pocketToolDia/2, 0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerPocketPtList, pocketToolDia, pocketDepth, "Rectangle");
	doorFinal = S.PolylineOperationV2(doorFinal, centerSideGroovePtList, centerLineToolDia, centerLinesDepth, "Rectangle");
	doorFinal = S.PolylineOperationV2(doorFinal, outerVGroovePtList, CalculateWidth(vBitAngle1, pocketDepth, 0.01), pocketDepth, "V-Shape", vBitAngle1, null, false);

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)