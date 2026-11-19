// 209a Model Script Equivalent for ADekoCAM
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;
    double a = 50;
    double aa = 30;
    double ad = 6;
    double aV = 90;
    double cW = 20;
    double cT = 5;
    double windowDepthFront = 12;
    double windowDepthBack = 8;
    double extGrooveExist = 10;
    double extEdgeVtoolExist = 4;
    double edgeCornerRExist = 0;

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "windowDepthFront") windowDepthFront = p.value;
        if (p.name == "windowDepthBack") windowDepthBack = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum) 
        return new DoorResult(baseDoor);

    // Small Door Adjustments
    double ust = a;
    if (aa <= 0) aa = a;

    if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit) {
        ust = aa;
        a = aa;
    } else if (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit) {
        ust = aa;
    } else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit) {
        a = aa;
    }

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // --- 1. Kapak Köşe Radüsü (Corner Fillets) ---
    var edgeCornerR = edgeCornerRExist > 0 ? edgeCornerRExist : 0;
    if (edgeCornerR > 0)
    {
        var pBL = new List<Point3D> { new Point3D(0, edgeCornerR, 0), new Point3D(0, 0, 0), new Point3D(edgeCornerR, 0, 0) };
        var pBR = new List<Point3D> { new Point3D(S.BaseDoorWidth - edgeCornerR, 0, 0), new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth, edgeCornerR, 0) };
        var pTR = new List<Point3D> { new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerR, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth - edgeCornerR, S.BaseDoorHeight, 0) };
        var pTL = new List<Point3D> { new Point3D(edgeCornerR, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - edgeCornerR, 0) };
        
        double bulgeQ = Math.Tan(Math.PI / 8); 
        var cornerBulges = new List<double> { 0, 0, bulgeQ };
        
        doorFinal = S.PocketOperation(doorFinal, pBL, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pBR, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pTR, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pTL, doorThickness, false, cornerBulges);
    }

    // --- 2. Dış Kenar Pah İşlemi (Exterior V-Chamfer Trace) ---
    if (extEdgeVtoolExist > 0)
    {
        double extVWidth = 2 * extEdgeVtoolExist * Math.Tan((Math.PI * aV / 180.0) / 2.0);
        var extPoints = new List<Point3D> {
            new Point3D(0, 0, 0),
            new Point3D(S.BaseDoorWidth, 0, 0),
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0),
            new Point3D(0, S.BaseDoorHeight, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extPoints, extVWidth, extEdgeVtoolExist, "V-Shape", aV, null, false);
    }

    // Core Dimension Calculations
    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double sunkenWidth2 = extEdgeVtoolExist * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    double frameDistX = sunkenWidth2 + a;
    double frameDistY = sunkenWidth2 + ust;

    // --- 3. Sunken Frame (Angled V-Groove Sweep) ---
    var framePts = new List<Point3D> {
        new Point3D(frameDistX + sunkenWidth, frameDistY + sunkenWidth, 0),
        new Point3D(S.BaseDoorWidth - frameDistX - sunkenWidth, frameDistY + sunkenWidth, 0),
        new Point3D(S.BaseDoorWidth - frameDistX - sunkenWidth, S.BaseDoorHeight - frameDistY - sunkenWidth, 0),
        new Point3D(frameDistX + sunkenWidth, S.BaseDoorHeight - frameDistY - sunkenWidth, 0),
        new Point3D(frameDistX + sunkenWidth, frameDistY + sunkenWidth, 0)
    };
    
    doorFinal = S.PolylineOperationV2(doorFinal, framePts, 2 * sunkenWidth, ad, "V-Shape", aV, null, false);
    doorFinal = S.PocketOperation(doorFinal, framePts, windowDepthFront+0.01, false, null);
    
       
    double r = cW/2;
    double b = -0.41421356; // Bulge for a 90-degree arc

    // Define boundaries for readability
    double xMin = frameDistX + sunkenWidth/2-cW/4;
    double xMax = S.BaseDoorWidth - frameDistX - sunkenWidth/2+cW/4;
    double yMin = frameDistY + sunkenWidth/2-cW/4;
    double yMax = S.BaseDoorHeight - frameDistY - sunkenWidth/2+cW/4;

    var outerPocketPts = new List<Point3D> {
        // Bottom-Left Corner
        new Point3D(xMin + r, yMin, 0),
        new Point3D(xMax - r, yMin, 0),
        
        // Bottom-Right Corner
        new Point3D(xMax, yMin + r, 0),
        new Point3D(xMax, yMax - r, 0),
        
        // Top-Right Corner
        new Point3D(xMax - r, yMax, 0),
        new Point3D(xMin + r, yMax, 0),
        
        // Top-Left Corner
        new Point3D(xMin, yMax - r, 0),
        new Point3D(xMin, yMin + r, 0),
        
        // Close the loop
        new Point3D(xMin + r, yMin, 0) 
    };

    // Bulge is applied to the segment FOLLOWING the point.
    // We want the bulge on the short segments that connect the corner points.
    var bulges = new List<double> { 
        0, b, // Bottom edge, then Bottom-Right arc
        0, b, // Right edge, then Top-Right arc
        0, b, // Top edge, then Top-Left arc
        0, b, // Left edge, then Bottom-Left arc
        0     // Closing segment
    };

        doorFinal = S.PolylineOperationV2(doorFinal, outerPocketPts, cW, 2, "Rectangle", 0, bulges, true);

    // --- 5. Inner Core Pocketing & Corner Cleaning ---
    double pocketDistX = frameDistX + sunkenWidth;
    double pocketDistY = frameDistY + sunkenWidth;

    var pocketPts = new List<Point3D> {
        new Point3D(pocketDistX, pocketDistY, 0),
        new Point3D(S.BaseDoorWidth - pocketDistX, pocketDistY, 0),
        new Point3D(S.BaseDoorWidth - pocketDistX, S.BaseDoorHeight - pocketDistY, 0),
        new Point3D(pocketDistX, S.BaseDoorHeight - pocketDistY, 0),
        new Point3D(pocketDistX, pocketDistY, 0)
    };

    doorFinal = S.AddGlass(doorFinal, windowDepthBack, frameDistX + sunkenWidth - cW/2);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)