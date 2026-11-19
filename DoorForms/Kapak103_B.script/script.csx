// 111_KAPAK103_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 350;
	double edgeGrooveExist = 6;
	double edgeGrooveWid = 10;
	double innerGrooveDep = 3;
	double innerPocketStartDistance = 60;
	double outerVBitAngle = 90;
	double innerVBitAngle = 90;
	double glassDepthFront = 10;
	double glassDepthBack = 10;
	double glassBackXOffset = 10;
	double edgeCornerRExist = 3;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "edgeGrooveWid") edgeGrooveWid = p.value;
		if (p.name == "edgeGrooveExist") edgeGrooveExist = p.value;
		if (p.name == "innerGrooveDep") innerGrooveDep = p.value;
		if (p.name == "innerPocketStartDistance") innerPocketStartDistance = p.value;
		if (p.name == "outerVBitAngle") outerVBitAngle = p.value;
		if (p.name == "innerVBitAngle") innerVBitAngle = p.value;
		if (p.name == "glassDepthFront") glassDepthFront = p.value;
		if (p.name == "glassDepthBack") glassDepthBack = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

	// Local function to calculate width
	double CalculateWidth(double ang, double d, double tol) => (2.0 * d * System.Math.Tan((ang / 2.0) * (System.Math.PI / 180.0)) - tol);

	var doorFinal = S.AdjustEdgeStrips(parameters);

	double innerGrooveWid = CalculateWidth(innerVBitAngle, innerGrooveDep, 0.01);
	
	var innerLeftGroovePtList = new List<Point3D> {
		new Point3D(innerPocketStartDistance,edgeGrooveWid,0),
		new Point3D(innerPocketStartDistance,S.BaseDoorHeight-edgeGrooveWid,0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerLeftGroovePtList, innerGrooveWid, innerGrooveDep, "V-Shape", innerVBitAngle, null, false);

	var innerRightGroovePtList = new List<Point3D> {
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,edgeGrooveWid,0),
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,S.BaseDoorHeight-edgeGrooveWid,0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerRightGroovePtList, innerGrooveWid, innerGrooveDep, "V-Shape", innerVBitAngle, null, false);
	
	var innerTopGroovePtList = new List<Point3D> {
		new Point3D(innerPocketStartDistance,S.BaseDoorHeight-innerPocketStartDistance,0),
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,S.BaseDoorHeight-innerPocketStartDistance,0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerTopGroovePtList, innerGrooveWid, innerGrooveDep, "V-Shape", innerVBitAngle, null, false);
	
	var innerBottomGroovePtList = new List<Point3D> {
		new Point3D(innerPocketStartDistance,innerPocketStartDistance,0),
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,innerPocketStartDistance,0)
	};
	
	doorFinal = S.PolylineOperationV2(doorFinal, innerBottomGroovePtList, innerGrooveWid, innerGrooveDep, "V-Shape", innerVBitAngle, null, false);
	

	var innerPocketPtList = new List<Point3D> {
		new Point3D(innerPocketStartDistance,innerPocketStartDistance,0),
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,innerPocketStartDistance,0),
		new Point3D(S.BaseDoorWidth-innerPocketStartDistance,S.BaseDoorHeight-innerPocketStartDistance,0),
		new Point3D(innerPocketStartDistance,S.BaseDoorHeight-innerPocketStartDistance,0),
		new Point3D(innerPocketStartDistance,innerPocketStartDistance,0),
	};
	
	doorFinal = S.PocketOperation(baseDoor, innerPocketPtList, glassDepthFront, false);
	doorFinal = S.AddGlass(doorFinal, glassDepthBack, innerPocketStartDistance-glassBackXOffset);
	
	if (edgeGrooveExist > 0) {
		var edgeGroovePtList = new List<Point3D> {
			new Point3D(edgeGrooveWid/2,edgeGrooveWid/2,0),
			new Point3D(S.BaseDoorWidth-edgeGrooveWid/2,edgeGrooveWid/2,0),
			new Point3D(S.BaseDoorWidth-edgeGrooveWid/2,S.BaseDoorHeight-edgeGrooveWid/2,0),
			new Point3D(edgeGrooveWid/2,S.BaseDoorHeight-edgeGrooveWid/2,0),
			new Point3D(edgeGrooveWid/2,edgeGrooveWid/2,0)
		};
		var edgeVGroovePtList = new List<Point3D> {
			new Point3D(edgeGrooveWid,edgeGrooveWid,0),
			new Point3D(S.BaseDoorWidth-edgeGrooveWid,edgeGrooveWid,0),
			new Point3D(S.BaseDoorWidth-edgeGrooveWid,S.BaseDoorHeight-edgeGrooveWid,0),
			new Point3D(edgeGrooveWid,S.BaseDoorHeight-edgeGrooveWid,0),
			new Point3D(edgeGrooveWid,edgeGrooveWid,0)
		};
		
		var outerVBitWidth = CalculateWidth(outerVBitAngle, edgeGrooveExist, 0.01);
		
		doorFinal = S.PolylineOperationV2(doorFinal, edgeGroovePtList, edgeGrooveWid, edgeGrooveExist, "Rectangle", 0, null, false);
		doorFinal = S.PolylineOperationV2(doorFinal, edgeVGroovePtList, outerVBitWidth, edgeGrooveExist, "V-Shape", outerVBitAngle, null, false);
	};

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)