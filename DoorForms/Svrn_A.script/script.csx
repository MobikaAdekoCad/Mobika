// ADekoCAM, Model Script Equivalent for C#
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;

    double a = 60;                    // Margin to inner V-bit
    double aa = 30;                   // Narrow door margin
    double ad = 6;                    // V-bit / sunken pocket depth
    double b = 10;                    // Margin to outer groove
    double cW = 50;                   // Pocketing tool diameter
    double cT = 6;                    // Thin tool diameter for corner cleaning
    
    double intVtoolExist = 90;        // Inner V-bit angle (0 means none)
    double extGrooveExist = 3;        // Outer groove depth (0 means none)
    double extEdgeVtoolExist = 0;     // Outer edge chamfer depth (0 means none)
    double edgeCornerRExist = 0;      // Outer corner radius (0 means none)

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "intVtoolExist") intVtoolExist = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    // Constraints
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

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

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // --- Helper Functions ---
    List<Point3D> GetRectPtsDynamic(double insetX, double insetY) 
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
        var leftUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(0, 0, 0),
            new Point3D(0, edgeCornerRExist, 0),
            new Point3D(edgeCornerRExist, 0, 0)
        };
        var rightUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, 0, 0),
            new Point3D(S.BaseDoorWidth - edgeCornerRExist, 0, 0),
            new Point3D(S.BaseDoorWidth, edgeCornerRExist, 0)
        };
        var rightLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0),
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerRExist, 0),
            new Point3D(S.BaseDoorWidth - edgeCornerRExist, S.BaseDoorHeight, 0)
        };
        var leftLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(0, S.BaseDoorHeight, 0),
            new Point3D(edgeCornerRExist, S.BaseDoorHeight, 0),
            new Point3D(0, S.BaseDoorHeight - edgeCornerRExist, 0)
        };

        double q = Math.Tan(Math.PI / 8); // 0.4142
        var bulges = new List<double> {0, -q, 0};

        doorFinal = S.PocketOperation(doorFinal, leftLowerCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, leftUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightLowerCornerFilletPtList, doorThickness, false, bulges);
    }

    // --- 2. Outer Edge Chamfer ---
    if (extEdgeVtoolExist > 0)
    {
        var extGroovePtList = GetRectPtsDynamic(0, 0);
        double extVWidth = GetVWidth(90, extEdgeVtoolExist); // standard 90 deg assumption for outer chamfer
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePtList, extVWidth, extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 3. Outer Groove Trace ---
    if (extGrooveExist > 0)
    {
        var outerGroovePtList = GetRectPtsDynamic(b, b);
        doorFinal = S.PolylineOperationV2(doorFinal, outerGroovePtList, cT, extGrooveExist, "Rectangle", 0, null, false);
    }

    // --- 4. Inner V-Bit Trace ---
    if (intVtoolExist > 0)
    {
        var innerVGroovePtList = GetRectPtsDynamic(a, ust);
        double innerVWidth = GetVWidth(intVtoolExist, ad);
        doorFinal = S.PolylineOperationV2(doorFinal, innerVGroovePtList, innerVWidth, ad, "V-Shape", intVtoolExist, null, false);
    }

    // --- 5. Pocket Area (Hollowing the Center) ---
    // Calculates displacement for the actual flat interior boundary.
    double sunkenWidth = (intVtoolExist > 0) ? ad * Math.Tan((Math.PI * intVtoolExist / 180.0) / 2.0) : 0;
    var innerPocketPtList = GetRectPtsDynamic(a + sunkenWidth, ust + sunkenWidth);
    
    // Explicitly using PocketOperation here since the entire boundary requires floor-clearing.
    doorFinal = S.PocketOperation(doorFinal, innerPocketPtList, ad+0.01, false);

    // --- 6. Inner Pocket Corner Cleaning ---
    // Single Rectangle sweep naturally clears any tool radii left inside the inner pocket
    doorFinal = S.PolylineOperationV2(doorFinal, innerPocketPtList, cT, ad, "Rectangle", 0, null, false);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)