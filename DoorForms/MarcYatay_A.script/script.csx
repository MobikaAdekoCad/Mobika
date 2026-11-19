// =============================================================================
//  503_MARCDIK_A_Standalone.script
// =============================================================================
//  Standalone translation of modelLibrary/503_MARCDIK_A.model/script.lua.
//
//  Lua-compatible parameters:
//    xMin, yMin, a, b, c, y, z, d,
//    intEdgeVtoolExist, extEdgeVtoolExist, edgeCornerRExist
//
//  Optional standalone parameter:
//    vToolAngle  V-bit included angle in degrees (default: 90)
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

double Clamp(double value, double min, double max)
{
    return Math.Max(min, Math.Min(max, value));
}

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

Brep ApplyCutter(Brep door, Brep cutter)
{
    try
    {
        Brep[]? diff = Difference(door, cutter, out _, out _);
        if (diff != null && diff.Length > 0)
            return diff[0];
    }
    catch
    {
    }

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

bool NormalizeRectangle(double x0,
                        double y0,
                        double x1,
                        double y1,
                        double width,
                        double height,
                        out double minX,
                        out double minY,
                        out double maxX,
                        out double maxY)
{
    minX = Clamp(Math.Min(x0, x1), 0, width);
    maxX = Clamp(Math.Max(x0, x1), 0, width);
    minY = Clamp(Math.Min(y0, y1), 0, height);
    maxY = Clamp(Math.Max(y0, y1), 0, height);

    return maxX - minX > GeometryTolerance && maxY - minY > GeometryTolerance;
}

List<Point3D> RectangleLoop(ScriptingFunctions script, double x0, double y0, double x1, double y1)
{
    return new List<Point3D>
    {
        LocalPoint(script, x0, y0),
        LocalPoint(script, x1, y0),
        LocalPoint(script, x1, y1),
        LocalPoint(script, x0, y1),
        LocalPoint(script, x0, y0)
    };
}

Brep ApplyRectanglePocket(ScriptingFunctions script, Brep door, double x0, double y0, double x1, double y1, double depth)
{
    if (depth <= 0)
        return door;

    if (!NormalizeRectangle(x0, y0, x1, y1, script.BaseDoorWidth, script.BaseDoorHeight, out double minX, out double minY, out double maxX, out double maxY))
        return door;

    try
    {
        var path = new LinearPath(RectangleLoop(script, minX, minY, maxX, maxY));
        var cutter = new Region(path).ExtrudeAsBrep(depth * script.BaseDoorPlane.AxisZ);
        cutter.MaterialName = script.MaterialName;
        cutter.ColorMethod = script.ColorMethod;
        cutter.Regen(1);
        return ApplyCutter(door, cutter);
    }
    catch
    {
        return door;
    }
}

ICurve VProfile(double depth, double tipAngleDeg)
{
    depth = Math.Max(0.01, depth);
    double safeAngle = Math.Max(1.0, Math.Min(179.0, tipAngleDeg));
    double halfWidth = depth * Math.Tan((safeAngle * Math.PI / 180.0) / 2.0);

    var profile = new LinearPath(new List<Point3D>
    {
        P2(-halfWidth, -SurfaceLift),
        P2(halfWidth, -SurfaceLift),
        P2(0, depth),
        P2(-halfWidth, -SurfaceLift)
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

Brep ApplyRectangleRail(ScriptingFunctions script, Brep door, ICurve profile, double x0, double y0, double x1, double y1)
{
    if (!NormalizeRectangle(x0, y0, x1, y1, script.BaseDoorWidth, script.BaseDoorHeight, out double minX, out double minY, out double maxX, out double maxY))
        return door;

    Point3D p0 = LocalPoint(script, minX, minY);
    Point3D p1 = LocalPoint(script, maxX, minY);
    Point3D p2 = LocalPoint(script, maxX, maxY);
    Point3D p3 = LocalPoint(script, minX, maxY);

    var rail = new LinearPath(new List<Point3D> { p0, p1, p2, p3, p0 });
    Interval domain = rail.Domain;
    Point3D start = rail.PointAt(domain.Min);
    Point3D next = rail.PointAt(domain.Min + (domain.Max - domain.Min) * 0.001);
    var tangent = new Vector3D(start, next);
    if (tangent.Length < GeometryTolerance)
        return door;
    tangent.Normalize();

    var axial = (Vector3D)script.BaseDoorPlane.AxisZ.Clone();
    var radial = Vector3D.Cross(tangent, axial);
    if (radial.Length < GeometryTolerance)
        radial = (Vector3D)script.BaseDoorPlane.AxisX.Clone();
    radial.Normalize();

    axial = Vector3D.Cross(radial, tangent);
    axial.Normalize();
    if (Vector3D.Dot(axial, script.BaseDoorPlane.AxisZ) < 0)
    {
        axial.Negate();
        radial.Negate();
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

int RoundedLuaCount(double value)
{
    int floorValue = (int)Math.Floor(value);
    return value - floorValue > 0.5
        ? Math.Max(1, floorValue + 1)
        : Math.Max(1, floorValue);
}

Brep ApplyPanel(ScriptingFunctions script,
                Brep door,
                ICurve innerVProfile,
                double x0,
                double y0,
                double x1,
                double y1,
                double pocketDepth,
                double innerVDepth)
{
    door = ApplyRectanglePocket(script, door, x0, y0, x1, y1, pocketDepth);

    if (innerVDepth > 0)
        door = ApplyRectangleRail(script, door, innerVProfile, x0, y0, x1, y1);

    return door;
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    double width = script.BaseDoorWidth;
    double height = script.BaseDoorHeight;

    double xMin = ParValue(parameters, "xMin", 200);
    double yMin = ParValue(parameters, "yMin", 200);
    if (width < xMin || height < yMin)
        return new DoorResult(baseDoor);

    double a = ParValue(parameters, "a", 30);
    double b = ParValue(parameters, "b", 30);
    double c = Math.Max(0, ParValue(parameters, "c", 30));
    double y = Math.Max(0.01, ParValue(parameters, "y", 30));
    double z = Math.Max(0, ParValue(parameters, "z", 5));
    int d = (int)Math.Round(ParValue(parameters, "d", 1));

    double extEdgeVtoolExist = Math.Max(0, ParValue(parameters, "extEdgeVtoolExist", 0));
    double intEdgeVtoolExist = Math.Max(0, ParValue(parameters, "intEdgeVtoolExist", 0));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 3));
    double vToolAngle = ParValueAny(parameters, 90, "vToolAngle", "vTipAngle", "tipAngle", "aV");

    var doorParts = script.AdjustEdgeStrips(parameters);
    for (int partIndex = 0; partIndex < doorParts.Count; partIndex++)
    {
        Brep door = doorParts[partIndex];

    door = ApplyCornerRadius(script, door, edgeCornerRExist, doorThickness);

    if (extEdgeVtoolExist > 0)
        door = ApplyRectangleRail(script, door, VProfile(extEdgeVtoolExist, vToolAngle), 0, 0, width, height);

    var innerVProfile = VProfile(Math.Max(0.01, intEdgeVtoolExist), vToolAngle);

    if (d == 1)
    {
        int n = RoundedLuaCount((height - 2.0 * b + c) / (y + c));
        double panelWidth = width - 2.0 * a;
        double panelHeight = (height - 2.0 * b - (n - 1) * c) / n;

        for (int index = 0; index < n; index++)
        {
            double y0 = b + index * (panelHeight + c);
            door = ApplyPanel(script, door, innerVProfile, a, y0, a + panelWidth, y0 + panelHeight, z, intEdgeVtoolExist);
        }
    }
    else
    {
        int n = RoundedLuaCount((width - 2.0 * a + c) / (y + c));
        double panelHeight = height - 2.0 * a;
        double panelWidth = (width - 2.0 * b - (n - 1) * c) / n;

        for (int index = 0; index < n; index++)
        {
            double x0 = b + index * (panelWidth + c);
            door = ApplyPanel(script, door, innerVProfile, x0, a, x0 + panelWidth, a + panelHeight, z, intEdgeVtoolExist);
        }
    }

        doorParts[partIndex] = door;
    }

    return new DoorResult(doorParts);
}

RunScript(baseDoor, baseDoorPlane, parameters)
