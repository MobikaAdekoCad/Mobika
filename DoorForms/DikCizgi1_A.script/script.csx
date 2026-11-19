// =============================================================================
//  501_DIKCIZGI1_Standalone.script
// =============================================================================
//  Standalone translation of modelLibrary/501_DIKCIZGI1.model/script.lua.
//
//  Kept Lua-compatible parameters:
//    xMin, yMin, a, toolDiameter, ad, gaps, edgeCornerRExist, edgeChmfExist
//
//  Optional standalone tuning:
//    tipWidth       flat width at groove bottom (default: toolDiameter * 0.14)
// =============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using devDept.Eyeshot.Entities;
using devDept.Geometry;
using static adekoCAD.Functions;

const double SurfaceLift = 0.05;
const double SweepTolerance = 0.0001;

double ParNumber(Par parameter)
{
    string? raw = parameter.svalue?.Trim();
    if (!string.IsNullOrWhiteSpace(raw))
    {
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double invariantValue))
            return invariantValue;

        if (double.TryParse(raw.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double commaValue))
            return commaValue;
    }

    return parameter.value;
}

double ParValue(List<Par> parameters, string name, double defaultValue)
{
    foreach (Par parameter in parameters)
    {
        if (string.Equals(parameter.name, name, StringComparison.OrdinalIgnoreCase))
            return ParNumber(parameter);
    }

    return defaultValue;
}

double ParValueAny(List<Par> parameters, double defaultValue, params string[] names)
{
    foreach (string name in names)
    {
        foreach (Par parameter in parameters)
        {
            if (string.Equals(parameter.name, name, StringComparison.OrdinalIgnoreCase))
                return ParNumber(parameter);
        }
    }

    return defaultValue;
}

Point3D P2(double r, double d) => new Point3D(r, d, 0);

Point3D LocalPoint(ScriptingFunctions script, double x, double y)
{
    return sds_trans(
        new Point3D(script.BaseDoorMin.X + x, script.BaseDoorMin.Y + y, 0),
        script.BaseDoorPlane,
        WCS());
}

Brep FirstOrOriginal(List<Brep> result, Brep original)
{
    return result != null && result.Count > 0 ? result[0] : original;
}

Brep CutPocket(ScriptingFunctions script, Brep door, List<Point3D> points, double depth, bool onBack = false, List<double>? bulges = null)
{
    return FirstOrOriginal(script.PocketOperation(door, points, depth, onBack, bulges), door);
}

Brep ApplyCornerRadius(ScriptingFunctions script, Brep door, double radius, double doorThickness)
{
    if (radius <= 0)
        return door;

    double cornerRadius = Math.Min(radius, Math.Min(script.BaseDoorWidth, script.BaseDoorHeight) / 2.0);
    double cornerBulge = Math.Tan(Math.PI / 8.0);
    var cornerBulges = new List<double> { 0, -cornerBulge, 0 };

    door = CutPocket(script, door, new List<Point3D>
    {
        new Point3D(0, 0, 0),
        new Point3D(0, cornerRadius, 0),
        new Point3D(cornerRadius, 0, 0)
    }, doorThickness, false, cornerBulges);

    door = CutPocket(script, door, new List<Point3D>
    {
        new Point3D(script.BaseDoorWidth, 0, 0),
        new Point3D(script.BaseDoorWidth - cornerRadius, 0, 0),
        new Point3D(script.BaseDoorWidth, cornerRadius, 0)
    }, doorThickness, false, cornerBulges);

    door = CutPocket(script, door, new List<Point3D>
    {
        new Point3D(script.BaseDoorWidth, script.BaseDoorHeight, 0),
        new Point3D(script.BaseDoorWidth, script.BaseDoorHeight - cornerRadius, 0),
        new Point3D(script.BaseDoorWidth - cornerRadius, script.BaseDoorHeight, 0)
    }, doorThickness, false, cornerBulges);

    door = CutPocket(script, door, new List<Point3D>
    {
        new Point3D(0, script.BaseDoorHeight, 0),
        new Point3D(cornerRadius, script.BaseDoorHeight, 0),
        new Point3D(0, script.BaseDoorHeight - cornerRadius, 0)
    }, doorThickness, false, cornerBulges);

    return door;
}

ICurve ProfileForm(double topWidth, double tipWidth, double depth)
{
    topWidth = Math.Max(0.1, topWidth);
    depth = Math.Max(0.01, depth);
    tipWidth = Math.Max(0.01, Math.Min(topWidth - 0.01, tipWidth));

    double halfTop = topWidth / 2.0;
    double halfTip = tipWidth / 2.0;

    var profile = new LinearPath(new List<Point3D>
    {
        P2(-halfTop, -SurfaceLift),
        P2(halfTop, -SurfaceLift),
        P2(halfTip, depth),
        P2(-halfTip, depth),
        P2(-halfTop, -SurfaceLift),
    });

    profile.Regen(0.1);
    return profile;
}

ICurve InstantiateProfile3D(ICurve profile2D,
                            Point3D origin,
                            Vector3D radialDir,
                            Vector3D axialDir,
                            Vector3D tangentDir)
{
    radialDir = (Vector3D)radialDir.Clone();
    axialDir = (Vector3D)axialDir.Clone();
    tangentDir = (Vector3D)tangentDir.Clone();
    radialDir.Normalize();
    axialDir.Normalize();
    tangentDir.Normalize();

    var profile = (ICurve)((Entity)profile2D).Clone();
    var entity = (Entity)profile;
    entity.TransformBy(new Transformation(origin, radialDir, axialDir, tangentDir));
    entity.Regen(0.1);
    return profile;
}

Brep BuildCutter(ICurve profile, Point3D from, Point3D to, Plane facePlane)
{
    var rail = new LinearPath(new List<Point3D> { from, to });
    var tangent = new Vector3D(from, to);
    tangent.Normalize();

    var axial = (Vector3D)facePlane.AxisZ.Clone();
    var radial = Vector3D.Cross(tangent, axial);
    if (radial.Length < 1e-9)
        radial = (Vector3D)facePlane.AxisX.Clone();
    radial.Normalize();

    axial = Vector3D.Cross(radial, tangent);
    axial.Normalize();
    if (Vector3D.Dot(axial, facePlane.AxisZ) < 0)
    {
        axial.Negate();
        radial.Negate();
    }

    var profile3D = InstantiateProfile3D(profile, from, radial, axial, tangent);
    var cutter = new Region(profile3D).SweepAsBrep(rail, SweepTolerance);
    cutter.Regen(0.1);
    return cutter;
}

Brep ApplyCutter(Brep door, Brep cutter)
{
    try
    {
        Brep[]? diff = Brep.Difference(door, cutter);
        if (diff != null && diff.Length > 0)
            return diff[0];
    }
    catch
    {
    }

    return door;
}

Brep ApplyFormLine(ScriptingFunctions script, Brep door, ICurve profile, double x, double y0, double y1)
{
    if (Math.Abs(y1 - y0) < 1e-9)
        return door;

    try
    {
        var cutter = BuildCutter(profile, LocalPoint(script, x, y0), LocalPoint(script, x, y1), script.BaseDoorPlane);
        return ApplyCutter(door, cutter);
    }
    catch
    {
        return door;
    }
}

Brep ApplyRectangleRail(ScriptingFunctions script, Brep door, ICurve profile, double x0, double y0, double x1, double y1)
{
    Point3D p0 = LocalPoint(script, Math.Min(x0, x1), Math.Min(y0, y1));
    Point3D p1 = LocalPoint(script, Math.Max(x0, x1), Math.Min(y0, y1));
    Point3D p2 = LocalPoint(script, Math.Max(x0, x1), Math.Max(y0, y1));
    Point3D p3 = LocalPoint(script, Math.Min(x0, x1), Math.Max(y0, y1));

    var rail = new LinearPath(new List<Point3D> { p0, p1, p2, p3, p0 });
    Interval domain = rail.Domain;
    Point3D start = rail.PointAt(domain.Min);
    Point3D next = rail.PointAt(domain.Min + (domain.Max - domain.Min) * 1e-3);
    var tangent = new Vector3D(start, next);
    if (tangent.Length < 1e-9)
        return door;
    tangent.Normalize();

    var axial = (Vector3D)script.BaseDoorPlane.AxisZ.Clone();
    var radial = Vector3D.Cross(tangent, axial);
    if (radial.Length < 1e-9)
        radial = (Vector3D)script.BaseDoorPlane.AxisX.Clone();
    radial.Normalize();

    axial = Vector3D.Cross(radial, tangent);
    axial.Normalize();
    if (Vector3D.Dot(axial, script.BaseDoorPlane.AxisZ) < 0)
    {
        axial = axial.Opposite();
        radial = radial.Opposite();
    }

    var profile3D = InstantiateProfile3D(profile, start, radial, axial, tangent);
    var region = new Region(profile3D);

    try
    {
        if (door.SweepRemove(region, rail, sweepMethodType.RotationMinimizingFrames))
            return door;

        if (door.SweepRemove(region, rail, sweepMethodType.FrenetSerret))
            return door;
    }
    catch
    {
    }

    try
    {
        var cutter = region.SweepAsBrep(rail, SweepTolerance);
        cutter.Regen(0.1);
        return ApplyCutter(door, cutter);
    }
    catch
    {
        return door;
    }
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    double width = script.BaseDoorWidth;
    double height = script.BaseDoorHeight;

    double xMin = ParValue(parameters, "xMin", 140);
    double yMin = ParValue(parameters, "yMin", 140);
    if (width < xMin || height < yMin)
        return new DoorResult(baseDoor);

    double a = ParValue(parameters, "a", -5);
    double toolDiameter = Math.Max(0.1, ParValue(parameters, "toolDiameter", 15));
    double ad = Math.Max(0.01, ParValue(parameters, "ad", 3));
    double gaps = Math.Max(0.1, ParValue(parameters, "gaps", 30));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 0));
    int edgeChmfExist = (int)Math.Round(ParValue(parameters, "edgeChmfExist", 0));

    double tipWidthDefault = Math.Max(0.1, toolDiameter * 0.14);
    double tipWidth = Math.Max(0.01, ParValue(parameters, "tipWidth", tipWidthDefault));
    tipWidth = Math.Min(tipWidth, toolDiameter - 0.01);

    var profile = ProfileForm(toolDiameter, tipWidth, ad);

    // AdjustEdgeStrips resizes the main door panel (index 0) if edge strips are present,
    // and we only keep and machine doorParts[0] so only a single DXF is exported.
    var doorParts = script.AdjustEdgeStrips(parameters);
    Brep door = doorParts != null && doorParts.Count > 0 ? doorParts[0] : baseDoor;

    door = ApplyCornerRadius(script, door, edgeCornerRExist, doorThickness);

    if (edgeChmfExist == 2)
    {
        door = ApplyFormLine(script, door, profile, 0, a, height - a);
        door = ApplyFormLine(script, door, profile, width, a, height - a);
    }
    else if (edgeChmfExist == 4)
    {
        door = ApplyRectangleRail(script, door, profile, 0, a, width, height - a);
    }

    bool hiddenEdgeMode = edgeChmfExist != 2 && edgeChmfExist != 4;

    double pieces = width / gaps;
    int floorPieces = (int)Math.Floor(pieces);
    int stepX = pieces - floorPieces >= 0.5
        ? (int)Math.Ceiling(pieces - 1.0)
        : (int)Math.Floor(pieces - 1.0);
    stepX = Math.Max(0, stepX);

    double grooveThickness = toolDiameter;

    if (hiddenEdgeMode)
    {
        double e = ((width - stepX * grooveThickness) / (stepX + 1.0)) + grooveThickness / 2.0;
        double aprxGaps = e + grooveThickness / 2.0;

        for (int index = 0; index < stepX; index++)
        {
            double x = e + index * aprxGaps;
            door = ApplyFormLine(script, door, profile, x, a, height - a);
        }
    }
    else
    {
        double aprxGaps = width / (stepX + 1.0);

        for (int index = 0; index < stepX; index++)
        {
            double x = aprxGaps + index * aprxGaps;
            door = ApplyFormLine(script, door, profile, x, a, height - a);
        }
    }

    return new DoorResult(door);
}

RunScript(baseDoor, baseDoorPlane, parameters)