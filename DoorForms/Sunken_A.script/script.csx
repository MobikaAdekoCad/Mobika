// ADekoCAM, Model Script Translated
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters
    double minimum = 150;
    double limit = 350;
    
    double a = 70;
    double aa = 30;                 // Edge distance for narrow doors
    double aV = 120;
    double cT = 5;                  // Thin tool diameter (corner cleaning)
    double ad = 6;                  // Pocket area depth
    
    double extEdgeVtoolExist = 0;   // Outer edge chamfer depth
    double edgeCornerRExist = 3;    // Outer corner radius

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    // Safety Constraint
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    // Dynamic Edge Margins (Narrow Door Adjustments)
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

    // Helper: Calculate tool width based on V-bit angle and depth
    double GetVWidth(double angle, double depth) => 2.0 * depth * Math.Tan((angle / 2.0) * (Math.PI / 180.0));

    // --- 1. Outer Edge Corner Radii ---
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
        var extGroovePtList = new List<Point3D> {
            new Point3D(0, 0, 0),
            new Point3D(S.BaseDoorWidth, 0, 0),
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0),
            new Point3D(0, S.BaseDoorHeight, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePtList, GetVWidth(90, extEdgeVtoolExist), extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 3. Sunken Frame & Central Pocket (Collapsed Optimization) ---
    // Calculate the inner boundary coordinates (corner1, corner2 mapped from Lua)
    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double c1X = a + sunkenWidth;
    double c1Y = ust + sunkenWidth;
    double c2X = S.BaseDoorWidth - a - sunkenWidth;
    double c2Y = S.BaseDoorHeight - ust - sunkenWidth;

    var innerRectPts = new List<Point3D> {
        new Point3D(c1X, c1Y, 0),
        new Point3D(c2X, c1Y, 0),
        new Point3D(c2X, c2Y, 0),
        new Point3D(c1X, c2Y, 0),
        new Point3D(c1X, c1Y, 0)
    };

    // A. The Sunken Frame slope (V-Shape sweep on the inner boundary perfectly recreates the sunken perimeter)
    doorFinal = S.PolylineOperationV2(doorFinal, innerRectPts, GetVWidth(aV, ad), ad, "V-Shape", aV, null, false);

    // B. The Inner Pocket (hollowing out the core)
    doorFinal = S.PocketOperation(doorFinal, innerRectPts, ad+0.01, false);

    // --- 4. Corner Cleaning ---
    // Cleans the rounded corners left inside the pocket down to sharp corners using a thin flat-end tool
    doorFinal = S.PolylineOperationV2(doorFinal, innerRectPts, cT, ad, "Rectangle", 0, null, false);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)