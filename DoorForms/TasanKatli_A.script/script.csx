// 109_CKLAS9_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Parameters mapped from Lua
    double minimum = 150;
    double limit = 250;
    double a = 60;
    double aa = 30;
    double t = 2;
    double c1 = 3;
    double c2 = 10;
    double d1 = 8;
    double d2 = 3;
    double d3 = 5;
    double g = 30;
    double vToolAngle = 120;
    double vToolDiameter = 60;
    double cToolDiameter1 = 5;
    double cToolDiameter2 = 30;
    double cToolDiameter3 = 20;
    double cToolDiameter4 = 35;

    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "t") t = p.value;
        if (p.name == "c1") c1 = p.value;
        if (p.name == "c2") c2 = p.value;
        if (p.name == "d1") d1 = p.value;
        if (p.name == "d2") d2 = p.value;
        if (p.name == "d3") d3 = p.value;
        if (p.name == "g") g = p.value;
        if (p.name == "vToolAngle") vToolAngle = p.value;
        if (p.name == "vToolDiameter") vToolDiameter = p.value;
        if (p.name == "cToolDiameter1") cToolDiameter1 = p.value;
        if (p.name == "cToolDiameter2") cToolDiameter2 = p.value;
        if (p.name == "cToolDiameter3") cToolDiameter3 = p.value;
        if (p.name == "cToolDiameter4") cToolDiameter4 = p.value;
    }

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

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

    double m1 = d1 * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
    double m2 = d2 * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
    double m3 = d3 * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);

    // Local function to generate rectangle point loops
    List<Point3D> GetRectPts(double offsetX, double offsetY)
    {
        return new List<Point3D> {
            new Point3D(offsetX, offsetY, 0),
            new Point3D(S.BaseDoorWidth - offsetX, offsetY, 0),
            new Point3D(S.BaseDoorWidth - offsetX, S.BaseDoorHeight - offsetY, 0),
            new Point3D(offsetX, S.BaseDoorHeight - offsetY, 0),
            new Point3D(offsetX, offsetY, 0)
        };
    }

    // 1. Notch (Layer 5MM)
    double o1_x = a + cToolDiameter1 / 2.0;
    double o1_y = ust + cToolDiameter1 / 2.0;
    doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o1_x, o1_y), cToolDiameter1, t, "Rectangle", 0, null, false);

    // 2. Base Clearance (Layer 30MM)
    double o2_x = a + c1 + m1 + cToolDiameter2 / 2.0;
    double o2_y = ust + c1 + m1 + cToolDiameter2 / 2.0;
    doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o2_x, o2_y), cToolDiameter2, d1 + t-0.01, "Rectangle", 0, null, false);

    // 3. V120 Angled Surface #2
    double o3_x = a + c1 + m1; 
    double o3_y = ust + c1 + m1;
    double fullVWidth1 = 2 * (t + d1) * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
    doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o3_x, o3_y), fullVWidth1, t + d1, "V-Shape", vToolAngle, null, false);

    if (S.BaseDoorWidth > 300 && S.BaseDoorHeight > 300)
    {
        // 4. Notch 5 (Layer 20MM)
        double o4_x = a + c1 + m1 + g + m2 + c2 - cToolDiameter3 / 2.0;
        double o4_y = ust + c1 + m1 + g + m2 + c2 - cToolDiameter3 / 2.0;
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o4_x, o4_y), cToolDiameter3, d3-0.01, "Rectangle", 0, null, false);

        // 5. V120 Angled Surface #4
        double o5_x = a + c1 + m1 + g;
        double o5_y = ust + c1 + m1 + g;
        double fullVWidth4 = 2 * (t + d1) * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o5_x, o5_y), fullVWidth4, t + d1, "V-Shape", vToolAngle, null, false);

        // 6. V120 Angled Surface #6
        double o6_x = a + c1 + m1 + g + m2 + c2;
        double o6_y = ust + c1 + m1 + g + m2 + c2;
        double fullVWidth6 = 2 * d3 * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
        doorFinal = S.PolylineOperationV2(doorFinal, GetRectPts(o6_x, o6_y), fullVWidth6, d3, "V-Shape", vToolAngle, null, false);
    }

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)