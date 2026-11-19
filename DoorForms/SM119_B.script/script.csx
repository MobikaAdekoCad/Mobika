// =============================================================================
//  908_SM119_B.script  (SOLID Brep port of modelLibrary/908_SM119_B.model)
// =============================================================================
//  "SM119 B": the glazed WINDOW counterpart of 908SM119_A.
//   (1) a 12-point interlocking "bracket" weave (arms inset a..2a), depth ad,
//       cut with a BALLNOSE (round-bottom) tool,
//   (2) an inner rectangle border groove (inset b), depth ad, ballnose,
//   (3) the inner rectangle cut OPEN for glass: a front window pocket
//       (windowDepthFront) + a back glass rebate (windowDepthBack via AddGlass).
//
//  SOLID port (was TrueType): the bracket weave SELF-INTERSECTS -- that fragility
//  is why it was on TrueType. Here each groove is welded into ONE continuous
//  rounded rail (Line + fillet-Arc chain) and swept element-by-element
//  (SweepRoundedChain), so the corner turns are smooth and the mid-edge
//  self-crossings stay independent Brep.Difference subtractions -- no closed-loop
//  sweep no-op. The window is a rectangular Region.ExtrudeAsBrep pocket + AddGlass
//  back rebate. The solid port also restores the outer corner radius + edge
//  V-chamfer. Built off the proven 811NICEA_B window pattern.
//
//  Parameters: minimum, a, ad, b, cT, cW, toolDiameter,
//              windowDepthFront, windowDepthBack, extEdgeVtoolExist, edgeCornerRExist
// =============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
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

// U-channel groove cross-section in (radial u, axial v), v positive INTO material:
// a half-circle bottom (radius r) with straight vertical ARMS up to the surface.
// The semicircle radius is capped to <= depth*0.45 so the arms are always present
// ("lengthened arms"), regardless of tool diameter vs depth. Low sample count
// (N=10) keeps the swept cutter light so the many corner-run sweeps stay fast.
ICurve BallnoseProfile(double diameter, double depth)
{
    depth = Math.Max(0.01, depth);
    double r = Math.Min(Math.Max(0.05, diameter / 2.0), depth * 0.45); // ensure arms
    double dc = depth - r; // axial coord of semicircle centre (arm bottom)
    int N = 10;
    var pts = new List<Point3D>();
    pts.Add(P2(-r, -SurfaceLift));          // top of left arm (above surface)
    // half-circle bottom, left -> right; i=0 lands on (-r,dc), i=N on (r,dc),
    // so the arm bottoms are the arc endpoints (no duplicate corner points --
    // duplicates would make zero-length segments and the sweep would fail).
    for (int i = 0; i <= N; i++)
    {
        double t = -Math.PI / 2.0 + Math.PI * i / N;
        pts.Add(P2(r * Math.Sin(t), dc + r * Math.Cos(t)));
    }
    pts.Add(P2(r, -SurfaceLift));            // top of right arm
    pts.Add(P2(-r, -SurfaceLift));           // close
    var pth = new LinearPath(pts);
    pth.Regen(0.1);
    return pth;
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

// Build one CONTINUOUS rail per corner: each run spans from the MIDPOINT of the
// incoming edge, through the rounded fillet at the corner, to the MIDPOINT of the
// outgoing edge. Runs are swept as single multi-vertex LinearPaths (the engine
// miters the joints -> no exposed end-caps), and they break only at straight-edge
// midpoints where the segments are collinear (so the break is seamless, no fin).
// Each corner is independent, so the weave's mid-edge self-crossings stay safe
// (independent Brep.Difference subtractions). All rails are straight polylines --
// no arc rails (this engine garbles arc-rail sweeps).
List<List<Point3D>> CornerRuns(List<Point3D> pts, bool closed, double fillet)
{
    int n = pts.Count;
    var runs = new List<List<Point3D>>();
    if (n < 2) return runs;
    const int ARCSEG = 4;
    int first = closed ? 0 : 1, last = closed ? n - 1 : n - 2;
    for (int i = first; i <= last; i++)
    {
        Point3D prev = pts[(i - 1 + n) % n], cur = pts[i], next = pts[(i + 1) % n];
        var run = new List<Point3D>();
        run.Add((closed || i > 0) ? new Point3D((prev.X + cur.X) / 2.0, (prev.Y + cur.Y) / 2.0, 0) : prev);

        var inDir = new Vector3D(prev, cur); double inLen = inDir.Length;
        var outDir = new Vector3D(cur, next); double outLen = outDir.Length;
        bool filleted = false;
        if (inLen > 1e-6 && outLen > 1e-6)
        {
            inDir.Normalize(); outDir.Normalize();
            double ang = Vector3D.AngleBetween(inDir, outDir);
            if (ang > 1e-4 && Math.Abs(ang - Math.PI) > 1e-4)
            {
                double half = (Math.PI - ang) / 2.0;
                double trim = fillet / Math.Max(1e-6, Math.Tan(half));
                trim = Math.Min(trim, Math.Min(inLen, outLen) / 2.0 - 1e-3);
                if (trim > 1e-3)
                {
                    Point3D a1 = cur - inDir * trim, a2 = cur + outDir * trim;
                    var bis = new Vector3D(-inDir.X + outDir.X, -inDir.Y + outDir.Y, 0);
                    if (bis.Length > 1e-9)
                    {
                        bis.Normalize();
                        double rad = fillet / Math.Sin(half);
                        Point3D ctr = new Point3D(cur.X + bis.X * rad, cur.Y + bis.Y * rad, 0);
                        double ang1 = Math.Atan2(a1.Y - ctr.Y, a1.X - ctr.X);
                        double ang2 = Math.Atan2(a2.Y - ctr.Y, a2.X - ctr.X);
                        double d = ang2 - ang1;
                        while (d > Math.PI) d -= 2 * Math.PI;
                        while (d < -Math.PI) d += 2 * Math.PI;
                        for (int k = 0; k <= ARCSEG; k++)
                        {
                            double t = ang1 + d * k / ARCSEG;
                            run.Add(new Point3D(ctr.X + fillet * Math.Cos(t), ctr.Y + fillet * Math.Sin(t), 0));
                        }
                        filleted = true;
                    }
                }
            }
        }
        if (!filleted) run.Add(cur);
        run.Add((closed || i < n - 1) ? new Point3D((cur.X + next.X) / 2.0, (cur.Y + next.Y) / 2.0, 0) : next);
        runs.Add(run);
    }
    return runs;
}

// Sweep a local-2D polyline as ONE continuous open straight-polyline rail.
Brep ApplyPolylineSweep(ScriptingFunctions script, Brep door, ICurve profile, List<Point3D> pts2D)
{
    var verts = new List<Point3D>();
    foreach (var p in pts2D)
    {
        var w = LocalPoint(script, p.X, p.Y);
        if (verts.Count == 0 || verts[verts.Count - 1].DistanceTo(w) > 1e-6) verts.Add(w);
    }
    if (verts.Count < 2) return door;
    return SweepTool(script, door, new LinearPath(verts), profile);
}

// Sweep all rounded corner runs (continuous straight-polyline rails). Self-crossings
// of the weave stay independent Brep.Difference subtractions.
Brep SweepRoundedChain(ScriptingFunctions script, Brep door, ICurve profile, List<Point3D> pts2D, bool closed, double fillet)
{
    foreach (var run in CornerRuns(pts2D, closed, fillet))
        door = ApplyPolylineSweep(script, door, profile, run);
    return door;
}

// Rectangular window pocket (front face) cut to depth via Region.ExtrudeAsBrep.
Brep CutRectWindow(ScriptingFunctions script, Brep door, double x0, double y0, double x1, double y1, double depth)
{
    if (depth <= 0) return door;
    try
    {
        var loop = new List<Point3D> {
            LocalPoint(script, x0, y0), LocalPoint(script, x1, y0),
            LocalPoint(script, x1, y1), LocalPoint(script, x0, y1), LocalPoint(script, x0, y0)
        };
        var region = new Region(new LinearPath(loop));
        var axis = (Vector3D)script.BaseDoorPlane.AxisZ.Clone(); axis.Normalize();
        const double overlap = 0.05;
        var cutter = region.ExtrudeAsBrep((depth + 2.0 * overlap) * axis);
        cutter.TransformBy(new Translation(axis * -overlap));
        cutter.MaterialName = script.MaterialName; cutter.ColorMethod = script.ColorMethod;
        cutter.Regen(DisplayRegenTolerance);
        return ApplyCutter(door, cutter);
    }
    catch { return door; }
}

List<Point3D> BracketWeave(double W, double H, double a) => new List<Point3D> {
    new Point3D(a,         a,         0),
    new Point3D(2 * a,     a,         0),
    new Point3D(2 * a,     H - a,     0),
    new Point3D(a,         H - a,     0),
    new Point3D(a,         H - 2 * a, 0),
    new Point3D(W - a,     H - 2 * a, 0),
    new Point3D(W - a,     H - a,     0),
    new Point3D(W - 2 * a, H - a,     0),
    new Point3D(W - 2 * a, a,         0),
    new Point3D(W - a,     a,         0),
    new Point3D(W - a,     2 * a,     0),
    new Point3D(a,         2 * a,     0),
};

List<Point3D> RectPts(double W, double H, double inset) => new List<Point3D> {
    new Point3D(inset, inset, 0),
    new Point3D(W - inset, inset, 0),
    new Point3D(W - inset, H - inset, 0),
    new Point3D(inset, H - inset, 0),
};

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    double X = script.BaseDoorWidth;
    double Y = script.BaseDoorHeight;

    // --- Parameters (defaults match 908_SM119_B.model/data.json) ---
    double minimum          = ParValueAny(parameters, 150, "minimum", "xMin", "yMin");
    double a                = ParValue(parameters, "a", 70);
    double ad               = Math.Max(0.01, ParValue(parameters, "ad", 3));
    double b                = ParValue(parameters, "b", 70);
    double cT               = Math.Max(0.1, ParValue(parameters, "cT", 6));
    double cW               = Math.Max(0.1, ParValue(parameters, "cW", 20));
    double toolDiameter     = Math.Max(0.1, ParValue(parameters, "toolDiameter", 8));
    double windowDepthFront = Math.Max(0.0, ParValue(parameters, "windowDepthFront", 14));
    double windowDepthBack  = Math.Max(0.0, ParValue(parameters, "windowDepthBack", 4));
    double extEdgeVtoolExist = Math.Max(0, ParValue(parameters, "extEdgeVtoolExist", 0));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 0));
    double extVAngle        = ParValueAny(parameters, 90, "extVAngle", "vToolAngle", "tipAngle");

    if (X < minimum || Y < minimum) return new DoorResult(baseDoor);

    bool hasWindow = X > 2 * b && Y > 2 * b;
    var doorParts = script.AdjustEdgeStrips(parameters);
    for (int partIndex = 0; partIndex < doorParts.Count; partIndex++)
    {
        Brep door = doorParts[partIndex];

    door = ApplyCornerRadius(script, door, edgeCornerRExist, doorThickness);

    if (extEdgeVtoolExist > 0)
    {
        var vp = VProfile(extEdgeVtoolExist, extVAngle);
        door = ApplyLineSweep(script, door, vp, 0, 0, X, 0);
        door = ApplyLineSweep(script, door, vp, 0, Y, X, Y);
        door = ApplyLineSweep(script, door, vp, 0, 0, 0, Y);
        door = ApplyLineSweep(script, door, vp, X, 0, X, Y);
    }

    var ball = BallnoseProfile(toolDiameter, ad);
    double fillet = Math.Max(2.0, toolDiameter); // corner rounding radius for the welded rails

    // --- 1. 12-point bracket weave (arms inset a..2a), depth ad. Welded into one
    //        continuous rounded rail; swept element-by-element so the mid-edge
    //        self-crossings stay independent and no closed loop is swept whole. ---
    if (X > 4 * a && Y > 4 * a)
        door = SweepRoundedChain(script, door, ball, BracketWeave(X, Y, a), true, fillet);

    // --- 2. Inner rectangle border groove (inset b), depth ad, ballnose. One
    //        continuous rounded rail. ---
    if (hasWindow)
        door = SweepRoundedChain(script, door, ball, RectPts(X, Y, b), true, fillet);

    // --- 3. Inner rectangle cut OPEN for glass: front window pocket. ---
    if (hasWindow && windowDepthFront > 0)
        door = CutRectWindow(script, door, b, b, X - b, Y - b, windowDepthFront);

        doorParts[partIndex] = door;
    }

    // --- 4. Back glass rebate + pane via AddGlass. Lua seats the back rebate
    //        cW/2 OUTSIDE the window (offset b - cW/2). ---
    if (hasWindow && windowDepthBack > 0)
    {
        double glassOffset = Math.Max(1.0, b - cW / 2.0);
        if (glassOffset < Math.Min(X, Y) / 2.0)
        {
            try
            {
                var withGlass = script.AddGlass(doorParts, windowDepthBack, glassOffset);
                if (withGlass != null && withGlass.Count > 0)
                {
                    return new DoorResult(withGlass);
                }
            }
            catch { }
        }
    }

    return new DoorResult(doorParts);
}

RunScript(baseDoor, baseDoorPlane, parameters)
