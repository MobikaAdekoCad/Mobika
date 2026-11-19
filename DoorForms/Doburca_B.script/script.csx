// =============================================================================
//  816_DOBURCA_B.script  (C# translation of modelLibrary/816_DOBURCA_B.model/script.lua)
// =============================================================================
//  "DOBURCA B": the glazed WINDOW counterpart of 816DOBURCA_A. The panel follows
//  a 12-point bracket outline (a rectangle whose top & bottom edges push a
//  trapezoidal plateau toward the door edges, plateau height yy). The model:
//    (1) optional thin cT outline groove (depth topGrooveExist) + 4 edge-reaching
//        extension lines (topGrvExtExist),
//    (2) an angled V "sunken frame" bevel traced along the outline (aV, depth ad),
//    (3) the centre cut OPEN for glass: a front window pocket (windowDepthFront,
//        at the bevel foot inset sunkenWidth) + a back glass rebate
//        (windowDepthBack via AddGlass, seated fatura inside the margin).
//
//  The bracket outline is straight-edged (NO arcs), so all insets use the robust
//  Region.Offset (OffsetInward) -- parallel offsets of a notched polygon are not a
//  uniform point shrink. The outline groove + V-frame are cut as PocketRing /
//  lofted-frustum solids (a closed-loop SweepRemove no-ops in this engine);
//  extension lines are OPEN rails. Built off the proven 811NICEA_B template.
//
//  Parameters: minimum, limit, a, aa, ad, aV, yy, m, cT, fatura,
//              windowDepthFront, windowDepthBack, topGrooveExist, topGrvExtExist,
//              shapeToolExist, extEdgeVtoolExist, edgeCornerRExist
// =============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using devDept.Eyeshot.Entities;
using devDept.Geometry;
using static adekoCAD.Functions;

const double SurfaceLift = 0.05;
const double SweepTolerance = 0.0001;
const double GeometryTolerance = 0.000001;
const double DisplayRegenTolerance = 0.01;

double ParNumber(Par parameter)
{
    string? raw = parameter.svalue?.Trim();
    if (!string.IsNullOrWhiteSpace(raw))
    {
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double iv)) return iv;
        if (double.TryParse(raw.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double cv)) return cv;
    }
    return parameter.value;
}

double ParValue(List<Par> parameters, string name, double defaultValue)
{
    foreach (Par p in parameters)
        if (string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)) return ParNumber(p);
    return defaultValue;
}

double ParValueAny(List<Par> parameters, double defaultValue, params string[] names)
{
    foreach (string name in names)
        foreach (Par p in parameters)
            if (string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)) return ParNumber(p);
    return defaultValue;
}

Point3D P2(double r, double d) => new Point3D(r, d, 0);

Point3D LocalPoint(ScriptingFunctions script, double x, double y)
{
    return sds_trans(new Point3D(script.BaseDoorMin.X + x, script.BaseDoorMin.Y + y, 0), script.BaseDoorPlane, WCS());
}

Point3D LocalPointZ(ScriptingFunctions script, double x, double y, double z) =>
    sds_trans(new Point3D(script.BaseDoorMin.X + x, script.BaseDoorMin.Y + y, z), script.BaseDoorPlane, WCS());

Brep FirstOrOriginal(List<Brep> result, Brep original) => result != null && result.Count > 0 ? result[0] : original;

Brep CutPocket(ScriptingFunctions script, Brep door, List<Point3D> points, double depth, bool onBack = false, List<double>? bulges = null)
    => FirstOrOriginal(script.PocketOperation(door, points, depth, onBack, bulges), door);

Brep ApplyCornerRadius(ScriptingFunctions script, Brep door, double radius, double doorThickness)
{
    if (radius <= 0) return door;
    double cr = Math.Min(radius, Math.Min(script.BaseDoorWidth, script.BaseDoorHeight) / 2.0);
    double cb = Math.Tan(Math.PI / 8.0);
    var b = new List<double> { 0, -cb, 0 };
    door = CutPocket(script, door, new List<Point3D> { new Point3D(0, 0, 0), new Point3D(0, cr, 0), new Point3D(cr, 0, 0) }, doorThickness, false, b);
    door = CutPocket(script, door, new List<Point3D> { new Point3D(script.BaseDoorWidth, 0, 0), new Point3D(script.BaseDoorWidth - cr, 0, 0), new Point3D(script.BaseDoorWidth, cr, 0) }, doorThickness, false, b);
    door = CutPocket(script, door, new List<Point3D> { new Point3D(script.BaseDoorWidth, script.BaseDoorHeight, 0), new Point3D(script.BaseDoorWidth, script.BaseDoorHeight - cr, 0), new Point3D(script.BaseDoorWidth - cr, script.BaseDoorHeight, 0) }, doorThickness, false, b);
    door = CutPocket(script, door, new List<Point3D> { new Point3D(0, script.BaseDoorHeight, 0), new Point3D(cr, script.BaseDoorHeight, 0), new Point3D(0, script.BaseDoorHeight - cr, 0) }, doorThickness, false, b);
    return door;
}

// 12-point bracket outline (closed) in local panel coords, matching 816_A.
// A rectangle whose top & bottom edges push a trapezoidal plateau (height yy)
// toward the door edges. m = plateau flat-edge length.
List<Point3D> BracketOutline(double X, double Y, double a, double ust, double yy, double m)
{
    return new List<Point3D> {
        new Point3D(X - a,             Y - yy - ust, 0),
        new Point3D(X - a - m,         Y - yy - ust, 0),
        new Point3D(X - a - m - yy,    Y - ust,      0),
        new Point3D(a + m + yy,        Y - ust,      0),
        new Point3D(a + m,             Y - yy - ust, 0),
        new Point3D(a,                 Y - yy - ust, 0),
        new Point3D(a,                 yy + ust,     0),
        new Point3D(a + m,             yy + ust,     0),
        new Point3D(a + m + yy,        ust,          0),
        new Point3D(X - a - m - yy,    ust,          0),
        new Point3D(X - a - m,         yy + ust,     0),
        new Point3D(X - a,             yy + ust,     0),
        new Point3D(X - a,             Y - yy - ust, 0),
    };
}

CompositeCurve PointsToCurve(ScriptingFunctions script, List<Point3D> pts, double z)
{
    var local = new List<Point3D>();
    foreach (var p in pts) local.Add(LocalPointZ(script, p.X, p.Y, z));
    if (local[0].DistanceTo(local[^1]) > GeometryTolerance) local.Add(local[0]);
    var curves = new List<ICurve>();
    for (int i = 0; i < local.Count - 1; i++)
        curves.Add(new Line(local[i], local[i + 1]));
    return new CompositeCurve(curves);
}

Brep? BuildPocketCutter(ScriptingFunctions script, ICurve loop, double depth)
{
    if (depth <= 0) return null;
    try
    {
        var region = new Region(loop);
        var axis = (Vector3D)script.BaseDoorPlane.AxisZ.Clone();
        axis.Normalize();
        const double overlap = 0.05;
        var cutter = region.ExtrudeAsBrep((depth + 2.0 * overlap) * axis);
        cutter.TransformBy(new Translation(axis * -overlap));
        cutter.MaterialName = script.MaterialName;
        cutter.ColorMethod = script.ColorMethod;
        cutter.Regen(DisplayRegenTolerance);
        return cutter;
    }
    catch { return null; }
}

Brep ApplyCutterBrep(Brep door, Brep cutter)
{
    try { var d = Brep.Difference(door, cutter); if (d != null && d.Length > 0) { d[0].Regen(DisplayRegenTolerance); return d[0]; } }
    catch { }
    return door;
}

Brep PocketRing(ScriptingFunctions script, Brep door, ICurve outerLoop, ICurve innerLoop, double depth)
{
    var outerCutter = BuildPocketCutter(script, outerLoop, depth);
    var innerCutter = BuildPocketCutter(script, innerLoop, depth + 0.1);
    if (outerCutter == null || innerCutter == null) return door;
    try
    {
        var ring = Brep.Difference(outerCutter, innerCutter);
        if (ring == null || ring.Length == 0) return door;
        ring[0].MaterialName = script.MaterialName;
        ring[0].ColorMethod = script.ColorMethod;
        ring[0].MergeFaces();
        ring[0].Regen(DisplayRegenTolerance);
        return ApplyCutterBrep(door, ring[0]);
    }
    catch { return door; }
}

Brep CutFrontWindow(ScriptingFunctions script, Brep door, ICurve panelLoopCurve, double depth)
{
    var cutter = BuildPocketCutter(script, panelLoopCurve, depth);
    return cutter == null ? door : ApplyCutterBrep(door, cutter);
}

double CurveBoxDiagonal(ICurve curve)
{
    try { var e = (Entity)curve; e.Regen(DisplayRegenTolerance); return e.BoxMin.DistanceTo(e.BoxMax); }
    catch { return 0; }
}

// Offset a closed loop curve INWARD by dist (Region.Offset; straight-edge bracket
// stays straight). Picks the sign that shrinks the loop.
ICurve? OffsetInward(ICurve loopCurve, double dist)
{
    if (dist <= GeometryTolerance) return loopCurve;
    try
    {
        var region = new Region(loopCurve);
        ICurve[]? neg = null; ICurve[]? pos = null;
        try { neg = region.Offset(-dist, false); } catch { }
        try { pos = region.Offset(dist, false); } catch { }
        double negDiag = (neg != null && neg.Length > 0) ? CurveBoxDiagonal(neg[0]) : double.MaxValue;
        double posDiag = (pos != null && pos.Length > 0) ? CurveBoxDiagonal(pos[0]) : double.MaxValue;
        if (negDiag <= posDiag && neg != null && neg.Length > 0) return neg[0];
        if (pos != null && pos.Length > 0) return pos[0];
    }
    catch { }
    return null;
}

// V-trench around the bracket outline: loft base outline (surface) to its
// sunkenWidth-inward offset (at depth), subtract the same lofted inner wall so
// both walls slope to a sharp bottom. Returns null on failure.
Brep? BuildVSunkenCutter(ScriptingFunctions script, List<Point3D> outline, double sunkenWidth, double h, double depth)
{
    try
    {
        var baseSurf = PointsToCurve(script, outline, 0);
        var footCurve = OffsetInward(PointsToCurve(script, outline, 0), sunkenWidth);
        if (footCurve == null) return null;

        var outerTop = PointsToCurve(script, outline, 0);
        var outerBotFlat = OffsetInward(PointsToCurve(script, outline, 0), sunkenWidth);
        if (outerBotFlat == null) return null;
        ((Entity)outerBotFlat).TransformBy(new Translation((Vector3D)script.BaseDoorPlane.AxisZ.Clone() * depth));
        var outerFrustum = Brep.Loft(new ICurve[] { outerTop, outerBotFlat });
        if (outerFrustum == null) return null;
        outerFrustum.Regen(DisplayRegenTolerance);

        var innerTopC = OffsetInward(PointsToCurve(script, outline, 0), 2 * sunkenWidth + h);
        var innerBotC = OffsetInward(PointsToCurve(script, outline, 0), sunkenWidth + h);
        if (innerTopC == null || innerBotC == null) return null;
        ((Entity)innerBotC).TransformBy(new Translation((Vector3D)script.BaseDoorPlane.AxisZ.Clone() * depth));
        var innerFrustum = Brep.Loft(new ICurve[] { innerTopC, innerBotC });
        if (innerFrustum == null) return null;
        innerFrustum.Regen(DisplayRegenTolerance);

        var trench = Brep.Difference(outerFrustum, innerFrustum);
        if (trench == null || trench.Length == 0) return null;
        trench[0].MaterialName = script.MaterialName;
        trench[0].ColorMethod = script.ColorMethod;
        trench[0].MergeFaces();
        trench[0].Regen(DisplayRegenTolerance);
        return trench[0];
    }
    catch { return null; }
}

ICurve VProfile(double depth, double tipAngleDeg)
{
    depth = Math.Max(0.01, depth);
    double sa = Math.Max(1.0, Math.Min(179.0, tipAngleDeg));
    double hw = depth * Math.Tan((sa * Math.PI / 180.0) / 2.0);
    var p = new LinearPath(new List<Point3D> { P2(-hw, -SurfaceLift), P2(hw, -SurfaceLift), P2(0, depth), P2(-hw, -SurfaceLift) });
    p.Regen(0.1); return p;
}

ICurve RectProfile(double width, double depth)
{
    width = Math.Max(0.1, width); depth = Math.Max(0.01, depth);
    double hw = width / 2.0;
    var p = new LinearPath(new List<Point3D> { P2(-hw, -SurfaceLift), P2(hw, -SurfaceLift), P2(hw, depth), P2(-hw, depth), P2(-hw, -SurfaceLift) });
    p.Regen(0.1); return p;
}

ICurve InstantiateProfile3D(ICurve profile2D, Point3D origin, Vector3D radialDir, Vector3D axialDir, Vector3D tangentDir)
{
    radialDir = (Vector3D)radialDir.Clone(); axialDir = (Vector3D)axialDir.Clone(); tangentDir = (Vector3D)tangentDir.Clone();
    radialDir.Normalize(); axialDir.Normalize(); tangentDir.Normalize();
    var profile = (ICurve)((Entity)profile2D).Clone();
    ((Entity)profile).TransformBy(new Transformation(origin, radialDir, axialDir, tangentDir));
    ((Entity)profile).Regen(0.1);
    return profile;
}

bool TryStartFrame(ICurve rail, Plane facePlane, out Point3D start, out Vector3D radial, out Vector3D axial, out Vector3D tangent)
{
    Interval dom = rail.Domain;
    start = rail.PointAt(dom.Min);
    Point3D near = rail.PointAt(dom.Min + (dom.Max - dom.Min) * 0.001);
    tangent = new Vector3D(start, near);
    radial = Vector3D.AxisX; axial = Vector3D.AxisZ;
    if (tangent.Length < GeometryTolerance) return false;
    tangent.Normalize();
    axial = (Vector3D)facePlane.AxisZ.Clone();
    radial = Vector3D.Cross(tangent, axial);
    if (radial.Length < GeometryTolerance) radial = (Vector3D)facePlane.AxisX.Clone();
    radial.Normalize();
    axial = Vector3D.Cross(radial, tangent); axial.Normalize();
    if (Vector3D.Dot(axial, facePlane.AxisZ) < 0) { axial.Negate(); radial.Negate(); }
    return true;
}

Brep ApplyCutter(Brep door, Brep cutter)
{
    try { var d = Brep.Difference(door, cutter); if (d != null && d.Length > 0) { d[0].Regen(DisplayRegenTolerance); return d[0]; } }
    catch { }
    return door;
}

Brep SweepTool(ScriptingFunctions script, Brep door, ICurve rail, ICurve profile)
{
    if (!TryStartFrame(rail, script.BaseDoorPlane, out Point3D start, out Vector3D radial, out Vector3D axial, out Vector3D tangent)) return door;
    var profile3D = InstantiateProfile3D(profile, start, radial, axial, tangent);
    var region = new Region(profile3D);
    try
    {
        if (door.SweepRemove(region, rail, sweepMethodType.RotationMinimizingFrames)) return door;
        if (door.SweepRemove(region, rail, sweepMethodType.FrenetSerret)) return door;
    }
    catch { }
    try { var cutter = region.SweepAsBrep(rail, SweepTolerance); cutter.Regen(0.1); return ApplyCutter(door, cutter); }
    catch { return door; }
}

Brep ApplyLineSweep(ScriptingFunctions script, Brep door, ICurve profile, double x0, double y0, double x1, double y1)
{
    if (Math.Abs(x1 - x0) < GeometryTolerance && Math.Abs(y1 - y0) < GeometryTolerance) return door;
    var rail = new LinearPath(new List<Point3D> { LocalPoint(script, x0, y0), LocalPoint(script, x1, y1) });
    return SweepTool(script, door, rail, profile);
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    double X = script.BaseDoorWidth;
    double Y = script.BaseDoorHeight;

    // --- Parameters (defaults match 816_DOBURCA_B.model/data.json) ---
    double minimum          = ParValueAny(parameters, 150, "minimum", "xMin", "yMin");
    double limit            = ParValue(parameters, "limit", 250);
    double a                = ParValue(parameters, "a", 70);
    double aa               = ParValue(parameters, "aa", 30);
    double ad               = Math.Max(0.01, ParValue(parameters, "ad", 6));
    double aV               = ParValue(parameters, "aV", 120);
    double yy               = Math.Max(0.1, ParValue(parameters, "yy", 20));
    double m                = Math.Max(0.1, ParValue(parameters, "m", 50));
    double cT               = Math.Max(0.1, ParValue(parameters, "cT", 8));
    double fatura           = Math.Max(0.0, ParValue(parameters, "fatura", 10));
    double windowDepthFront = Math.Max(0.0, ParValue(parameters, "windowDepthFront", 14));
    double windowDepthBack  = Math.Max(0.0, ParValue(parameters, "windowDepthBack", 4));
    double topGrooveExist   = Math.Max(0, ParValue(parameters, "topGrooveExist", 2));
    double topGrvExtExist   = ParValue(parameters, "topGrvExtExist", 1);
    double extEdgeVtoolExist = Math.Max(0, ParValue(parameters, "extEdgeVtoolExist", 0));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 3));
    double extVAngle        = ParValueAny(parameters, 90, "extVAngle", "vToolAngle", "tipAngle");

    double ust = a;
    if (aa <= 0) aa = a;
    if (X < limit && Y < limit) { ust = aa; a = aa; }
    else if (Y < limit && X > limit) { ust = aa; }
    else if (X < limit && Y > limit) { a = aa; }    if (X < minimum || Y < minimum) return new DoorResult(baseDoor);


    var doorParts = script.AdjustEdgeStrips(parameters);
    Brep door = doorParts[0];


    door = ApplyCornerRadius(script, door, edgeCornerRExist, doorThickness);


    if (extEdgeVtoolExist > 0)
    {
        var vp = VProfile(extEdgeVtoolExist, extVAngle);
        door = ApplyLineSweep(script, door, vp, 0, 0, X, 0);
        door = ApplyLineSweep(script, door, vp, 0, Y, X, Y);
        door = ApplyLineSweep(script, door, vp, 0, 0, 0, Y);
        door = ApplyLineSweep(script, door, vp, X, 0, X, Y);
    }

    // Panel must fit the bracket plus its V-frame band.
    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    if (X <= 2 * (a + m + yy) + 4 * sunkenWidth || Y <= 2 * (ust + yy) + 4 * sunkenWidth)
    {
        doorParts[0] = door;
        return new DoorResult(doorParts);
    }

    var outline = BracketOutline(X, Y, a, ust, yy, m);

    // --- 1. Optional thin cT outline groove (depth topGrooveExist) as a PocketRing,
    //        plus 4 edge-reaching extension lines (OPEN rails). ---
    if (topGrooveExist > 0)
    {
        try
        {
            var loopCurve = PointsToCurve(script, outline, 0);
            var inner = OffsetInward(PointsToCurve(script, outline, 0), cT);
            if (inner != null) door = PocketRing(script, door, loopCurve, inner, topGrooveExist);
        }
        catch { }
        if (topGrvExtExist == 1)
        {
            var pr = RectProfile(cT, topGrooveExist);
            double tY = Y - yy - ust - cT / 2.0;
            double bY = yy + ust + cT / 2.0;
            double rX = X - a - cT / 2.0;
            double lX = a + cT / 2.0;
            door = ApplyLineSweep(script, door, pr, rX, tY, rX, Y);
            door = ApplyLineSweep(script, door, pr, lX, tY, lX, Y);
            door = ApplyLineSweep(script, door, pr, lX, bY, lX, 0);
            door = ApplyLineSweep(script, door, pr, rX, bY, rX, 0);
        }
    }

    // --- 2. Angled V "sunken frame" bevel along the bracket outline (depth ad). ---
    Brep? vCutter = BuildVSunkenCutter(script, outline, sunkenWidth, 0.0, ad);
    if (vCutter != null)
    {
        door = ApplyCutterBrep(door, vCutter);
    }
    else
    {
        try
        {
            var outerCurve = PointsToCurve(script, outline, 0);
            var innerCurve = OffsetInward(PointsToCurve(script, outline, 0), 2 * sunkenWidth);
            if (innerCurve != null) door = PocketRing(script, door, outerCurve, innerCurve, ad);
        }
        catch { }
    }

    // --- 3. Glazed window: front opening at the bevel foot (inset sunkenWidth). ---
    var footCurve = OffsetInward(PointsToCurve(script, outline, 0), sunkenWidth);
    if (footCurve != null) door = CutFrontWindow(script, door, footCurve, windowDepthFront);

    // Back glass rebate + pane via AddGlass (rectangular rebate from the back face;
    // Lua seats the back pocket fatura inside the side margin).
    double glassOffset = Math.Max(1.0, a - fatura);
    if (windowDepthBack > 0 && glassOffset < Math.Min(X, Y) / 2.0)
    {
        try
        {
            var withGlass = script.AddGlass(door, windowDepthBack, glassOffset);
            if (withGlass != null && withGlass.Count > 0)
            {
                for (int i = 1; i < doorParts.Count; i++) withGlass.Add(doorParts[i]);
                return new DoorResult(withGlass);
            }
        }
        catch { }
    }

    doorParts[0] = door;
    return new DoorResult(doorParts);
}

RunScript(baseDoor, baseDoorPlane, parameters)
