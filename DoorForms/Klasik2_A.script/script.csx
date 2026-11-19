// 612_KLASIK2_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	// Parameters
	double a = 70; // Kenardan acili V - ic kenara mesafe
	double aV = 90; // Acili V uc acisi
	double ad = 8; // Varsa tarama ve varsa acili V derinligi
	double h = 25; // Acili V - ic kenardan gobege mesafe
	double g = 100; // Her bir gobek genisligi
	double xMin = 150; // X minimum kenar uzunlugu
	double yMin = 150; // Y minimum kenar uzunlugu
	double cW = 10; // Tarama bicak capi
	double cT = 5; // Ic kose temizleme ve varsa acili V ustu bicak capi
	double extEdgeVtoolExist = 5; // Dis kenarlarda pah islemi var mi?(Var:Derinlik/Yok:0)
	double edgeCornerRExist = 0; // Dis kenar kose radus var mi?(Var:Yaricap/Yok:0)

	foreach (Par p in parameters)
	{
		if (p.name == "a") a = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "ad") ad = p.value;
		if (p.name == "h") h = p.value;
		if (p.name == "g") g = p.value;
		if (p.name == "xMin") xMin = p.value;
		if (p.name == "yMin") yMin = p.value;
		if (p.name == "cW") cW = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

    var X = S.BaseDoorWidth;
    var Y = S.BaseDoorHeight;

    // Local function to calculate width
	double CalculateWidth(double ang, double d, double tol) => (2.0 * d * System.Math.Tan((ang / 2.0) * (System.Math.PI / 180.0)) - tol);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // 1. Corner fillets
    if (edgeCornerRExist > 0)
    {
        double q = Math.Tan(Math.PI / 8.0);
        var bulges = new List<double> { 0, -q, 0 };

        var luc = new List<Point3D> { new Point3D(0, 0, 0), new Point3D(0, edgeCornerRExist, 0), new Point3D(edgeCornerRExist, 0, 0) };
        var ruc = new List<Point3D> { new Point3D(X, 0, 0), new Point3D(X - edgeCornerRExist, 0, 0), new Point3D(X, edgeCornerRExist, 0) };
        var rlc = new List<Point3D> { new Point3D(X, Y, 0), new Point3D(X, Y - edgeCornerRExist, 0), new Point3D(X - edgeCornerRExist, Y, 0) };
        var llc = new List<Point3D> { new Point3D(0, Y, 0), new Point3D(edgeCornerRExist, Y, 0), new Point3D(0, Y - edgeCornerRExist, 0) };

        doorFinal = S.PocketOperation(doorFinal, luc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, ruc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rlc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, llc, doorThickness, false, bulges);
    }


    double centerSunkenWidth = CalculateWidth(aV, ad, 0.01);
    double middleSunkenWidth = centerSunkenWidth;
    double edgeSunkenWidth = CalculateWidth(aV, extEdgeVtoolExist, 0.01);

    // 2. Outer Edge Bevel
    if (extEdgeVtoolExist > 0)
    {
        double outerVWidth = edgeSunkenWidth * 2.0;
        var extGroovePtList = new List<Point3D> {
            new Point3D(0, 0, 0), 
            new Point3D(X, 0, 0),
            new Point3D(X, Y, 0), 
            new Point3D(0, Y, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePtList, outerVWidth, extEdgeVtoolExist, "V-Shape", aV, null, false);
    }

    var middlePocketOffset = edgeSunkenWidth + a + h/2;

    var middlePocketOpPts = new List<Point3D> {
        new Point3D(middlePocketOffset, middlePocketOffset,0),
        new Point3D(X-middlePocketOffset,middlePocketOffset,0),
        new Point3D(X-middlePocketOffset,Y-middlePocketOffset,0),
        new Point3D(middlePocketOffset,Y-middlePocketOffset,0),
        new Point3D(middlePocketOffset,middlePocketOffset,0)
    };

    doorFinal = S.PolylineOperationV2(doorFinal, middlePocketOpPts, h, ad, "Rectangle", 0, null, false);

    var middleVGrooveOffset = edgeSunkenWidth + a;

    var middleVGrooveOpPts = new List<Point3D> {
            new Point3D(middleVGrooveOffset, middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,middleVGrooveOffset,0)
    };

    doorFinal = S.PolylineOperationV2(doorFinal, middleVGrooveOpPts, middleSunkenWidth, ad, "V-Shape", aV, null, false);

    var centerAreaWidth = X - (middlePocketOffset)*2;
    var centerPocketWidth = centerAreaWidth - 2*g;

    //let us say we cant get more than 2 mid blocks, you as AI parametretize it

    var firsthorizontalOffset = middlePocketOffset + g + centerPocketWidth/2;
    var ptlist1 = new List<Point3D> {
        new Point3D(firsthorizontalOffset, middlePocketOffset+h/2),
        new Point3D(firsthorizontalOffset, Y- (middlePocketOffset+h/2))
    };

    doorFinal = S.PolylineOperationV2(doorFinal, ptlist1, 100, ad, "Rectangle", 0, null, false);

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)