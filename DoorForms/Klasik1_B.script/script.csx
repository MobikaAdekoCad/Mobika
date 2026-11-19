// 611_KLASIK1_B

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	// Parameters
	double minimum = 150; // X-Y minimum kenar uzunlugu
	double limit = 250; // X-Y icin kucuk kapak deseni limit degeri
	double a = 65; // Kenardan acili V - ic kenara mesafe
	double aa = 40; // Dar kapaklar icin dis kenardan ic kenara mesafe
	double ad = 6; // Varsa tarama ve varsa acili V derinligi
	double aV = 90; // Acili V uc acisi
	double cT = 6; // Cam yeri kesim bicak capi
	double cW = 20; // Cam yeri tarama bicak capi
	double windowDepthFront = 11; // mm, Cam yeri onden kesim derinligi
	double windowDepthBack = 8; // mm, Cam yeri-fatura derinligi
	double extEdgeVtoolExist = 5; // Dis kenarlarda pah islemi var mi?(Var:Derinlik/Yok:0)
	double edgeCornerRExist = 0; // Dis kenar kose radus var mi?(Var:Yaricap/Yok:0)

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "ad") ad = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "cW") cW = p.value;
		if (p.name == "windowDepthFront") windowDepthFront = p.value;
		if (p.name == "windowDepthBack") windowDepthBack = p.value;
		if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

    var X = S.BaseDoorWidth;
    var Y = S.BaseDoorHeight;

    if (X < minimum || Y < minimum)
        return new DoorResult(baseDoor);

    // Local function to calculate width
	double CalculateWidth(double ang, double d, double tol) => (2.0 * d * System.Math.Tan((ang / 2.0) * (System.Math.PI / 180.0)) - tol);

    // Narrow door offset adjustment
    double ust = a;
    if (aa <= 0) aa = a;

    if (X < limit && Y < limit)
    {
        ust = aa;
        a = aa;
    }
    else if (Y < limit && X > limit)
    {
        ust = aa;
    }
    else if (X < limit && Y > limit)
    {
        a = aa;
    }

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

    var middleVGrooveOffset = edgeSunkenWidth + a;

    var middleVGrooveOpPts = new List<Point3D> {
            new Point3D(middleVGrooveOffset, middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,middleVGrooveOffset,0)
    };

    doorFinal = S.PolylineOperationV2(doorFinal, middleVGrooveOpPts, middleSunkenWidth, ad, "V-Shape", aV, null, false);
    doorFinal = S.PocketOperation(doorFinal, middleVGrooveOpPts, windowDepthFront,false);
    doorFinal = S.AddGlass(doorFinal,windowDepthBack,middleVGrooveOffset);

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)