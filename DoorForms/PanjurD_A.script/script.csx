// =============================================================================
//  403_Panjur_D_A.script  (C# translation of modelLibrary/403_Panjur_D.model/script.lua)
// =============================================================================
//  Inclined-louver ("Panjur D") door: two stacked sections of ramped louver
//  slats. The top section is `th` tall starting at margin `aa`; the bottom
//  section fills the remainder, separated from the top by gap `d`. Each section
//  is divided into bands ~`b` tall; every band is an inclined pocket that ramps
//  from `startingDepth` at its lower edge to `finalDepth` at its upper edge,
//  producing the angled blind/louver look.
//
//  Optional features:
//    extEdgeVtoolExist  outer-edge chamfer (depth, 0:off)
//    edgeCornerRExist   outer corner radius (radius, 0:off)
//
//  NOTE: the Lua rough/fine tool passes (cW/cT) and side passes are CNC
//  toolpath detail with no csx primitive; each band is modelled as one inclined
//  wedge (InclinedPocketOperation), which reproduces the visible solid.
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
    double th               = 300;  // Ust kenardan ic kenara mesafe (top section height)
    double d                = 0;    // Ust ve alt bolum arasi mesafe (gap)
    double a                = 70;   // Kenardan ic kenara mesafe (side margin)
    double aa               = 30;   // Dar kapaklar icin dis kenardan ic kenara mesafe
    double b                = 50;   // Bir egimli yuzeyin / panjur yuksekligi (band height)
    double cW               = 20;   // Kaba talas / panjur bicak capi
    double cT               = 5;    // Ince tarama bicak capi (0: calismaz)
    double step             = 0.7;  // Acili yuzey tarama yan adim mesafesi
    double startingDepth    = 0;    // Panjur yuzey tarama baslangic derinligi
    double finalDepth       = 8;    // Panjur yuzey tarama bitis derinligi
    double extEdgeVtoolExist = 5;   // Dis kenarlarda pah islemi (Var:Derinlik / Yok:0)
    double edgeCornerRExist = 0;    // Dis kenar kose radus (Var:Yaricap / Yok:0)

    // --- Parse User Parameters ---
    foreach (Par p in parameters)
    {
        if (p.name == "minimum")           minimum = p.value;
        if (p.name == "limit")             limit = p.value;
        if (p.name == "th")                th = p.value;
        if (p.name == "d")                 d = p.value;
        if (p.name == "a")                 a = p.value;
        if (p.name == "aa")                aa = p.value;
        if (p.name == "b")                 b = p.value;
        if (p.name == "cW")                cW = p.value;
        if (p.name == "cT")                cT = p.value;
        if (p.name == "step")              step = p.value;
        if (p.name == "startingDepth")     startingDepth = p.value;
        if (p.name == "finalDepth")        finalDepth = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist")  edgeCornerRExist = p.value;
    }

    // --- Hard minimum-size guard ---
    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    // --- Section-fit guard (mirrors Lua: sum = 2*aa + th + d + 2*b) ---
    double sum = 2 * aa + th + d + 2 * b;
    if (S.BaseDoorHeight <= sum)
        return new DoorResult(baseDoor);

    if (b <= 0) return new DoorResult(baseDoor);

    double bh = S.BaseDoorHeight - th - d - 2 * aa; // bottom section height

	var doorFinal = S.AdjustEdgeStrips(parameters);

    double GetVWidth(double angle, double depth) => 2.0 * depth * Math.Tan((angle / 2.0) * (Math.PI / 180.0));

    // --- Custom inclined-pocket cutter ---
    // The built-in InclinedPocketOperation lofts two open rectangles into an
    // uncapped shell, so Brep.Difference silently no-ops. This builds a CLOSED
    // wedge by extruding a planar side-trapezoid (in the height/depth plane)
    // across the door width, then differencing it out. Depth is positive into
    // the material, matching Rectangle/SunkenFrame convention.
    //   xLeft/xRight : louver span across width (local x, measured from left)
    //   yLow/yHigh   : band extent up the height (local y, from bottom)
    //   startDepth   : cut depth at yLow ; endDepth : cut depth at yHigh
    List<Brep> CutInclinedBand(List<Brep> breps, double xLeft, double xRight,
                               double yLow, double yHigh, double startDepth, double endDepth)
    {
        double eps = 0.05;
        Plane plane = S.BaseDoorPlane;

        // local (lx from left, ly from bottom, lz into material) -> WCS
        Point3D L(double lx, double ly, double lz) =>
            sds_trans(new Point3D(S.BaseDoorMax.X - lx, S.BaseDoorMin.Y + ly, lz), plane, WCS());

        // Side trapezoid at lx = xLeft, lying in the constant-x (height/depth) plane.
        var A = L(xLeft, yLow,  -eps);       // surface, low edge (lifted above face)
        var B = L(xLeft, yHigh, -eps);       // surface, high edge
        var C = L(xLeft, yHigh, endDepth);   // deep, high edge
        var D = L(xLeft, yLow,  startDepth); // shallow, low edge

        Brep cutter;
        try
        {
            var region = new Region(new LinearPath(new List<Point3D> { A, B, C, D, A }));
            var extrudeVec = new Vector3D(A, L(xRight, yLow, -eps)); // across the width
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

    // --- Helper: cut one section of ramped louver bands ---
    // yBase = y of the section's first (lowest) band edge; height = total section height.
    void CutSection(double yBase, double height)
    {
        if (height <= 0) return;

        int howMany = (int)Math.Floor(height / b);
        if ((height / b) - howMany > 0.5) howMany += 1;
        if (howMany < 1) howMany = 1;

        double mB = height / howMany;

        for (int i = 0; i < howMany; i++)
        {
            double yLow  = yBase + i * mB;
            double yHigh = yBase + (i + 1) * mB;

            // Inclined ramp: startingDepth at the lower edge (min.Y) -> finalDepth at the upper edge (max.Y)
            doorFinal = CutInclinedBand(doorFinal, a, S.BaseDoorWidth - a, yLow, yHigh, startingDepth, finalDepth);
        }
    }

    // --- 3. Top section (height th, starting at aa) ---
    CutSection(aa, th);

    // --- 4. Bottom section (height bh, starting at aa + th + d) ---
    CutSection(aa + th + d, bh);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)
