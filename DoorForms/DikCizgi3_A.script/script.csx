// KavisU15_A: 15 mm rounded U groove, extruded as one exact spline-section solid.
using System;
using System.Collections.Generic;
using System.Globalization;
using adekoCAD;
using devDept.Eyeshot.Entities;
using devDept.Geometry;

double Parameter(List<Par> parameters, double fallback, params string[] names)
{
    foreach (string name in names)
    {
        foreach (Par parameter in parameters)
        {
            if (!string.Equals(parameter.name, name, StringComparison.OrdinalIgnoreCase))
                continue;
            double value;
            string raw = parameter.svalue?.Trim() ?? "";
            if (!double.TryParse(raw.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value))
                value = parameter.value;
            return double.IsFinite(value) ? value : fallback;
        }
    }
    return fallback;
}

Curve ProfileCurve(Point3D p0, Point3D p1, Point3D p2, Point3D p3)
{
    return new Curve(3, new[] { p0, p1, p2, p3 });
}

List<ICurve> GrooveProfile(double center, double halfWidth, double depth)
{
    Point3D P(double x, double z) => new Point3D(center + x * halfWidth, 0, z * depth);
    // Horizontal tangents at the shoulders and bottom, with steep middle walls.
    return new List<ICurve>
    {
        ProfileCurve(P(-1, 0), P(-0.25, 0), P(-0.85, -1), P(0, -1)),
        ProfileCurve(P(0, -1), P(0.85, -1), P(0.25, 0), P(1, 0))
    };
}

Brep RoundedCorners(Brep body, double width, double height, double thickness, double radius)
{
    if (radius <= 0)
        return body;
    const double overlap = 0.1;
    double r = Math.Min(radius, Math.Min(width, height) / 2);
    double diagonal = r * (1 - 1 / Math.Sqrt(2));
    for (int corner = 0; corner < 4; corner++)
    {
        double sx = corner == 1 || corner == 2 ? -1 : 1;
        double sy = corner >= 2 ? -1 : 1;
        double ox = sx < 0 ? width : 0;
        double oy = sy < 0 ? height : 0;
        Point3D P(double x, double y) => new Point3D(ox + sx * x, oy + sy * y, -thickness - overlap);
        var curves = new List<ICurve>
        {
            new Line(P(-overlap, -overlap), P(r, -overlap)),
            new Line(P(r, -overlap), P(r, 0)),
            new Arc(P(r, 0), P(diagonal, diagonal), P(0, r), false),
            new Line(P(0, r), P(-overlap, r)),
            new Line(P(-overlap, r), P(-overlap, -overlap))
        };
        Brep cutter = new Region(new CompositeCurve(curves)).ExtrudeAsBrep(
            (thickness + 2 * overlap) * Vector3D.AxisZ);
        body.Regen(0.1);
        cutter.Regen(0.1);
        Brep[] parts = Brep.Difference(body, cutter);
        Brep closed = null;
        if (parts != null)
        {
            foreach (Brep part in parts)
            {
                if (!part.IsClosed)
                    continue;
                if (closed != null)
                    throw new InvalidOperationException("Corner cut split the door.");
                closed = part;
            }
        }
        if (closed == null)
            throw new InvalidOperationException("Corner cut did not return a closed door.");
        body = closed;
    }
    return body;
}
DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double thickness = Parameter(parameters, 18, "materialThickness", "doorThickness");
    if (thickness <= 0)
        throw new ArgumentOutOfRangeException("materialThickness", "Thickness must be positive.");
    var script = new ScriptingFunctions(baseDoor, thickness, baseDoorPlane);
    double width = Math.Round(script.BaseDoorWidth, 6);
    double height = Math.Round(script.BaseDoorHeight, 6);
    if (width < Math.Max(0, Parameter(parameters, 140, "xMin")) ||
        height < Math.Max(0, Parameter(parameters, 140, "yMin")))
        return new DoorResult(baseDoor);

    double grooveWidth = Parameter(parameters, 15, "grooveWidth");
    double depth = Parameter(parameters, 3, "ad");
    double gaps = Parameter(parameters, 30, "gaps");
    double radius = Math.Max(0, Parameter(parameters, 0, "edgeCornerRExist"));
    if (grooveWidth <= 0)
        throw new ArgumentOutOfRangeException("grooveWidth", "Groove width must be positive.");
    if (depth < 0 || depth >= thickness)
        throw new ArgumentOutOfRangeException("ad", "Groove depth must be nonnegative and smaller than the thickness.");
    if (gaps <= 0)
        throw new ArgumentOutOfRangeException("gaps", "Groove spacing must be positive.");

    int divisions = (int)Math.Max(1, Math.Round(width / gaps, MidpointRounding.AwayFromZero));
    if (depth > 0 && grooveWidth > width)
        throw new ArgumentOutOfRangeException("grooveWidth", "Groove width must fit within the door width.");
    // Keep full grooves from overlapping when the requested spacing is close
    // to their width and rounding would add one division too many.
    divisions = Math.Min(divisions, (int)Math.Max(1, Math.Floor(width / grooveWidth + 1e-9)));
    double pitch = width / divisions;
    int count = depth > 0 ? divisions - 1 : 0;
    if (depth == 0 && radius == 0)
        return new DoorResult(baseDoor);

    var curves = new List<ICurve>();
    Point3D start = new Point3D(0, 0, -depth);
    Point3D last = start;
    if (depth > 0)
    {
        // The two side edges terminate at groove centers, leaving mirrored halves.
        Curve leftHalf = (Curve)GrooveProfile(0, grooveWidth / 2, depth)[1];
        curves.Add(leftHalf);
        last = leftHalf.EndPoint;
    }
    for (int index = 1; index <= count; index++)
    {
        double center = index * pitch;
        var profile = GrooveProfile(center, grooveWidth / 2, depth);
        if (last.DistanceTo(profile[0].StartPoint) > 1e-9)
            curves.Add(new Line(last, profile[0].StartPoint));
        curves.AddRange(profile);
        last = profile[profile.Count - 1].EndPoint;
    }
    if (depth > 0)
    {
        Curve rightHalf = (Curve)GrooveProfile(width, grooveWidth / 2, depth)[0];
        if (last.DistanceTo(rightHalf.StartPoint) > 1e-9)
            curves.Add(new Line(last, rightHalf.StartPoint));
        curves.Add(rightHalf);
        last = rightHalf.EndPoint;
    }
    else
    {
        curves.Add(new Line(last, new Point3D(width, 0, 0)));
        last = new Point3D(width, 0, 0);
    }
    curves.Add(new Line(last, new Point3D(width, 0, -thickness)));
    curves.Add(new Line(new Point3D(width, 0, -thickness), new Point3D(0, 0, -thickness)));
    curves.Add(new Line(new Point3D(0, 0, -thickness), start));

    Brep door = new Region(new CompositeCurve(curves)).ExtrudeAsBrep(height * Vector3D.AxisY);
    door = RoundedCorners(door, width, height, thickness, radius);
    var source = new Transformation(new Point3D(width / 2, height / 2, 0),
        Vector3D.AxisX, Vector3D.AxisY, Vector3D.AxisZ);
    var target = new Transformation(script.BaseDoorPlane.Origin,
        script.BaseDoorPlane.AxisX, script.BaseDoorPlane.AxisY, script.BaseDoorPlane.AxisZ.Opposite());
    source.Invert();
    door.TransformBy(target * source);
    door.MaterialName = baseDoor.MaterialName;
    door.Color = baseDoor.Color;
    door.ColorMethod = baseDoor.ColorMethod;
    door.LayerName = baseDoor.LayerName;
    door.Regen(0.05);
    return new DoorResult(door);
}

RunScript(baseDoor, baseDoorPlane, parameters)
