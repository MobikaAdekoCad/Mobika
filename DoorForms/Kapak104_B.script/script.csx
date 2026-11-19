// 208b Model Script Equivalent for ADekoCAM
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters (Globals in Lua)
    double xLimit = 247;
    double yLimit = 247;
    double xMin = 140;
    double yMin = 140;
    double formTool = 0;
    double g = 60;

    double notchDepth = 1;
    double sunkenDepth = 1;
    double notchWidth = 1.5;
    double cThinDiameter = 5;
    double vMidAngle = 90;
    double vMidDiameter = 40;
    double windowDepthFront = 14;
    double windowDepthBack = 6;

    // Parse User Parameters
    foreach (Par p in parameters)
    {
        if (p.name == "xLimit") xLimit = p.value;
        if (p.name == "yLimit") yLimit = p.value;
        if (p.name == "xMin") xMin = p.value;
        if (p.name == "yMin") yMin = p.value;
        if (p.name == "formTool") formTool = p.value;
        if (p.name == "g") g = p.value;
        
        if (p.name == "notchDepth") notchDepth = p.value;
        if (p.name == "sunkenDepth") sunkenDepth = p.value;
        if (p.name == "notchWidth") notchWidth = p.value;
        if (p.name == "cThinDiameter") cThinDiameter = p.value;
        if (p.name == "vMidAngle") vMidAngle = p.value;
        if (p.name == "vMidDiameter") vMidDiameter = p.value;
        
        if (p.name == "windowDepthFront") windowDepthFront = p.value;
        if (p.name == "windowDepthBack") windowDepthBack = p.value;
    }

    if (S.BaseDoorWidth < xMin || S.BaseDoorHeight < yMin) 
        return new DoorResult(baseDoor);

    double sunkenWidth = sunkenDepth * Math.Tan((Math.PI * vMidAngle / 180.0) / 2.0);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // Helper function to dynamically generate rectangular bounds from a uniform border distance
    List<Point3D> GetRectPts(double dist) 
    {
        return new List<Point3D> {
            new Point3D(dist, dist, 0),
            new Point3D(S.BaseDoorWidth - dist, dist, 0),
            new Point3D(S.BaseDoorWidth - dist, S.BaseDoorHeight - dist, 0),
            new Point3D(dist, S.BaseDoorHeight - dist, 0),
            new Point3D(dist, dist, 0)
        };
    }

    // Helper function to calculate V-Tool width top span dynamically based on depth
    double GetVWidth(double depth) => 2 * depth * Math.Tan((Math.PI * vMidAngle / 180.0) / 2.0);

    if (formTool == 0)
    {
        // --- Outer Notches (Flat 10mm traces replacing full pockets/rectangles) ---
        double flatToolWidth = 10;
        
        double d1 = sunkenWidth + notchWidth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d1), flatToolWidth, 5 * sunkenDepth + 3 * notchDepth, "Rectangle", 0, null, false);
        
        double d2 = 2 * sunkenWidth + 2 * notchWidth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d2), flatToolWidth, 4 * sunkenDepth + 3 * notchDepth, "Rectangle", 0, null, false);
        
        double d3 = 3 * sunkenWidth + 3 * notchWidth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d3), flatToolWidth, 3 * sunkenDepth + 2 * notchDepth, "Rectangle", 0, null, false);
        
        double d4 = 4 * sunkenWidth + 4 * notchWidth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d4), flatToolWidth, 2 * sunkenDepth + notchDepth, "Rectangle", 0, null, false);
        
        double d5 = 5 * sunkenWidth + 5 * notchWidth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d5), flatToolWidth, sunkenDepth + notchDepth, "Rectangle", 0, null, false);

        // --- Outer Angled Surfaces (V-Shape traces) ---
        double depthV0 = 6 * sunkenDepth + 3 * notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(0), GetVWidth(depthV0), depthV0, "V-Shape", vMidAngle, null, false);
        
        double depthV1 = 5 * sunkenDepth + 3 * notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d1), GetVWidth(depthV1), depthV1, "V-Shape", vMidAngle, null, false);
        
        double depthV2 = 4 * sunkenDepth + 2 * notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d2), GetVWidth(depthV2), depthV2, "V-Shape", vMidAngle, null, false);
        
        double depthV3 = 3 * sunkenDepth + notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d3), GetVWidth(depthV3), depthV3, "V-Shape", vMidAngle, null, false);
        
        double depthV4 = 2 * sunkenDepth + notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d4), GetVWidth(depthV4), depthV4, "V-Shape", vMidAngle, null, false);
        
        double depthV5 = sunkenDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(d5), GetVWidth(depthV5), depthV5, "V-Shape", vMidAngle, null, false);

        // --- Inner Core operations ---
        if (S.BaseDoorWidth > xLimit && S.BaseDoorHeight > yLimit)
        {
            double dCep = 13 * sunkenWidth + 8 * notchWidth + g;

            // 1. Inner Flat Steps
            double dIc1 = 7 * sunkenWidth + 5 * notchWidth + g;
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc1), flatToolWidth, sunkenDepth + notchDepth, "Rectangle", 0, null, false);
            
            double dIc2 = 9 * sunkenWidth + 6 * notchWidth + g;
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc2), flatToolWidth, 3 * sunkenDepth + notchDepth, "Rectangle", 0, null, false);
            
            double dIc3 = 12 * sunkenWidth + 7 * notchWidth + g;
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc3), flatToolWidth, 6 * sunkenDepth + 2 * notchDepth, "Rectangle", 0, null, false);

            // 2. Inner Sunken Frames (Offsetting inward natively by trace positioning to carve the slopes identically)
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc1), GetVWidth(sunkenDepth), sunkenDepth, "V-Shape", vMidAngle, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc2), GetVWidth(2 * sunkenDepth), 2 * sunkenDepth, "V-Shape", vMidAngle, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc3), GetVWidth(3 * sunkenDepth), 3 * sunkenDepth, "V-Shape", vMidAngle, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dCep), GetVWidth(sunkenDepth), sunkenDepth, "V-Shape", vMidAngle, null, false);

            // 3. Corner Cleanups (Simulated by tracing the perimeter with thin diameter tool)
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc1), cThinDiameter, sunkenDepth + notchDepth, "Rectangle", 0, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc2), cThinDiameter, 3 * sunkenDepth + notchDepth, "Rectangle", 0, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dIc3), cThinDiameter, 6 * sunkenDepth + 2 * notchDepth, "Rectangle", 0, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dCep), cThinDiameter, 7 * sunkenDepth + 2 * notchDepth, "Rectangle", 0, null, false);
        }
    }
    else
    {
        // --- Custom Form Tool Alternate ---
        double depthV0 = 6 * sunkenDepth + 3 * notchDepth;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(0), vMidDiameter, depthV0, "Rectangle", 0, null, false);

        if (S.BaseDoorWidth > xLimit && S.BaseDoorHeight > yLimit)
        {
            double dCep = 13 * sunkenWidth + 8 * notchWidth + g;
            double depthCep = 7 * sunkenDepth + 2 * notchDepth;
            
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dCep), vMidDiameter, depthCep, "Rectangle", 0, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(dCep), cThinDiameter, depthCep, "Rectangle", 0, null, false);
        }
    }

    // --- Window Cutout & Glass Rebate ---
    double windowDist = 13 * sunkenWidth + 8 * notchWidth + g;

    // Cutout the front glass drop using PocketOperation (It natively hollows out the window hole as requested)
    doorFinal = S.PocketOperation(doorFinal, GetRectPts(windowDist), windowDepthFront, false);
    
    // Automatically handles the back rebate rectangle cut and applies the Glass Brep overlay material 
    doorFinal = S.AddGlass(doorFinal, windowDepthBack, windowDist - 10);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)