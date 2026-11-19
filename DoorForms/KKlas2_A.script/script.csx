// ADekoCAM, Model Script Translated
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;

    double a = 50;                  // Margin to V-bit
    double aa = 20;                 // Narrow door margin
    double b = 5;                   // Distance from V-bit to outer groove
    double d = 5;                   // Distance from V-bit core to inner groove
    double ad = 6;                  // V-bit depth (sunken depth)
    double aV = 135;                // V-bit angle
    double cT = 6;                  // Thin tool diameter
    
    double extGrooveExist = 3;      // Outer groove depth (0: none)
    double intGrooveExist = 2;      // Inner groove depth (0: none)
    double edgeCornerRExist = 3;    // Outer corner radius (0: none)

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "d") d = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "intGrooveExist") intGrooveExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    // Safety Constraint
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    double extEdgeVtoolExist = 0;
    double cW = 20;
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

    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    // Validate parameters (ignoring the undefined 'h' from the original Lua array)
    if (a <= 0 || d <= 0 || ad <= 0 || aV <= 0)
    {
        return new DoorResult(baseDoor); // Invalid parameters
    }

    double minXCalculated = 2 * a + 2 * sunkenWidth;
    double minYCalculated = 2 * ust + 2 * sunkenWidth;

    if (S.BaseDoorWidth < minXCalculated || S.BaseDoorHeight < minYCalculated)
    {
        return new DoorResult(baseDoor); // Part dimension too small
    }

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // --- Helper Functions ---
    List<Point3D> GetRectPts(double insetX, double insetY) 
    {
        return new List<Point3D> {
            new Point3D(insetX, insetY, 0),
            new Point3D(S.BaseDoorWidth - insetX, insetY, 0),
            new Point3D(S.BaseDoorWidth - insetX, S.BaseDoorHeight - insetY, 0),
            new Point3D(insetX, S.BaseDoorHeight - insetY, 0),
            new Point3D(insetX, insetY, 0)
        };
    }

    double GetVWidth(double angle, double depth) => 2.0 * depth * Math.Tan((angle / 2.0) * (Math.PI / 180.0));

    // --- 1. Outer Corner Radii ---
    if (edgeCornerRExist > 0)
    {
        double rad = edgeCornerRExist;
        var leftUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(0, 0, 0), new Point3D(0, rad, 0), new Point3D(rad, 0, 0)
        };
        var rightUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - rad, 0, 0), new Point3D(S.BaseDoorWidth, rad, 0)
        };
        var rightLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - rad, 0), new Point3D(S.BaseDoorWidth - rad, S.BaseDoorHeight, 0)
        };
        var leftLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(0, S.BaseDoorHeight, 0), new Point3D(rad, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - rad, 0)
        };

        double q = Math.Tan(Math.PI / 8); 
        var bulges = new List<double> {0, -q, 0};

        doorFinal = S.PocketOperation(doorFinal, leftLowerCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, leftUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightLowerCornerFilletPtList, doorThickness, false, bulges);
    }

    // --- 2. Sunken Frame (V-Groove Outline) ---
    // Instead of SunkenFrame, we trace the center of the V-groove slope. 
    var vGroovePts = GetRectPts(a + sunkenWidth, ust + sunkenWidth);
    double vWidth = GetVWidth(aV, ad);
    doorFinal = S.PolylineOperationV2(doorFinal, vGroovePts, vWidth, ad, "V-Shape", aV, null, false);

    // --- 3. Outer Edge Chamfer ---
    if (extEdgeVtoolExist > 0)
    {
        var extEdgePts = GetRectPts(0, 0);
        doorFinal = S.PolylineOperationV2(doorFinal, extEdgePts, GetVWidth(90, extEdgeVtoolExist), extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 4. Outer Groove Trace ---
    if (extGrooveExist > 0)
    {
        var extGroovePts = GetRectPts(a - b, ust - b);
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePts, cT, extGrooveExist, "Rectangle", 0, null, false);
    }

    // --- 5. Inner Groove Trace ---
    if (intGrooveExist > 0)
    {
        double checkX = 2 * a + 2 * sunkenWidth + 2 * d;
        double checkY = 2 * ust + 2 * sunkenWidth + 2 * d;
        if (S.BaseDoorWidth >= checkX && S.BaseDoorHeight >= checkY)
        {
            var intGroovePts = GetRectPts(a + 2 * sunkenWidth + d, ust + 2 * sunkenWidth + d);
            doorFinal = S.PolylineOperationV2(doorFinal, intGroovePts, cT, intGrooveExist, "Rectangle", 0, null, false);
        }
    }

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)