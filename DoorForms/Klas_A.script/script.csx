// 101_CKLAS1_A (Equivalent) Model Script
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;
    double g = 40;
    double h = 40;
    double aV = 90;
    double cW = 10;
    double cT = 5;
    double extEdgeVtoolExist = 0;
    double edgeCornerRExist = 3;

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "g") g = p.value;
        if (p.name == "h") h = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    // Constraints Guard
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // 1. Kapak Köşe Radüsü (Corner Fillets)
    var edgeCornerR = edgeCornerRExist > 0 ? edgeCornerRExist : 0;
    if (edgeCornerR > 0)
    {
        var pBL = new List<Point3D> { new Point3D(0, edgeCornerR, 0), new Point3D(0, 0, 0), new Point3D(edgeCornerR, 0, 0) };
        var pBR = new List<Point3D> { new Point3D(S.BaseDoorWidth - edgeCornerR, 0, 0), new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth, edgeCornerR, 0) };
        var pTR = new List<Point3D> { new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerR, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth - edgeCornerR, S.BaseDoorHeight, 0) };
        var pTL = new List<Point3D> { new Point3D(edgeCornerR, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - edgeCornerR, 0) };
        
        double q = Math.Tan(Math.PI / 8); 
        var cornerBulges = new List<double> { 0, 0, q };
        
        doorFinal = S.PocketOperation(doorFinal, pBL, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pBR, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pTR, doorThickness, false, cornerBulges);
        doorFinal = S.PocketOperation(doorFinal, pTL, doorThickness, false, cornerBulges);
    }

    // 2. Dış Kenar Pah İşlemi (Exterior V-Groove)
    if (extEdgeVtoolExist > 0)
    {
        var extGroovePtList = new List<Point3D> {
            new Point3D(0, 0, 0),
            new Point3D(S.BaseDoorWidth, 0, 0),
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0),
            new Point3D(0, S.BaseDoorHeight, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePtList, extEdgeVtoolExist * 2, extEdgeVtoolExist, "V-Shape", aV, null, false);
    }

    // Mathematical definitions
    double offset = 5;
    double notchWidth = 2.5;
    double notchDepth = 2.5;
    double sunkenDepth1 = 2.5;
    double sunkenDepth2 = 5;
    double sunkenWidth1 = sunkenDepth1 * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double sunkenWidth2 = sunkenDepth2 * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double cMidDiameter = 10;

    if (h < cMidDiameter || h < cT)
    {
        return new DoorResult(doorFinal);
    }

    // Helper function for building a rectangular boundary at a given distance 'd'
    List<Point3D> GetRect(double d) {
        return new List<Point3D> {
            new Point3D(d, d, 0),
            new Point3D(S.BaseDoorWidth - d, d, 0),
            new Point3D(S.BaseDoorWidth - d, S.BaseDoorHeight - d, 0),
            new Point3D(d, S.BaseDoorHeight - d, 0),
            new Point3D(d, d, 0)
        };
    }

    double CalcVWidth(double depth, double ang) => 2 * depth * Math.Tan((Math.PI * ang / 180.0) / 2.0);

    // 3. First inner notch (Rectangle sweep)
    double d13 = offset + sunkenWidth1 + notchWidth + g + sunkenWidth2;
    double notch1Depth = notchDepth / 2.0 + sunkenDepth2;
    doorFinal = S.PolylineOperationV2(doorFinal, GetRect(d13), cW, notch1Depth, "Rectangle");

    // 4. Channel cleaning OR Pocketing
    double totalPocketDepth = sunkenDepth2 + notchDepth / 2.0 + sunkenDepth1 + notchDepth;
    
    if (S.BaseDoorWidth > limit && S.BaseDoorHeight > limit) 
    {
        // Channel cleaning
        double dClean1 = d13 + notchWidth + sunkenWidth1 + cW / 2.0;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dClean1), cW, totalPocketDepth, "Rectangle");
        
        if (h > cW) 
        {
            double dClean2 = dClean1 + h - cW;
            doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dClean2), cW, totalPocketDepth, "Rectangle");
            
            int k = (int)Math.Floor((h - cW) / (cW / 2.0));
            for (int i = 1; i <= k; i++) 
            {
                double dStep = dClean1 + i * (cW / 2.0);
                if (dStep > dClean2 - 0.1) break; // Prevent overshooting
                doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dStep), cW, totalPocketDepth, "Rectangle");
            }
        }
    } 
    else 
    {
        // Pocketing
        double dPocket = d13 + notchWidth + sunkenWidth1;
        doorFinal = S.PocketOperation(doorFinal, GetRect(dPocket), totalPocketDepth);
    }

    // 5. First inner sunken frame (V-Shape Groove)
    double dFrame1 = offset + sunkenWidth1 + notchWidth + g;
    doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dFrame1), CalcVWidth(sunkenDepth2, aV), sunkenDepth2, "V-Shape", aV);

    // 6. Connective Lines (V-Shape)
    double lineDepth = notchDepth / 2.0;
    double lineWidth = CalcVWidth(lineDepth, aV);
    
    var line1 = new List<Point3D> { new Point3D(dFrame1, 0, 0), new Point3D(dFrame1, dFrame1, 0) };
    var line2 = new List<Point3D> { new Point3D(S.BaseDoorWidth - dFrame1, 0, 0), new Point3D(S.BaseDoorWidth - dFrame1, dFrame1, 0) };
    var line3 = new List<Point3D> { new Point3D(dFrame1, S.BaseDoorHeight, 0), new Point3D(dFrame1, S.BaseDoorHeight - dFrame1, 0) };
    var line4 = new List<Point3D> { new Point3D(S.BaseDoorWidth - dFrame1, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth - dFrame1, S.BaseDoorHeight - dFrame1, 0) };

    doorFinal = S.PolylineOperationV2(doorFinal, line1, lineWidth, lineDepth, "V-Shape", aV);
    doorFinal = S.PolylineOperationV2(doorFinal, line2, lineWidth, lineDepth, "V-Shape", aV);
    doorFinal = S.PolylineOperationV2(doorFinal, line3, lineWidth, lineDepth, "V-Shape", aV);
    doorFinal = S.PolylineOperationV2(doorFinal, line4, lineWidth, lineDepth, "V-Shape", aV);

    // 7. Second inner sunken frame (V-Shape Groove)
    double dFrame2 = d13 + notchWidth;
    doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dFrame2), CalcVWidth(sunkenDepth1, aV), sunkenDepth1, "V-Shape", aV);

    // 8. Innermost rectangle if X/Y > limit (V-Shape Groove)
    if (S.BaseDoorWidth > limit && S.BaseDoorHeight > limit) 
    {
        double dLimitRect = dFrame2 + sunkenWidth1 + h;
        double limitRectDepth = sunkenDepth2 + sunkenDepth1;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dLimitRect), CalcVWidth(limitRectDepth, aV), limitRectDepth, "V-Shape", aV);
    }

    // Note: Corner cleaning (G.cleanCorners) is automatically handled efficiently
    // by PolylineOperationV2 (defaulting to sharp Miter joints).

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)