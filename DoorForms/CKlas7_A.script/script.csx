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
	double vBitAngle = 120;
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
		if (p.name == "vBitAngle") vBitAngle = p.value;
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

	var vGroovePtList = new List<Point3D> {
		new Point3D(innerPocketCenterDistance+pocketToolDia/2,innerPocketCenterDistance+pocketToolDia/2, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance-pocketToolDia/2, innerPocketCenterDistance+pocketToolDia/2, 0),
		new Point3D(S.BaseDoorWidth - innerPocketCenterDistance-pocketToolDia/2, S.BaseDoorHeight - innerPocketCenterDistance-pocketToolDia/2, 0),
		new Point3D(innerPocketCenterDistance+pocketToolDia/2, S.BaseDoorHeight - innerPocketCenterDistance-pocketToolDia/2, 0),
		new Point3D(innerPocketCenterDistance+pocketToolDia/2, innerPocketCenterDistance+pocketToolDia/2, 0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerPocketPtList, pocketToolDia, pocketDepth-0.01, "Rectangle");
	doorFinal = S.PolylineOperationV2(doorFinal, vGroovePtList, 20.78, pocketDepth, "V-Shape", vBitAngle, null, false);	
	doorFinal = S.PolylineOperationV2(doorFinal, outerVGroovePtList, 11.99, pocketDepth, "V-Shape", 90, null, false);

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)