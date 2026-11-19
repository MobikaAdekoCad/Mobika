// =============================================================================
//  404_Panjur_H_A.script  (C# translation of modelLibrary/404_Panjur_H.model/script.lua)
// =============================================================================
//  Inclined-louver ("Panjur H") door: a single section of ramped louver slats
//  spanning the full inner height (Y - 2*ust), with side margins a / aa. Each
//  band (~b tall) is an inclined pocket ramping from startingDepth at its lower
//  edge to finalDepth at its upper edge, producing the angled blind look.
//
//  Optional features:
//    sideGroove         thin perimeter channel (cT tool) around the louver field
//    extEdgeVtoolExist  outer-edge chamfer (depth, 0:off)
//    edgeCornerRExist   outer corner radius (radius, 0:off)
//
//  NOTE: panjurVToolExist and the Lua rough/fine tool passes (cW/cT, sols/sags,
//  scaleDepth, joinPolylines, step) are CNC toolpath strategy with no csx
//  primitive; each band is modelled as one inclined wedge (InclinedPocketOperation).
// =============================================================================

using devDept.Eyeshot.Entities;
using devDept.Geometry;
using static adekoCAD.Functions;

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // --- Default Parameters (match data.json) ---
    double minimum          = 150;  // X-Y minimum kenar uzunlugu
    double limit            = 250;  // X-Y icin kucuk kapak deseni limit degeri
    double a                = 70;   // Kenardan ic kenara mesafe (side margin)
    double aa               = 40;   // Dar kapaklar icin dis kenardan ic kenara mesafe
    double b                = 50;   // Bir egimli yuzeyin / panjur yuksekligi (band height)
    double panjurVToolExist = 1;    // Ozel acili panjur bicagi var mi? (Evet:1 / Hayir:0)
    double cW               = 10;   // Kaba talas / panjur bicak capi
    double cT               = 6;    // Ince tarama bicak capi (0: calismaz)
    double sideGroove       = 1;    // cT takim ile panjur kenarlarinda kanal (Evet:1 / Hayir:0)
    double step             = 3;    // Acili yuzey tarama yan adim mesafesi
    double startingDepth    = 2;    // Panjur yuzey tarama baslangic derinligi
    double finalDepth       = 10;   // Panjur yuzey tarama bitis derinligi
    double extEdgeVtoolExist = 0;   // Dis kenarlarda pah islemi (Var:Derinlik / Yok:0)
    double edgeCornerRExist = 0;    // Dis kenar kose radus (Var:Yaricap / Yok:0)

    // --- Parse User Parameters ---
    foreach (Par p in parameters)
    {
        if (p.name == "minimum")           minimum = p.value;
        if (p.name == "limit")             limit = p.value;
        if (p.name == "a")                 a = p.value;
        if (p.name == "aa")                aa = p.value;
        if (p.name == "b")                 b = p.value;
        if (p.name == "panjurVToolExist")  panjurVToolExist = p.value;
        if (p.name == "cW")                cW = p.value;
        if (p.name == "cT")                cT = p.value;
        if (p.name == "sideGroove")        sideGroove = p.value;
        if (p.name == "step")              step = p.value;
        if (p.name == "startingDepth")     startingDepth = p.value;
        if (p.name == "finalDepth")        finalDepth = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist")  edgeCornerRExist = p.value;
    }

    // --- Hard minimum-size guard ---
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    // --- Narrow-door margin logic (mirrors Lua) ---
    double ust = a;
    if (aa <= 0) aa = a;

    if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit)
    {
        ust = aa;
        a   = aa;
    }
    else if (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
    {
        ust = aa;
    }
    else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
    {
        a = aa;
    }

    if (b <= 0) return new DoorResult(baseDoor);
    if (cT == 0) cT = cW;

	var doorFinal = S.AdjustEdgeStrips(parameters);

    double GetVWidth(double angle, double depth) => 2.0 * depth * Math.Tan((angle / 2.0) * (Math.PI / 180.0));

    // --- Custom inclined-pocket cutter ---
    // The built-in InclinedPocketOperation lofts two open rectangles into an
    // uncapped shell, so Brep.Difference silently no-ops. This builds a CLOSED
    // wedge by extruding a planar side-trapezoid (in the height/depth plane)
    // across the door width, then differencing it out. Depth positive into material.
    List<Brep> CutInclinedBand(List<Brep> breps, double xLeft, double xRight,
                               double yLow, double yHigh, double startDepth, double endDepth)
    {
        double eps = 0.05;
        Plane plane = S.BaseDoorPlane;

        Point3D L(double lx, double ly, double lz) =>
            sds_trans(new Point3D(S.BaseDoorMax.X - lx, S.BaseDoorMin.Y + ly, lz), plane, WCS());

        var A = L(xLeft, yLow,  -eps);
        var B = L(xLeft, yHigh, -eps);
        var C = L(xLeft, yHigh, endDepth);
        var D = L(xLeft, yLow,  startDepth);

        Brep cutter;
        try
        {
            var region = new Region(new LinearPath(new List<Point3D> { A, B, C, D, A }));
            var extrudeVec = new Vector3D(A, L(xRight, yLow, -eps));
            cutter = region.ExtrudeAsBrep(extrudeVec);
        }
        catch { return breps; }

        cutter.MaterialName = S.MaterialName;
        cutter.ColorMethod = S.ColorMethod;
        cutter.Regen(1);

        for (int i = 0; i < breps.Count; i++)
        {
            try
            {
                var diff = Brep.Difference(breps[i], cutter);
                if (diff != null && diff.Length > 0) breps[i] = diff[0];
            }
            catch { }
        }
        return breps;
    }


    List<Point3D> GetRect(double insetX, double insetY)
    {
        return new List<Point3D> {
            new Point3D(insetX, insetY, 0),
            new Point3D(S.BaseDoorWidth - insetX, insetY, 0),
            new Point3D(S.BaseDoorWidth - insetX, S.BaseDoorHeight - insetY, 0),
            new Point3D(insetX, S.BaseDoorHeight - insetY, 0),
            new Point3D(insetX, insetY, 0)
        };
    }

    // --- 1. Outer Corner Radii (edgeCornerRExist) ---
    if (edgeCornerRExist > 0)
    {
        double r = edgeCornerRExist;
        double q = Math.Tan(Math.PI / 8);
        var bulges = new List<double> { 0, -q, 0 };

        var blPts = new List<Point3D> { new Point3D(0, 0, 0), new Point3D(0, r, 0), new Point3D(r, 0, 0) };
        var brPts = new List<Point3D> { new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - r, 0, 0), new Point3D(S.BaseDoorWidth, r, 0) };
        var trPts = new List<Point3D> { new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - r, 0), new Point3D(S.BaseDoorWidth - r, S.BaseDoorHeight, 0) };
        var tlPts = new List<Point3D> { new Point3D(0, S.BaseDoorHeight, 0), new Point3D(r, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - r, 0) };

        doorFinal = S.PocketOperation(doorFinal, blPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, brPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, trPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, tlPts, doorThickness, false, bulges);
    }

    // --- 2. Outer-edge chamfer (extEdgeVtoolExist) ---
    if (extEdgeVtoolExist > 0)
    {
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(0, 0), GetVWidth(90, extEdgeVtoolExist), extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 3. Inclined louver bands (full inner height, single section) ---
    double fieldHeight = S.BaseDoorHeight - 2 * ust;
    if (fieldHeight > 0 && a * 2.0 < S.BaseDoorWidth)
    {
        int howMany = (int)Math.Floor(fieldHeight / b);
        if ((fieldHeight / b) - howMany > 0.5) howMany += 1;
        if (howMany < 1) howMany = 1;

        double mB = fieldHeight / howMany;

        for (int i = 0; i < howMany; i++)
        {
            double yLow  = ust + i * mB;
            double yHigh = ust + (i + 1) * mB;

            // Inclined ramp: startingDepth at the lower edge -> finalDepth at the upper edge
            doorFinal = CutInclinedBand(doorFinal, a, S.BaseDoorWidth - a, yLow, yHigh, startingDepth, finalDepth);
        }
    }

    // --- 4. Side groove (sideGroove): thin perimeter channel around louver field ---
    if (sideGroove != 0)
    {
        double distance  = a   + cT / 2.0 - 0.2;
        double distance2 = ust + cT / 2.0;

        var bottomH = new List<Point3D> { new Point3D(a, distance2, 0), new Point3D(S.BaseDoorWidth - a, distance2, 0) };
        var rightV  = new List<Point3D> { new Point3D(S.BaseDoorWidth - distance, ust, 0), new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight - ust, 0) };
        var leftV   = new List<Point3D> { new Point3D(distance, ust, 0), new Point3D(distance, S.BaseDoorHeight - ust, 0) };

        doorFinal = S.PolylineOperationV2(doorFinal, bottomH, cT, finalDepth, "Rectangle", 0, null, false);
        doorFinal = S.PolylineOperationV2(doorFinal, rightV,  cT, finalDepth, "Rectangle", 0, null, false);
        doorFinal = S.PolylineOperationV2(doorFinal, leftV,   cT, finalDepth, "Rectangle", 0, null, false);
    }

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)
