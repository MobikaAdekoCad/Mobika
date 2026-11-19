// 610_KARYA_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Parameters
    double minimum = 150; 
    double limit = 250; 
    double a = 60; 
    double aa = 40; 
    double aV = 120; 
    double ad = 6; 
    double h = 30; 
    double cW = 20; 
    double cT = 5; 
    double extEdgeVtoolExist = 4; 
    double edgeCornerRExist = 0; 

    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "h") h = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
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

    var middlePocketOffset = edgeSunkenWidth + a + h/2;

    var middlePocketOpPts = new List<Point3D> {
        new Point3D(middlePocketOffset, middlePocketOffset,0),
        new Point3D(X-middlePocketOffset,middlePocketOffset,0),
        new Point3D(X-middlePocketOffset,Y-middlePocketOffset,0),
        new Point3D(middlePocketOffset,Y-middlePocketOffset,0),
        new Point3D(middlePocketOffset,middlePocketOffset,0)
    };

    doorFinal = S.PolylineOperationV2(doorFinal, middlePocketOpPts, h, ad-0.01, "Rectangle", 0, null, false);

    var middleVGrooveOffset = edgeSunkenWidth + a;

    var middleVGrooveOpPts = new List<Point3D> {
            new Point3D(middleVGrooveOffset, middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,middleVGrooveOffset,0),
            new Point3D(X-middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,Y-middleVGrooveOffset,0),
            new Point3D(middleVGrooveOffset,middleVGrooveOffset,0)
    };

    doorFinal = S.PolylineOperationV2(doorFinal, middleVGrooveOpPts, middleSunkenWidth, ad, "V-Shape", aV, null, false);

    var centerVGrooveOffset = middlePocketOffset + h/2;

    var centerVGroovePts = new List<Point3D> {
        new Point3D(centerVGrooveOffset, centerVGrooveOffset,0),
        new Point3D(X-centerVGrooveOffset,centerVGrooveOffset,0),
        new Point3D(X-centerVGrooveOffset,Y-centerVGrooveOffset,0),
        new Point3D(centerVGrooveOffset,Y-centerVGrooveOffset,0),
        new Point3D(centerVGrooveOffset,centerVGrooveOffset,0)
    };  

    doorFinal = S.PolylineOperationV2(doorFinal, centerVGroovePts, centerSunkenWidth, ad, "V-Shape", aV, null, false);

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)