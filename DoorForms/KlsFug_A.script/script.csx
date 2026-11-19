// =============================================================================
//  810_KLSFUG_A.script  (TrueType mill-simulation port of 810_KLSFUG_A.model)
// =============================================================================
//  "KLSFUG A" -- an arch FAN of decorative grooves, machined via the TrueType
//  door simulation (Manufacture / Stock z-map), NOT solid booleans.
//   (1) a top ARCHED groove: springs at y = Y-2.5*ust (x = a .. X-a), crown at
//       (X/2, Y-ust). Sampled into points and milled with the cW tool.
//   (2) a FAN of vertical grooves at x = a + i*modSpacing (i = 0..nLines), each
//       running from the bottom rail (y = ust) up to the arch height at that x.
//       End rails (i = 0, nLines) use the cW tool, interior ones use the cT tool.
//   (3) a bottom groove from (a, ust) to (X-a, ust), cW tool.
//  All grooves cut to depth ad.
//
//  Engine: S.toolpathsBasicTools(resolution, W, H, depth, toolpaths, tools) mills
//  a fresh stock box and returns the Brep re-placed on the base plane. Grooves
//  are milled with S.ballTool(d) (rounded "Freze" channels). Each toolpath starts
//  above the surface, plunges, cuts, then retracts (the GCode lead-in rapids to
//  (100,100,Z+) first).
//
//  NOTE: TrueType mills a fresh rectangular stock from the top face only, so the
//  outer corner radius (edgeCornerRExist) and edge V-chamfer (extEdgeVtoolExist)
//  cannot be reproduced here -- data.json defaults both to 0, so they are omitted.
//
//  Parameters: minimum, limit, a, aa, ad, spacing, cT, cW,
//              extEdgeVtoolExist, edgeCornerRExist
// =============================================================================

using System;
using System.Collections.Generic;
using devDept.Eyeshot.Entities;
using devDept.Eyeshot.Milling;
using devDept.Geometry;

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // --- Default Parameters (match data.json) ---
    double minimum = 150; // X-Y minimum kenar uzunlugu
    double limit   = 250; // X-Y icin kucuk kapak deseni limit degeri
    double a       = 70;  // Kenardan acili V - ic kenara mesafe
    double aa      = 30;  // Dar kapaklar icin dis kenardan ic kenara mesafe
    double ad      = 8;   // Kanal derinligi (groove depth)
    double spacing = 70;  // Ic kanallar arasi mesafe (yaklasik)
    double cT      = 5;   // Ic / duz cizgi bicak capi
    double cW      = 10;  // Dis kanal bicak capi
    double extEdgeVtoolExist = 0; // Dis kenar pah (not reproducible on stock top)
    double edgeCornerRExist  = 0; // Dis kenar kose radus (not reproducible on stock)

    foreach (Par p in parameters)
    {
        if (p.name == "minimum")           minimum = p.value;
        if (p.name == "limit")             limit = p.value;
        if (p.name == "a")                 a = p.value;
        if (p.name == "aa")                aa = p.value;
        if (p.name == "ad")                ad = p.value;
        if (p.name == "spacing")           spacing = p.value;
        if (p.name == "cT")                cT = p.value;
        if (p.name == "cW")                cW = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "edgeCornerRExist")  edgeCornerRExist = p.value;
    }

    double W = S.BaseDoorWidth, H = S.BaseDoorHeight;

    // --- Narrow-door a/aa/ust adjustment (ported from Lua) ---
    double ust = a;
    if (aa <= 0) aa = a;
    if (W < limit && H < limit)       { ust = aa; a = aa; }
    else if (H < limit && W > limit)  { ust = aa; }
    else if (W < limit && H > limit)  { a = aa; }

    // Minimum-size guard
    if (W < minimum || H < minimum)
        return new DoorResult(baseDoor);
    if (cW <= 0) cW = 10;
    if (cT <= 0) cT = 5;
    if (spacing <= 0) spacing = 70;

    const double clearance = 5.0;   // lead-in / retract height above the surface
    const double resolution = 1.5;  // z-map grid step (mm): smaller = smoother/slower

    // Build one straight groove toolpath: lift above start, plunge to -ad, cut, retract.
    CompositeCurve Groove(List<Point3D> pts2D, double depth)
    {
        var path = new List<Point3D>();
        var f = pts2D[0];
        path.Add(new Point3D(f.X, f.Y, clearance));
        foreach (var p in pts2D) path.Add(new Point3D(p.X, p.Y, -depth));
        var l = pts2D[pts2D.Count - 1];
        path.Add(new Point3D(l.X, l.Y, clearance));
        return new CompositeCurve(new List<ICurve> { new LinearPath(path) });
    }

    // Build an arched groove toolpath as a REAL Arc (no tessellation). 3 points at
    // cut depth; a plunge line in and a retract line out wrap it. compositeCurve2GCode
    // emits a true G2/G3 arc move for the Arc segment.
    CompositeCurve ArchGroove(Point3D p1, Point3D pMid, Point3D p2, double depth)
    {
        var s = new Point3D(p1.X, p1.Y, -depth);
        var m = new Point3D(pMid.X, pMid.Y, -depth);
        var e = new Point3D(p2.X, p2.Y, -depth);
        var lead = new LinearPath(new Point3D(p1.X, p1.Y, clearance), s);
        var arc = new Arc(s, m, e, false);
        var exit = new LinearPath(e, new Point3D(p2.X, p2.Y, clearance));
        return new CompositeCurve(new List<ICurve> { lead, arc, exit });
    }

    var toolpaths = new List<CompositeCurve>();
    var tools = new List<EndMill>();

    // --- Arch geometry: circle through left spring (a, H-2.5*ust),
    //     crown (W/2, H-ust), right spring (W-a, H-2.5*ust). By symmetry the
    //     centre x = W/2; solve centre y (yc) and radius R. ---
    double sY = H - 2.5 * ust;   // spring height
    double cY = H - ust;         // crown height
    double half = W / 2.0 - a;   // horizontal half-span

    bool archOk = (ust > 0) && (half > 0) && (sY > ust) && (cY > sY);
    double yc = 0, R = 0;
    if (archOk)
    {
        // yc from |yc-cY| = sqrt(half^2 + (yc-sY)^2)
        yc = (half * half + sY * sY - cY * cY) / (2.0 * (sY - cY));
        R = cY - yc;
        if (R <= 0 || R * R < half * half) archOk = false;
    }

    // Arch top y at a given x (upper side of the circle), clamped to spring height.
    double ArcTopY(double x)
    {
        double dx = x - W / 2.0;
        double disc = R * R - dx * dx;
        if (disc < 0) disc = 0;
        return yc + Math.Sqrt(disc);
    }

    if (archOk)
    {
        // --- 1. Arched groove (cW tool) as a REAL Arc through spring-crown-spring ---
        toolpaths.Add(ArchGroove(
            new Point3D(a, ArcTopY(a), 0),
            new Point3D(W / 2.0, cY, 0),
            new Point3D(W - a, ArcTopY(W - a), 0), ad));
        tools.Add(S.ballTool(cW));

        // --- 2. Vertical fan grooves from bottom rail (y = ust) up to the arch ---
        int nLines = (int)Math.Floor((W - 2.0 * a) / spacing);
        if (nLines < 1) nLines = 1;
        double modSpacing = (W - 2.0 * a) / nLines;
        for (int i = 0; i <= nLines; i++)
        {
            double x = a + i * modSpacing;
            double topY = ArcTopY(x);
            if (topY <= ust) continue;
            toolpaths.Add(Groove(new List<Point3D> {
                new Point3D(x, ust, 0), new Point3D(x, topY, 0)
            }, ad));
            tools.Add((i == 0 || i == nLines) ? S.ballTool(cW) : S.ballTool(cT));
        }

        // --- 3. Bottom groove (cW tool) ---
        toolpaths.Add(Groove(new List<Point3D> {
            new Point3D(a, ust, 0), new Point3D(W - a, ust, 0)
        }, ad));
        tools.Add(S.ballTool(cW));
    }

    if (toolpaths.Count == 0)
        return new DoorResult(S.AdjustEdgeStrips(parameters));

    var doorParts = S.AdjustEdgeStrips(parameters);
    Brep milled = S.toolpathsBasicTools(resolution, W, H, doorThickness, toolpaths, tools);
    doorParts[0] = milled;
    return new DoorResult(doorParts);
}
RunScript(baseDoor, baseDoorPlane, parameters)
