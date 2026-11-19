// 303KLAS Model Script Equivalent for ADekoCAM
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters (Globals in Lua)
    double minimum = 150;
    double limit = 350;
    double a = 60;
    double aa = 30;
    double b = 15;
    double c = 15;
    double ad = 6;
    double cT = 6;
    double extGrooveExist = 3;
    double edgeCornerRExist = 3;

    // Locals mapped for parameters
    double cW = 20;
    double cD = 20;
    double cR = 10;
    double aV = 90;
    double extEdgeRtoolExist = 0;
    bool vBitOperation = false;
    bool rToolExist = true;

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "c") c = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;

        // Hidden locals
        if (p.name == "cW") cW = p.value;
        if (p.name == "cD") cD = p.value;
        if (p.name == "cR") cR = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
    }

    if (cW <= 0) cW = cT;

    // Narrow door margin logic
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

    // Mathematical definitions
    double sunkenWidth1 = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double sunkenWidth2 = 0;
    
    // Fixed Lua scoping bug: sunkenWidth2 was defined inside an `if` block in the original script.
    if ((cD - cR) > 0 && rToolExist)
    {
        sunkenWidth2 = cD - cR;
    }

    double activeSunkenWidth = 0;
    if (rToolExist) activeSunkenWidth = sunkenWidth2;
    else if (vBitOperation) activeSunkenWidth = sunkenWidth1;

    // Constraints Guard
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    double minXCalculated = 2 * a + 2 * activeSunkenWidth;
    double minYCalculated = 2 * ust + 2 * activeSunkenWidth;

    if (S.BaseDoorWidth < minXCalculated || S.BaseDoorHeight < minYCalculated)
        return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // Helper: Dynamic boundary rectangles
    List<Point3D> GetRectPts(double offX, double offY) 
    {
        return new List<Point3D> {
            new Point3D(offX, offY, 0),
            new Point3D(S.BaseDoorWidth - offX, offY, 0),
            new Point3D(S.BaseDoorWidth - offX, S.BaseDoorHeight - offY, 0),
            new Point3D(offX, S.BaseDoorHeight - offY, 0),
            new Point3D(offX, offY, 0)
        };
    }

    // --- 1. Kapak Köşe Radüsü (Corner Fillets) ---
    if (edgeCornerRExist > 0)
    {
        double q = Math.Tan(Math.PI / 8.0);
        var bulges = new List<double> { 0, -q, 0 };

        var leftUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(0, 0, 0), new Point3D(0, edgeCornerRExist, 0), new Point3D(edgeCornerRExist, 0, 0)
        };
        var rightUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, 0, 0), new Point3D(S.BaseDoorWidth, edgeCornerRExist, 0)
        };
        var rightLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerRExist, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, S.BaseDoorHeight, 0)
        };
        var leftLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(0, S.BaseDoorHeight, 0), new Point3D(edgeCornerRExist, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - edgeCornerRExist, 0)
        };

        doorFinal = S.PocketOperation(doorFinal, leftLowerCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, leftUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightLowerCornerFilletPtList, doorThickness, false, bulges);
    }

    // --- 2. Inner Frame Sweep (Radius Tool or V-Bit) ---
    if (rToolExist)
    {
        // Tracing the form tool. Tool center path is at a + cD/2. 
        var rToolPts = GetRectPts(a + cD / 2.0, ust + cD / 2.0);
        doorFinal = S.PolylineOperationV2(doorFinal, rToolPts, cD, ad, "D-Shape", 0, null, false);
    }
    else if (vBitOperation)
    {
        // Tracing a V-Bit perfectly framing the pocket boundary.
        var vBitPts = GetRectPts(a + activeSunkenWidth, ust + activeSunkenWidth);
        doorFinal = S.PolylineOperationV2(doorFinal, vBitPts, 2 * activeSunkenWidth, ad, "V-Shape", aV, null, false);
    }

    // --- 3. Center Pocketing (Cep_Acma) ---
    var pocketPts = GetRectPts(a + activeSunkenWidth, ust + activeSunkenWidth);
    doorFinal = S.PocketOperation(doorFinal, pocketPts, ad, false);

    // --- 4. Outer Grooves ---
    if (extGrooveExist > 0)
    {
        // First outer groove
        var groovePts1 = GetRectPts(a - b, ust - b);
        doorFinal = S.PolylineOperationV2(doorFinal, groovePts1, cT, extGrooveExist, "Rectangle", 0, null, false);

        // Second outer groove
        var groovePts2 = GetRectPts(c, c);
        doorFinal = S.PolylineOperationV2(doorFinal, groovePts2, cT, extGrooveExist, "Rectangle", 0, null, false);
    }

    // --- 5. Outer Edge Chamfer ---
    if (extEdgeRtoolExist > 0)
    {
        var edgePts = GetRectPts(0, 0);
        doorFinal = S.PolylineOperationV2(doorFinal, edgePts, extEdgeRtoolExist * 2, extEdgeRtoolExist, "Rectangle", 0, null, false);
    }

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)