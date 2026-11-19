// 101_CKLAS1_A (Equivalent) Model Script
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;
    double a = 50;
    double aa = 20;
    double b = 0;
    double ad = 6;
    double aV = 120;
    double cW = 20;
    double cT = 6;
    double extEdgeRtoolExist = 6;
    double extGrooveExist = 2;
    double edgeCornerRExist = 0;

    // Locals mapping
    double cR = 4;
    double d = 20;
    double h = 25;
    double intGrooveExist = 0;
    double shapeToolExist = 0;
    double cabCoreExistNum = 0; // Default mapping for local boolean

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;

        // Hidden/local parameter support
        if (p.name == "cR") cR = p.value;
        if (p.name == "d") d = p.value;
        if (p.name == "h") h = p.value;
        if (p.name == "intGrooveExist") intGrooveExist = p.value;
        if (p.name == "shapeToolExist") shapeToolExist = p.value;
        if (p.name == "cabCoreExist") cabCoreExistNum = p.value;
    }

    bool cabCoreExist = cabCoreExistNum > 0;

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

    // Mathematical definitions
    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    
    // Constraints Guard
    if (a <= 0 || h <= 0 || ad <= 0 || aV <= 0) return new DoorResult(baseDoor);
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum) return new DoorResult(baseDoor);

    if (cW <= 0) cW = cT;

    double minXCalculated = 2 * a + 2 * sunkenWidth + 2 * h;
    double minYCalculated = 2 * ust + 2 * sunkenWidth + 2 * h;

    if (S.BaseDoorWidth < minXCalculated || S.BaseDoorHeight < minYCalculated)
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

    // Helper to generate dynamic boundary rectangles
    List<Point3D> GetRect(double dx, double dy) 
    {
        return new List<Point3D> {
            new Point3D(dx, dy, 0),
            new Point3D(S.BaseDoorWidth - dx, dy, 0),
            new Point3D(S.BaseDoorWidth - dx, S.BaseDoorHeight - dy, 0),
            new Point3D(dx, S.BaseDoorHeight - dy, 0),
            new Point3D(dx, dy, 0)
        };
    }
    double CalcVWidth(double depth, double ang) => 2 * depth * Math.Tan((Math.PI * ang / 180.0) / 2.0);

    // 2. Dış Kanal (Exterior Fine Groove)
    if (extGrooveExist > 0)
    {
        double dX = a - b + cT / 2.0;
        double dY = ust - b + cT / 2.0;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(dX, dY), cT, extGrooveExist, "Rectangle");
    }

    // 3. Sunken Frame Perimeter (Angled V-Bit Drop)
    var framePts = GetRect(a + sunkenWidth, ust + sunkenWidth);
    doorFinal = S.PolylineOperationV2(doorFinal, framePts, 2 * sunkenWidth, ad, "V-Shape", aV);

    // 4. Dış Kenar Pah İşlemi (Exterior Edge R/Chamfer)
    if (extEdgeRtoolExist > 0)
    {
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(0, 0), extEdgeRtoolExist * 2, extEdgeRtoolExist, "Rectangle");
    }

    // 5. Core/Pocket Operations
    if (cabCoreExist)
    {
        double coreX = a + sunkenWidth + h;
        double coreY = ust + sunkenWidth + h;

        // Core pattern / V-Bit trace
        if (shapeToolExist > 0) {
            doorFinal = S.PolylineOperationV2(doorFinal, GetRect(coreX, coreY), cT, shapeToolExist, "Rectangle");
        } else {
            doorFinal = S.PolylineOperationV2(doorFinal, GetRect(coreX, coreY), CalcVWidth(ad, aV), ad, "V-Shape", aV);
        }

        // Deep Cleanup
        double cleanX = a + sunkenWidth + cW / 2.0;
        double cleanY = ust + sunkenWidth + cW / 2.0;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(cleanX, cleanY), cW, ad, "Rectangle");

        if (h > cW)
        {
            int k = (int)Math.Floor((h - cW) / (cW / 2.0));
            for (int i = 1; i <= k; i++)
            {
                double stepX = cleanX + i * (cW / 2.0);
                double stepY = cleanY + i * (cW / 2.0);
                if (stepX > coreX - cW / 2.0) break;
                doorFinal = S.PolylineOperationV2(doorFinal, GetRect(stepX, stepY), cW, ad, "Rectangle");
            }
        }

        if (h != cW)
        {
            double lastX = a + sunkenWidth + h - cW / 2.0;
            double lastY = ust + sunkenWidth + h - cW / 2.0;
            doorFinal = S.PolylineOperationV2(doorFinal, GetRect(lastX, lastY), cW, ad, "Rectangle");
        }

        // Inner Groove
        if (intGrooveExist > 0)
        {
            double checkX = 2 * a + 2 * h + 2 * d;
            double checkY = 2 * ust + 2 * h + 2 * d;
            if (S.BaseDoorWidth >= checkX && S.BaseDoorHeight >= checkY)
            {
                double intX = a + sunkenWidth + h + d;
                double intY = ust + sunkenWidth + h + d;
                doorFinal = S.PolylineOperationV2(doorFinal, GetRect(intX, intY), cT, intGrooveExist, "Rectangle");
            }
        }
    }
    else
    {
        // Pure Pocketing to flatten the inner bounds of the V-Shape slope
        doorFinal = S.PocketOperation(doorFinal, framePts, ad);
    }

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)