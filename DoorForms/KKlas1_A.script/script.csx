// ADekoCAM, Model Script Translated
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;

    double a = 50;                  // Margin to starting V-bit/Pocket
    double aa = 30;                 // Narrow door margin
    double b = 15;                  // Distance from V-bit to outer groove
    double h = 25;                  // Pocketed frame width (V-bit to core)
    double ad = 4;                  // Sunken depth (V-bit and pocket depth)
    double cW = 20;                 // Pocket clearing tool diameter
    double cT = 6;                  // Thin tool diameter for corner cleaning
    
    double extGrooveExist = 1.5;    // Outer groove depth (0: none)
    double edgeCornerRExist = 0;    // Outer corner radius (0: none)

    // Local Variables from Lua script
    double d = 35;                  // Core to inner groove distance
    double aV = 120;                // V-bit angle
    double extEdgeVtoolExist = 0;   // Outer edge chamfer depth
    bool cabCoreExist = true;       // Does it have a core?
    double intGrooveExist = 0;      // Inner groove depth

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "h") h = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    if (cW <= 0) cW = cT;

    // Safety Constraint
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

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

    // Deep tool collision checks
    double minXCalculated = 2 * a + 2 * sunkenWidth + 2 * h;
    double minYCalculated = 2 * ust + 2 * sunkenWidth + 2 * h;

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

    // --- 2. Outer Edge Chamfer ---
    if (extEdgeVtoolExist > 0)
    {
        var extEdgePts = GetRectPts(0, 0);
        doorFinal = S.PolylineOperationV2(doorFinal, extEdgePts, GetVWidth(90, extEdgeVtoolExist), extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 3. Outer Groove Trace ---
    if (extGrooveExist > 0)
    {
        var extGroovePts = GetRectPts(a - b, ust - b);
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePts, cT, extGrooveExist, "Rectangle", 0, null, false);
    }

    // --- 4. Cabinet Core (Frame Pocketing & V-Groove) ---
    if (cabCoreExist)
    {
        // A. Inner V-Groove outlining the raised center core
        var vGroovePts = GetRectPts(a + h, ust + h);
        doorFinal = S.PolylineOperationV2(doorFinal, vGroovePts, GetVWidth(aV, ad), ad-0.01, "V-Shape", aV, null, false);

        // B. Hollow out the frame border manually using a stepping loop (matching Lua exactly)
        if (h < cT || h < cW)
        {
            return new DoorResult(doorFinal); // Tool too large, exit safely
        }

        // First step trace
        var pocketCenterPts = GetRectPts(a + cW / 2, ust + cW / 2);
        doorFinal = S.PolylineOperationV2(doorFinal, pocketCenterPts, cW, ad-0.01, "Rectangle", 0, null, false);

        // Successive overlapping step traces
        if (h > cW)
        {
            int k = (int)Math.Floor((h - cW) / (cW / 2));
            for (int i = 1; i <= k; i++)
            {
                double currentInsetX = a + cW / 2 + i * (cW / 2);
                double currentInsetY = ust + cW / 2 + i * (cW / 2);
                
                // Break condition matching Lua logic
                if (currentInsetX > a + h - cW / 2) break;

                var stepPts = GetRectPts(currentInsetX, currentInsetY);
                doorFinal = S.PolylineOperationV2(doorFinal, stepPts, cW, ad-0.01, "Rectangle", 0, null, false);
            }
        }

        // Final edge trace if there's a remainder
        if (h != cW)
        {
            var finalStepPts = GetRectPts(a + h - cW / 2, ust + h - cW / 2);
            doorFinal = S.PolylineOperationV2(doorFinal, finalStepPts, cW, ad-0.01, "Rectangle", 0, null, false);
        }

        // C. Core Inner Groove (intGrooveExist)
        if (intGrooveExist > 0)
        {
            double checkX = 2 * a + 2 * h + 2 * d;
            double checkY = 2 * ust + 2 * h + 2 * d;
            if (S.BaseDoorWidth >= checkX && S.BaseDoorHeight >= checkY)
            {
                var intGroovePts = GetRectPts(a + h + d, ust + h + d);
                doorFinal = S.PolylineOperationV2(doorFinal, intGroovePts, cT, intGrooveExist-0.01, "Rectangle", 0, null, false);
            }
        }

        // D. Outer Frame Corner Cleaning
        if (cW != cT)
        {
            var cleanPts = GetRectPts(a + cT / 2, ust + cT / 2);
            doorFinal = S.PolylineOperationV2(doorFinal, cleanPts, cT, ad-0.01, "Rectangle", 0, null, false);
        }
    }

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)