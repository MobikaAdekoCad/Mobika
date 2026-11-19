// 610_KARYA_B

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Parameters
    double minimum = 150;
    double limit = 250;
    double a = 50; // Kenardan acili V - ic kenara mesafe
    double aa = 40; // Dar kapaklar icin dis kenardan ic kenara mesafe
    double aV = 90; // Acili V uc acisi
    double c = 5; // Cita genisligi
    double blockNoX = 2; // X yonu cam adedi(*0* ise programdaki limitlere gore gelir)
    double blockNoY = 3; // Y yonu cam adedi(*0* ise programdaki limitlere gore gelir)
    double cT = 6; // Cam yeri kesim bicak capi
    double cW = 20; // Cam yeri tarama bicak capi
    double windowDepthFront = 11; // mm, Cam yeri onden kesim derinligi
    double windowDepthBack = 8; // mm, Cam yeri-fatura derinligi
    double intEdgeVtoolExist = 6; // Ic kenar acili V Kanal islemi var mi?(Var:Derinlik/Yok:0)
    double extEdgeVtoolExist = 4; // Dis kenarlarda pah islemi var mi?(Var:Derinlik/Yok:0)
    double edgeCornerRExist = 0; // Dis kenar kose radus var mi?(Var:Yaricap/Yok:0)

    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "c") c = p.value;
        if (p.name == "blockNoX") blockNoX = p.value;
        if (p.name == "blockNoY") blockNoY = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "cW") cW = p.value;
        if (p.name == "windowDepthFront") windowDepthFront = p.value;
        if (p.name == "windowDepthBack") windowDepthBack = p.value;
        if (p.name == "intEdgeVtoolExist") intEdgeVtoolExist = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    var X = S.BaseDoorWidth;
    var Y = S.BaseDoorHeight;

    if (X < minimum || Y < minimum)
        return new DoorResult(baseDoor);

    // Local function to calculate width
	double CalculateWidth(double ang, double d, double tol) => (2.0 * d * System.Math.Tan((ang / 2.0) * (System.Math.PI / 180.0)) - tol);

    // Narrow door offset adjustment
    double ust = a;
    if (aa <= 0) aa = a;

    if (X < limit && Y < limit)
    {
        ust = aa;
        a = aa;
    }
    else if (Y < limit && X > limit)
    {
        ust = aa;
    }
    else if (X < limit && Y > limit)
    {
        a = aa;
    }

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // 1. Corner fillets
    if (edgeCornerRExist > 0)
    {
        double q = Math.Tan(Math.PI / 8.0);
        var bulges = new List<double> { 0, -q, 0 };

        var luc = new List<Point3D> { new Point3D(0, 0, 0), new Point3D(0, edgeCornerRExist, 0), new Point3D(edgeCornerRExist, 0, 0) };
        var ruc = new List<Point3D> { new Point3D(X, 0, 0), new Point3D(X - edgeCornerRExist, 0, 0), new Point3D(X, edgeCornerRExist, 0) };
        var rlc = new List<Point3D> { new Point3D(X, Y, 0), new Point3D(X, Y - edgeCornerRExist, 0), new Point3D(X - edgeCornerRExist, Y, 0) };
        var llc = new List<Point3D> { new Point3D(0, Y, 0), new Point3D(edgeCornerRExist, Y, 0), new Point3D(0, Y - edgeCornerRExist, 0) };

        doorFinal = S.PocketOperation(doorFinal, luc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, ruc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rlc, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, llc, doorThickness, false, bulges);
    }

    // Dynamic Block Calculation based on limits
    var xLimit1 = 400;
    var xLimit2 = 800;
    var xLimit3 = 1200;

    var yLimit1 = 400;
    var yLimit2 = 800;
    var yLimit3 = 1200;

    if (blockNoX == 0)
    {
        if (X >= xLimit1 && X < xLimit2) blockNoX = 2;
        else if (X >= xLimit2 && X < xLimit3) blockNoX = 3;
        else if (X >= xLimit3) blockNoX = 4;
        else blockNoX = 1;
    }

    if (blockNoY == 0)
    {
        if (Y >= yLimit1 && Y < yLimit2) blockNoY = 2;
        else if (Y >= yLimit2 && Y < yLimit3) blockNoY = 3;
        else if (Y >= yLimit3) blockNoY = 4;
        else blockNoY = 1;
    }

    double sunkenWidth = intEdgeVtoolExist * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double stepX = (blockNoX - 1);
    double stepY = (blockNoY - 1);
    double innerX = X - 2 * a - 2 * sunkenWidth - stepX * c - stepX * 2 * sunkenWidth;
    double innerY = Y - 2 * ust - 2 * sunkenWidth - stepY * c - stepY * 2 * sunkenWidth;
    
    // Safety check to avoid negative geometry
    if (innerX <= 0 || innerY <= 0) return new DoorResult(doorFinal);

    double correctedblockX = innerX / blockNoX;
    double correctedblockY = innerY / blockNoY;

    // 2. Outer Edge Bevel
    if (extEdgeVtoolExist > 0)
    {
        double sunkenWidth3 = extEdgeVtoolExist * Math.Tan((Math.PI * aV / 180.0) / 2.0);
        double outerVWidth = sunkenWidth3 * 2.0;
        var extGroovePtList = new List<Point3D> {
            new Point3D(0, 0, 0), 
            new Point3D(X, 0, 0),
            new Point3D(X, Y, 0), 
            new Point3D(0, Y, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePtList, outerVWidth, extEdgeVtoolExist, "V-Shape", aV, null, false);
    }

    // Calculate V-tool width based on depth and angle
    double innerVToolWidth = 2.0 * intEdgeVtoolExist * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    // 3. Inner pockets (Windows)
    for (int i = 0; i < blockNoX; i++)
    {
        double x1 = a + i * (2 * sunkenWidth + correctedblockX + c);
        double x2 = x1 + 2 * sunkenWidth + correctedblockX;

        for (int j = 0; j < blockNoY; j++)
        {
            double y1 = ust + j * (2 * sunkenWidth + correctedblockY + c);
            double y2 = y1 + 2 * sunkenWidth + correctedblockY;

            // V-Groove around the window
            if (intEdgeVtoolExist > 0)
            {
                // Trace the outer perimeter of the window bevel
                var vGrooveCenterOffset = innerVToolWidth / 2.0;
                var vGroovePtList = new List<Point3D> {
                    new Point3D(x1 + vGrooveCenterOffset, y1 + vGrooveCenterOffset, 0),
                    new Point3D(x2 - vGrooveCenterOffset, y1 + vGrooveCenterOffset, 0),
                    new Point3D(x2 - vGrooveCenterOffset, y2 - vGrooveCenterOffset, 0),
                    new Point3D(x1 + vGrooveCenterOffset, y2 - vGrooveCenterOffset, 0),
                    new Point3D(x1 + vGrooveCenterOffset, y1 + vGrooveCenterOffset, 0)
                };
                doorFinal = S.PolylineOperationV2(doorFinal, vGroovePtList, innerVToolWidth, intEdgeVtoolExist, "V-Shape", aV, null, false);
            }

            // Front Window Cutout
            var cutoutPtList = new List<Point3D> {
                new Point3D(x1 + sunkenWidth, y1 + sunkenWidth, 0),
                new Point3D(x2 - sunkenWidth, y1 + sunkenWidth, 0),
                new Point3D(x2 - sunkenWidth, y2 - sunkenWidth, 0),
                new Point3D(x1 + sunkenWidth, y2 - sunkenWidth, 0),
                new Point3D(x1 + sunkenWidth, y1 + sunkenWidth, 0)
            };
            doorFinal = S.PocketOperation(doorFinal, cutoutPtList, windowDepthFront, false);
        }
    }

    // 4. Glass Back Depth Cutout (Single large pocket on the back)
    double glassBackInsetX = a + sunkenWidth - (cW / 2.0); // Extending outwards slightly for the fatura
    double glassBackInsetY = ust + sunkenWidth - (cW / 2.0);
    
    // Safety check for back pocket dimensions
    if (glassBackInsetX > 0 && glassBackInsetY > 0)
    {
        var glassBackPtList = new List<Point3D> {
            new Point3D(glassBackInsetX, glassBackInsetY, 0),
            new Point3D(X - glassBackInsetX, glassBackInsetY, 0),
            new Point3D(X - glassBackInsetX, Y - glassBackInsetY, 0),
            new Point3D(glassBackInsetX, Y - glassBackInsetY, 0),
            new Point3D(glassBackInsetX, glassBackInsetY, 0)
        };
        // Use true for 'onBack' to carve from the glass plane
        doorFinal = S.PocketOperation(doorFinal, glassBackPtList, windowDepthBack, true);
        
        // Add Glass entity
        // The inset passed to AddGlass is relative to the BaseDoorWidth/Height
        doorFinal = S.AddGlass(doorFinal, windowDepthBack, glassBackInsetX);
    }


    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)