// =============================================================================
//  809_KEMERDC_A.script  (C# translation of modelLibrary/809_KEMERDC_A.model/script.lua)
// =============================================================================
//  "KemerDC A": a double-arch fan of V-grooves. A top arch (springs at
//  y=Y-1.5*ust-sw, crown y=Y-ust-sw) and a mirrored bottom arch (springs at
//  y=1.5*ust+sw, crown y=ust+sw), where sw = sunkenWidth = ad*tan(aV/2). Between
//  them runs a fan of vertical V-grooves at x = a+sw + i*modSpacing, each clipped
//  to the two arcs. All grooves cut with the V-tool (angle aV) to depth ad.
//
//  Geometry uses REAL arcs (Arc rails) + straight vertical line sweeps -- no
//  polyline tessellation.
//
//  Outer feature (ported from 815_KAYAPA_A): a lens sunken V-frame -- a lofted
//  V-trench (depth ad, angle aV) following the bulged top+bottom arcs, leaving a
//  raised cathedral/lens centre panel. Built via BuildVSunkenCutter + BulgeArc +
//  LensLoop; falls back to PocketRing if the loft fails.
//
//  Parameters: minimum, limit, a, aa, ad, aV, spacing, h,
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

ICurve VProfile(double depth, double tipAngleDeg)
{
    depth = Math.Max(0.01, depth);
    double sa = Math.Max(1.0, Math.Min(179.0, tipAngleDeg));
    double hw = depth * Math.Tan((sa * Math.PI / 180.0) / 2.0);
    var p = new LinearPath(new List<Point3D> { P2(-hw, -SurfaceLift), P2(hw, -SurfaceLift), P2(0, depth), P2(-hw, -SurfaceLift) });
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

// Sweep a V-groove along an arch through 3 local points (springs + crown).
Brep ApplyArchSweep(ScriptingFunctions script, Brep door, ICurve profile,
                    double x1, double y1, double xMid, double yMid, double x2, double y2)
{
    var p1 = LocalPoint(script, x1, y1);
    var pm = LocalPoint(script, xMid, yMid);
    var p2 = LocalPoint(script, x2, y2);
    try { return SweepTool(script, door, new Arc(p1, pm, p2, false), profile); }
    catch { return door; }
}

// --- Outer-groove helpers (ported verbatim from 815_KAYAPA_A) ---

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
    // BulgeArc bows a +bulge edge to the side OPPOSITE pm; negate so it bows toward pm.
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

// Lens/cathedral loop at inward inset t: STRAIGHT left/right sides, ARCHED top
// (crown bows up to y=Y-ust) and ARCHED bottom (crown bows down to y=ust). This
// is 809's panel boundary: top arch + bottom arch share the same spring/crown
// geometry the V-fan is clipped to, so the outer groove traces the fan boundary.
Loop2D LensLoop(double X, double Y, double a, double ust, double t)
{
    double lx = a + t, rx = X - a - t;
    double topSpring = Y - 1.5 * ust - t, topCrown = Y - ust - t;
    double botSpring = 1.5 * ust + t,     botCrown = ust + t;

    var BR = new Point3D(rx, botSpring, 0);
    var BL = new Point3D(lx, botSpring, 0);
    var TL = new Point3D(lx, topSpring, 0);
    var TR = new Point3D(rx, topSpring, 0);
    var mBot = new Point3D(X / 2.0, botCrown, 0); // bottom crown (bows down)
    var mTop = new Point3D(X / 2.0, topCrown, 0); // top crown (bows up)

    // edges: BR->BL (bottom arch, bows down to mBot), BL->TL (left straight),
    //        TL->TR (top arch, bows up to mTop), TR->BR (right straight).
    return new Loop2D(
        new List<Point3D> { BR, BL, TL, TR, BR },
        new List<double> { Bulge3(BR, mBot, BL), 0, Bulge3(TL, mTop, TR), 0 });
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    double X = script.BaseDoorWidth;
    double Y = script.BaseDoorHeight;

    // --- Parameters (defaults match data.json) ---
    double minimum          = ParValueAny(parameters, 150, "minimum", "xMin", "yMin");
    double limit            = ParValue(parameters, "limit", 250);
    double a                = ParValue(parameters, "a", 70);
    double aa               = ParValue(parameters, "aa", 30);
    double ad               = Math.Max(0.01, ParValue(parameters, "ad", 8));
    double aV               = ParValue(parameters, "aV", 60);
    double spacing          = Math.Max(0.1, ParValue(parameters, "spacing", 70));
    double h                = Math.Max(0.0, ParValue(parameters, "h", 10));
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
        var vp0 = VProfile(extEdgeVtoolExist, extVAngle);
        door = ApplyLineSweep(script, door, vp0, 0, 0, X, 0);
        door = ApplyLineSweep(script, door, vp0, 0, Y, X, Y);
        door = ApplyLineSweep(script, door, vp0, 0, 0, 0, Y);
        door = ApplyLineSweep(script, door, vp0, X, 0, X, Y);
    }

    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);

    // --- Lens sunken V-frame (V-tool emulation, raised lens panel). Flat ring
    //     fallback. Ported from 815_KAYAPA_A. Cut BEFORE the arch fan so the fan
    //     V-grooves sit on the raised centre panel. ---
    double panelInset = 2 * sunkenWidth + h;
    if (X - 2 * a - 2 * panelInset > GeometryTolerance && Y - 3 * ust - 2 * panelInset > GeometryTolerance)
    {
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
            catch { }
        }
    }

    // --- Arch geometry: top arch springs y=Y-1.5*ust-sw, crown y=Y-ust-sw;
    //     bottom arch mirrored (springs y=1.5*ust+sw, crown y=ust+sw). ---
    double leftX  = a + sunkenWidth;
    double rightX = X - a - sunkenWidth;
    double topSpringY = Y - 1.5 * ust - sunkenWidth, topCrownY = Y - ust - sunkenWidth;
    double botSpringY = 1.5 * ust + sunkenWidth,     botCrownY = ust + sunkenWidth;

    double half = (rightX - leftX) / 2.0;
    double rise = topCrownY - topSpringY; // = 0.5*ust
    if (half <= GeometryTolerance || rise <= GeometryTolerance) { doorParts[0] = door;
            return new DoorResult(doorParts); }
    if (rise / half > 1.0 + GeometryTolerance) { doorParts[0] = door;
            return new DoorResult(doorParts); } // Lua bulge>1 guard

    var vp = VProfile(ad, aV);

    // --- 1. Top + bottom arch grooves (real Arc rails) ---
    door = ApplyArchSweep(script, door, vp, leftX, topSpringY, X / 2.0, topCrownY, rightX, topSpringY);
    door = ApplyArchSweep(script, door, vp, leftX, botSpringY, X / 2.0, botCrownY, rightX, botSpringY);

    // --- 2. Vertical fan grooves between the two arches, clipped per x ---
    double R = (half * half + rise * rise) / (2.0 * rise);
    double cx = X / 2.0;
    double topCenterY = topCrownY - R;   // below the top crown
    double botCenterY = botCrownY + R;   // above the bottom crown

    double ArcTopY(double x) { double dx = x - cx, d = R * R - dx * dx; return topCenterY + Math.Sqrt(Math.Max(0, d)); }
    double ArcBotY(double x) { double dx = x - cx, d = R * R - dx * dx; return botCenterY - Math.Sqrt(Math.Max(0, d)); }

    int nLines = (int)Math.Floor((X - 2 * a - 2 * sunkenWidth) / spacing);
    if (nLines < 1) nLines = 1;
    double modSpacing = (X - 2 * a - 2 * sunkenWidth) / nLines;
    for (int i = 0; i <= nLines; i++)
    {
        double x = leftX + i * modSpacing;
        if (x < leftX - GeometryTolerance || x > rightX + GeometryTolerance) continue;
        double yTop = ArcTopY(x), yBot = ArcBotY(x);
        if (yTop - yBot <= GeometryTolerance) continue;
        door = ApplyLineSweep(script, door, vp, x, yBot, x, yTop);
    }

    doorParts[0] = door;
    return new DoorResult(doorParts);
}

RunScript(baseDoor, baseDoorPlane, parameters)
