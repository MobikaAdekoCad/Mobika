// =============================================================================
//  815_KAYAPA_B.script  (C# translation of modelLibrary/815_KAYAPA_B.model/script.lua)
// =============================================================================
//  "Kayapa B": the glazed lens WINDOW counterpart of 815KAYAPA_A. A lens loop
//  (straight left/right sides, arched top crown y=Y-ust, arched bottom crown
//  y=ust) is decorated with a thin topGroove trace (cT wide, depth
//  topGrooveExist) + optional L-extension lines to the door edges, bordered by a
//  sunken V-frame (angle aV=60, depth ad), then the centre is CUT OPEN for glass
//  (front pocket windowDepthFront + back rebate windowDepthBack via AddGlass).
//
//  Geometry uses REAL arcs (CompositeCurve of Line + Arc); no tessellation. The
//  topGroove trace is cut as a robust PocketRing (loop -> inward cT) so it
//  renders (a closed-loop SweepRemove no-ops in this engine); L-extensions are
//  OPEN rails and sweep fine. Built off the proven 811NICEA_B / 809KEMERDC_B
//  template.
//
//  Parameters: minimum, limit, a, aa, ad, aV, cT, fatura,
//              windowDepthFront, windowDepthBack, topGrooveExist, topGrvExtExist,
//              extEdgeVtoolExist, edgeCornerRExist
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

class Loop2D
{
    public List<Point3D> Points { get; } = new List<Point3D>();
    public List<double> Bulges { get; } = new List<double>();
    public Loop2D(IEnumerable<Point3D> points, IEnumerable<double> bulges)
    {
        Points.AddRange(points);
        Bulges.AddRange(bulges);
    }
}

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

// Signed bulge (tan(theta/4)) for the arc from p1 through pm to p2, sign chosen so
// LoopToCurve below bows the edge toward pm (the sag point).
double Bulge3(Point3D p1, Point3D pm, Point3D p2)
{
    var chord = new Vector3D(p1, p2);
    double c = chord.Length;
    if (c < 1e-9) return 0;
    double half = c / 2.0;
    var ap = new Vector3D(p1, pm);
    var dir = (Vector3D)chord.Clone(); dir.Normalize();
    double along = Vector3D.Dot(ap, dir);
    var proj = p1 + dir * along;
    double sag = pm.DistanceTo(proj);
    double mag = sag / half;
    double cross = chord.X * ap.Y - chord.Y * ap.X;
    return cross >= 0 ? -mag : mag;
}

Arc BulgeArc(Point3D p1, Point3D p2, double bulge, Plane plane)
{
    if (Math.Abs(bulge) < 1e-9) throw new ArgumentException("zero bulge");
    double theta = 4.0 * Math.Atan(bulge);
    var chord = new Vector3D(p1, p2);
    double cl = chord.Length;
    double radius = Math.Abs(cl / (2.0 * Math.Sin(theta / 2.0)));
    var mid = (p1 + p2) / 2.0;
    var perp = Vector3D.Cross(chord, plane.AxisZ);
    perp.Normalize();
    double sag = Math.Sqrt(Math.Max(0, radius * radius - cl * cl / 4.0));
    var toC = (Vector3D)perp.Clone();
    if (bulge > 0) toC.Negate();
    var center = mid + toC * sag;
    var arcPlane = plane;
    if (bulge < 0)
    {
        var fy = (Vector3D)plane.AxisY.Clone(); fy.Negate();
        arcPlane = new Plane(center, plane.AxisX, fy);
    }
    var sv = new Vector3D(center, p1);
    var ev = new Vector3D(center, p2);
    double sa = Math.Atan2(Vector3D.Dot(sv, arcPlane.AxisY), Vector3D.Dot(sv, arcPlane.AxisX));
    double ea = Math.Atan2(Vector3D.Dot(ev, arcPlane.AxisY), Vector3D.Dot(ev, arcPlane.AxisX));
    if (ea <= sa) ea += 2.0 * Math.PI;
    return new Arc(arcPlane, center, radius, sa, ea);
}

CompositeCurve LoopToCurve(ScriptingFunctions script, Loop2D loop)
{
    var pts = new List<Point3D>(loop.Points);
    if (pts.Count < 3) throw new ArgumentException("loop needs >=3 points");
    if (pts[0].DistanceTo(pts[^1]) > GeometryTolerance) pts.Add(pts[0]);
    var curves = new List<ICurve>();
    for (int i = 0; i < pts.Count - 1; i++)
    {
        Point3D from = LocalPoint(script, pts[i].X, pts[i].Y);
        Point3D to = LocalPoint(script, pts[i + 1].X, pts[i + 1].Y);
        double bulge = i < loop.Bulges.Count ? loop.Bulges[i] : 0;
        if (Math.Abs(bulge) < 1e-9) curves.Add(new Line(from, to));
        else curves.Add(BulgeArc(from, to, bulge, script.BaseDoorPlane));
    }
    return new CompositeCurve(curves);
}

// Lens loop at inward inset t: straight left/right sides, bottom arch crowns DOWN
// at y=ust, top arch crowns UP at y=Y-ust. Spring lines at y=1.5*ust (bottom) and
// y=Y-1.5*ust (top). Crowns/springs move inward by t (uniform band).
Loop2D LensLoop(double X, double Y, double a, double ust, double t)
{
    double leftX = a + t, rightX = X - a - t;
    double botSpring = 1.5 * ust + t, topSpring = Y - 1.5 * ust - t;
    double botCrown = ust + t, topCrown = Y - ust - t;

    var cBL = new Point3D(leftX, botSpring, 0);
    var cBR = new Point3D(rightX, botSpring, 0);
    var cTR = new Point3D(rightX, topSpring, 0);
    var cTL = new Point3D(leftX, topSpring, 0);
    var mBottom = new Point3D(X / 2.0, botCrown, 0);
    var mTop    = new Point3D(X / 2.0, topCrown, 0);

    return new Loop2D(
        new List<Point3D> { cBL, cBR, cTR, cTL, cBL },
        new List<double> { Bulge3(cBL, mBottom, cBR), 0, Bulge3(cTR, mTop, cTL), 0 });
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

// Flat-bottomed ring channel (outer loop minus inner loop) cut to depth.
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

Point3D LocalPointZ(ScriptingFunctions script, double x, double y, double z) =>
    sds_trans(new Point3D(script.BaseDoorMin.X + x, script.BaseDoorMin.Y + y, z), script.BaseDoorPlane, WCS());

CompositeCurve LoopToCurveZ(ScriptingFunctions script, Loop2D loop, double z)
{
    var pts = new List<Point3D>(loop.Points);
    if (pts.Count < 3) throw new ArgumentException("loop needs >=3 points");
    if (pts[0].DistanceTo(pts[^1]) > GeometryTolerance) pts.Add(pts[0]);
    var curves = new List<ICurve>();
    for (int i = 0; i < pts.Count - 1; i++)
    {
        Point3D from = LocalPointZ(script, pts[i].X, pts[i].Y, z);
        Point3D to = LocalPointZ(script, pts[i + 1].X, pts[i + 1].Y, z);
        double bulge = i < loop.Bulges.Count ? loop.Bulges[i] : 0;
        if (Math.Abs(bulge) < 1e-9) curves.Add(new Line(from, to));
        else curves.Add(BulgeArc(from, to, bulge, script.BaseDoorPlane));
    }
    return new CompositeCurve(curves);
}

// V-tool emulation: a symmetric V trench (difference of two loft frustums). Sharp
// corners preserved. h = flat-bottom width (0 for the glazed door). Returns null on failure.
Brep? BuildVSunkenCutter(ScriptingFunctions script, double X, double Y, double a, double ust,
                         double sunkenWidth, double h, double depth)
{
    try
    {
        var outerTop = LoopToCurveZ(script, LensLoop(X, Y, a, ust, 0), 0);
        var outerBot = LoopToCurveZ(script, LensLoop(X, Y, a, ust, sunkenWidth), depth);
        var outerFrustum = Brep.Loft(new ICurve[] { outerTop, outerBot });
        if (outerFrustum == null) return null;
        outerFrustum.Regen(DisplayRegenTolerance);

        var innerTop = LoopToCurveZ(script, LensLoop(X, Y, a, ust, 2 * sunkenWidth + h), 0);
        var innerBot = LoopToCurveZ(script, LensLoop(X, Y, a, ust, sunkenWidth + h), depth);
        var innerFrustum = Brep.Loft(new ICurve[] { innerTop, innerBot });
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

// --- GLAZED-window helpers (centre is cut open for glass) ---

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

// Offset a closed loop curve INWARD by dist (Region.Offset preserves arcs).
List<ICurve> OffsetInward(ICurve loopCurve, double dist)
{
    var outList = new List<ICurve>();
    if (dist <= GeometryTolerance) { outList.Add(loopCurve); return outList; }
    try
    {
        var region = new Region(loopCurve);
        ICurve[]? neg = null; ICurve[]? pos = null;
        try { neg = region.Offset(-dist, false); } catch { }
        try { pos = region.Offset(dist, false); } catch { }
        ICurve[]? pick = null;
        double negDiag = (neg != null && neg.Length > 0) ? CurveBoxDiagonal(neg[0]) : double.MaxValue;
        double posDiag = (pos != null && pos.Length > 0) ? CurveBoxDiagonal(pos[0]) : double.MaxValue;
        if (negDiag <= posDiag && neg != null) pick = neg;
        else if (pos != null) pick = pos;
        if (pick != null) foreach (var c in pick) if (c != null) outList.Add(c);
    }
    catch { }
    return outList;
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

    // --- Parameters (defaults match 815_KAYAPA_B.model/data.json) ---
    double minimum          = ParValueAny(parameters, 150, "minimum", "xMin", "yMin");
    double limit            = ParValue(parameters, "limit", 250);
    double a                = ParValue(parameters, "a", 70);
    double aa               = ParValue(parameters, "aa", 30);
    double ad               = Math.Max(0.01, ParValue(parameters, "ad", 8));
    double aV               = ParValue(parameters, "aV", 60);
    double cT               = Math.Max(0.1, ParValue(parameters, "cT", 10));
    double fatura           = Math.Max(0.0, ParValue(parameters, "fatura", 10));
    double windowDepthFront = Math.Max(0.0, ParValue(parameters, "windowDepthFront", 14));
    double windowDepthBack  = Math.Max(0.0, ParValue(parameters, "windowDepthBack", 4));
    double topGrooveExist   = Math.Max(0, ParValue(parameters, "topGrooveExist", 1.5));
    double topGrvExtExist   = ParValue(parameters, "topGrvExtExist", 1);
    double extEdgeVtoolExist = Math.Max(0, ParValue(parameters, "extEdgeVtoolExist", 0));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 0));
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

    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    double h = 0.0;
    double panelInset = 2 * sunkenWidth + h;

    // --- Thin topGroove trace tracing the lens outline (PocketRing so it renders),
    //     plus optional L-extension lines from the springs out to the door edges.
    //     Cut unconditionally (the Lua gates it only on the minimum-size check), so
    //     it runs even when the V-frame below does not fit. ---
    if (topGrooveExist > 0)
    {
        try
        {
            var loopCurve = LoopToCurve(script, LensLoop(X, Y, a, ust, 0));
            var inner = OffsetInward(loopCurve, cT);
            if (inner.Count > 0) door = PocketRing(script, door, loopCurve, inner[0], topGrooveExist);
        }
        catch { }
        if (topGrvExtExist == 1)
        {
            var pr = RectProfile(cT, topGrooveExist);
            double tY = Y - 1.5 * ust - cT / 2.0; // top spring rail y
            double bY = 1.5 * ust + cT / 2.0;     // bottom spring rail y
            double rX = X - a - cT / 2.0;
            double lX = a + cT / 2.0;
            door = ApplyLineSweep(script, door, pr, X, tY, rX, tY); door = ApplyLineSweep(script, door, pr, rX, tY, rX, Y);
            door = ApplyLineSweep(script, door, pr, 0, tY, lX, tY); door = ApplyLineSweep(script, door, pr, lX, tY, lX, Y);
            door = ApplyLineSweep(script, door, pr, 0, bY, lX, bY); door = ApplyLineSweep(script, door, pr, lX, bY, lX, 0);
            door = ApplyLineSweep(script, door, pr, X, bY, rX, bY); door = ApplyLineSweep(script, door, pr, rX, bY, rX, 0);
        }
    }

    // The V-frame + glazed window need room for the full V band; bail to the
    // (already grooved) door if they don't fit.
    bool frameFits = X - 2 * a - 2 * panelInset > GeometryTolerance
                  && Y - 3 * ust - 2 * panelInset > GeometryTolerance;
    if (!frameFits) { doorParts[0] = door;
    return new DoorResult(doorParts); }

    // --- Lens sunken V-frame border (Lua sunkenFrameAny, depth ad). ---
    Brep? vCutter = BuildVSunkenCutter(script, X, Y, a, ust, sunkenWidth, h, ad);
    if (vCutter != null)
    {
        door = ApplyCutterBrep(door, vCutter);
    }
    else
    {
        try
        {
            var outerCurve = LoopToCurve(script, LensLoop(X, Y, a, ust, 0));
            var innerCurve = LoopToCurve(script, LensLoop(X, Y, a, ust, panelInset));
            door = PocketRing(script, door, outerCurve, innerCurve, ad);
        }
        catch { doorParts[0] = door;
        return new DoorResult(doorParts); }
    }

    // --- Glazed window: front opening at the inner edge of the V-frame ---
    CompositeCurve frontLoopCurve;
    try { frontLoopCurve = LoopToCurve(script, LensLoop(X, Y, a, ust, sunkenWidth)); }
    catch { doorParts[0] = door;
    return new DoorResult(doorParts); }
    door = CutFrontWindow(script, door, frontLoopCurve, windowDepthFront);

    // Back glass rebate + pane via AddGlass (rectangular rebate; seat fatura inside).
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
