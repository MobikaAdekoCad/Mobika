// WindowPattern_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Parameters
    double minimum = 150;
    double limit = 250;
    double a = 30;
    double aa = 30;
    double en = 2;
    double boy = 3;
    double vToolAngle = 120;
    double d = 6;
    double k = 1;
    double g = 10;
    double c = 2.5;
    double t = 2;
    double p = 12;
    double cToolDiameter = 5;
    double cToolThick = 30;
    double glassRearDepth = 8;
    double edgeCornerRExist = 0;

    foreach (Par par in parameters)
    {
        if (par.name == "minimum") minimum = par.value;
        if (par.name == "limit") limit = par.value;
        if (par.name == "a") a = par.value;
        if (par.name == "aa") aa = par.value;
        if (par.name == "en") en = par.value;
        if (par.name == "boy") boy = par.value;
        if (par.name == "vToolAngle") vToolAngle = par.value;
        if (par.name == "d") d = par.value;
        if (par.name == "k") k = par.value;
        if (par.name == "g") g = par.value;
        if (par.name == "c") c = par.value;
        if (par.name == "t") t = par.value;
        if (par.name == "p") p = par.value;
        if (par.name == "cToolDiameter") cToolDiameter = par.value;
        if (par.name == "cToolThick") cToolThick = par.value;
        if (par.name == "glassRearDepth") glassRearDepth = par.value;
        if (par.name == "edgeCornerRExist") edgeCornerRExist = par.value;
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

    if (S.BaseDoorWidth < 2 * a + 2 * c || S.BaseDoorHeight < 2 * ust + 2 * c)
        return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // 1. Corner fillets
    if (edgeCornerRExist > 0)
    {
        double q = Math.Tan(Math.PI / 8.0);
        var bulges = new List<double> { 0, -q, 0 };

        var luc = new List<Point3D> { new Point3D(0, 0, 0), new Point3D(0, edgeCornerRExist, 0), new Point3D(edgeCornerRExist, 0, 0) };
        var ruc = new List<Point3D> { new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, 0, 0), new Point3D(S.BaseDoorWidth, edgeCornerRExist, 0) };
        var rlc = new List<Point3D> { new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerRExist, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, S.BaseDoorHeight, 0) };
        var llc = new List<Point3D> { new Point3D(0, S.BaseDoorHeight, 0), new Point3D(edgeCornerRExist, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - edgeCornerRExist, 0) };

        doorFinal = S.PocketOperation(doorFinal, luc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, ruc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rlc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, llc, doorThickness, false, bulges);
    }

    double m = d * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
    double n = k * Math.Tan((Math.PI * vToolAngle / 180.0) / 2.0);
    
    double x = (S.BaseDoorWidth - 2 * a - 2 * c) / en;
    double y = (S.BaseDoorHeight - 2 * ust - 2 * c) / boy;

        // 4. Center Pocket Cuts (Drop interiors)
    for (int i = 0; i < en; i++)
    {
        for (int j = 0; j < boy; j++)
        {
            double o2 = m + cToolDiameter / 2.0;
            double px1 = i * x + a + c + o2;
            double py1 = j * y + ust + c + o2;
            double px2 = px1 + x - 2 * o2;
            double py2 = py1 + y - 2 * o2;
            
            var pocketPts = new List<Point3D> {
                new Point3D(px1, py1, 0),
                new Point3D(px2, py1, 0),
                new Point3D(px2, py2, 0),
                new Point3D(px1, py2, 0),
                new Point3D(px1, py1, 0)
            };
            doorFinal = S.PocketOperation(doorFinal, pocketPts, p+0.01, false);
        }
    }

    // 2. V-Groove Windows
    for (int i = 0; i < en; i++)
    {
        for (int j = 0; j < boy; j++)
        {
            double px1 = i * x + a + c;
            double py1 = j * y + ust + c;
            double px2 = px1 + x;
            double py2 = py1 + y;

            double f_m = m;
            var framePoints = new List<Point3D> {
                new Point3D(px1 + f_m, py1 + f_m, 0),
                new Point3D(px2 - f_m, py1 + f_m, 0),
                new Point3D(px2 - f_m, py2 - f_m, 0),
                new Point3D(px1 + f_m, py2 - f_m, 0),
                new Point3D(px1 + f_m, py1 + f_m, 0)
            };
            doorFinal = S.PolylineOperationV2(doorFinal, framePoints, 2 * m, d, "V-Shape", vToolAngle, null, false);
        }
    }

    // 3. Outer Common Groove (5MM_CENTiK)
    double o1_x = a + cToolDiameter / 2.0;
    double o1_y = ust + cToolDiameter / 2.0;
    var centikPts = new List<Point3D> {
        new Point3D(o1_x, o1_y, 0),
        new Point3D(S.BaseDoorWidth - o1_x, o1_y, 0),
        new Point3D(S.BaseDoorWidth - o1_x, S.BaseDoorHeight - o1_y, 0),
        new Point3D(o1_x, S.BaseDoorHeight - o1_y, 0),
        new Point3D(o1_x, o1_y, 0)
    };
    doorFinal = S.PolylineOperationV2(doorFinal, centikPts, cToolDiameter, t+0.02, "Rectangle", 0, null, false);


    // 5. Rear Glass Frame (CAMLIK30MM_SF)
    double o3_x = a + c + m - n - g + cToolThick / 2.0;
    double o3_y = ust + c + m - n - g + cToolThick / 2.0;
    
    for (int i = 1; i < en; i++)
    {
        double vx = a + i * x + c;
        //doorFinal = S.LineOperation(doorFinal, glassRearDepth, new Point3D(vx, o3_y, 0), new Point3D(vx, S.BaseDoorHeight - o3_y, 0), cToolThick);
    }
    
    for (int j = 1; j < boy; j++)
    {
        double vy = ust + j * y + c;
       // doorFinal = S.LineOperation(doorFinal, glassRearDepth, new Point3D(o3_x, vy, 0), new Point3D(S.BaseDoorWidth - o3_x, vy, 0), cToolThick);
    }

    double o4_x = a + m - n - g + cToolThick / 2.0;
    double o4_y = ust + m - n - g + cToolThick / 2.0;
    var camlikPts = new List<Point3D> {
        new Point3D(o4_x, o4_y, 0),
        new Point3D(S.BaseDoorWidth - o4_x, o4_y, 0),
        new Point3D(S.BaseDoorWidth - o4_x, S.BaseDoorHeight - o4_y, 0),
        new Point3D(o4_x, S.BaseDoorHeight - o4_y, 0),
        new Point3D(o4_x, o4_y, 0)
    };
    //doorFinal = S.PolylineOperationV2(doorFinal, camlikPts, cToolThick, glassRearDepth, "Rectangle", 0, null, false);
    doorFinal = S.AddGlass(doorFinal, glassRearDepth, a);

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)