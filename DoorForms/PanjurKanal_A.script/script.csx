// =============================================================================
//  401_PKANAL_A.script  (C# translation of modelLibrary/401_PKANAL.model/script.lua)
// =============================================================================
//  Channel-groove ("P Kanal") door: a recessed perimeter V-frame at offset
//  (a, ust) plus a field of evenly-spaced horizontal channel grooves cut into
//  the raised center panel with a radiused form bit (K_Form).
//
//  Optional features:
//    intGrooveExist     center channel grooves depth (0:off) -- default on
//    extEdgeVtoolExist  outer-edge chamfer (depth, 0:off)
//    edgeCornerRExist   outer corner radius (radius, 0:off)
//
//  NOTE: the perimeter frame is cut with a V-Shape polyline groove (not the
//  dedicated Sunken* operations), matching 400PANJUR_A / 215Sunken_A precedent.
// =============================================================================

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // --- Default Parameters (match data.json) ---
    double minimum          = 150;  // X-Y minimum kenar uzunlugu
    double limit            = 250;  // X-Y icin kucuk kapak deseni limit degeri
    double a                = 70;   // Kenardan acili V - ic kenara mesafe
    double aa               = 30;   // Dar kapaklar icin dis kenardan ic kenara mesafe
    double ad               = 6;    // Tarama / acili V derinligi (sunkenDepth)
    double aV               = 120;  // Acili V uc acisi
    double gaps             = 20;   // Ic kanallar arasi mesafe (yaklasik)
    double intGrooveExist   = 2;    // Ic kanal islemi (Var:Derinlik / Yok:0)
    double extEdgeVtoolExist = 0;   // Dis kenarlarda pah islemi (Var:Derinlik / Yok:0)
    double edgeCornerRExist = 0;    // Dis kenar kose radus (Var:Yaricap / Yok:0)

    // Local from Lua (channel bit diameter for the K_Form center grooves)
    double cT               = 6;    // Kanal form bicak capi

    // --- Parse User Parameters ---
    foreach (Par p in parameters)
    {
        if (p.name == "minimum")           minimum = p.value;
        if (p.name == "limit")             limit = p.value;
        if (p.name == "a")                 a = p.value;
        if (p.name == "aa")                aa = p.value;
        if (p.name == "ad")                ad = p.value;
        if (p.name == "aV")                aV = p.value;
        if (p.name == "gaps")              gaps = p.value;
        if (p.name == "intGrooveExist")    intGrooveExist = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist")  edgeCornerRExist = p.value;
        if (p.name == "cT")                cT = p.value;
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

    // --- Sunken width derived from V angle & depth ---
    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    // --- Calculated minimum-size guard (frame must fit) ---
    double minXCalculated = 2 * a   + 2 * sunkenWidth;
    double minYCalculated = 2 * ust + 2 * sunkenWidth;
    if (S.BaseDoorWidth < minXCalculated || S.BaseDoorHeight < minYCalculated)
        return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // --- Helpers ---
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
    double GetVWidth(double angle, double depth) => 2.0 * depth * Math.Tan((angle / 2.0) * (Math.PI / 180.0));

    // --- 1. Outer Corner Radii (edgeCornerRExist) ---
    if (edgeCornerRExist > 0)
    {
        double r = edgeCornerRExist;
        double q = Math.Tan(Math.PI / 8);
        var bulges = new List<double> { 0, -q, 0 };

        var blPts = new List<Point3D> {
            new Point3D(0, 0, 0), new Point3D(0, r, 0), new Point3D(r, 0, 0) };
        var brPts = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - r, 0, 0), new Point3D(S.BaseDoorWidth, r, 0) };
        var trPts = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - r, 0), new Point3D(S.BaseDoorWidth - r, S.BaseDoorHeight, 0) };
        var tlPts = new List<Point3D> {
            new Point3D(0, S.BaseDoorHeight, 0), new Point3D(r, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - r, 0) };

        doorFinal = S.PocketOperation(doorFinal, blPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, brPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, trPts, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, tlPts, doorThickness, false, bulges);
    }

    // --- 2. Perimeter sunken V-frame (sunkenFrame at offset a / ust) ---
    var framePts = GetRect(a + sunkenWidth, ust + sunkenWidth);
    doorFinal = S.PolylineOperationV2(doorFinal, framePts, GetVWidth(aV, ad), ad, "V-Shape", aV, null, false);

    // --- 3. Outer-edge chamfer (extEdgeVtoolExist) ---
    if (extEdgeVtoolExist > 0)
    {
        doorFinal = S.PolylineOperationV2(doorFinal, GetRect(0, 0), GetVWidth(90, extEdgeVtoolExist), extEdgeVtoolExist, "V-Shape", 90, null, false);
    }

    // --- 4. Center channel grooves (intGrooveExist, K_Form radiused form bit) ---
    if (intGrooveExist > 0)
    {
        double gobekGenislik = S.BaseDoorHeight - 2 * ust - 2 * sunkenWidth; // center field height
        double offset        = a + sunkenWidth;                              // horizontal inset of channels

        if (gaps > 0 && gobekGenislik > 0 && offset * 2.0 < S.BaseDoorWidth)
        {
            int stepX = (int)Math.Floor(gobekGenislik / gaps);
            if ((gobekGenislik / gaps) - stepX >= 0.5) stepX += 1;

            double aprxGaps = gobekGenislik / (stepX + 1);
            double e        = ust + sunkenWidth + aprxGaps;

            for (int i = 0; i < stepX; i++)
            {
                double y = e + i * aprxGaps;
                var linePts = new List<Point3D> {
                    new Point3D(offset, y, 0),
                    new Point3D(S.BaseDoorWidth - offset, y, 0)
                };
                doorFinal = S.PolylineOperationV2(doorFinal, linePts, cT, intGrooveExist, "D-Shape", 0, null, false);
            }
        }
    }

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)
