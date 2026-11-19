// KavisV12_A: 12 mm continuous round-over ribs, extruded as one exact section solid.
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

Curve RibProfile(double left, double pitch, double depth)
{
    // This quadratic has a smooth crown at z=0 and sharp valleys at z=-depth.
    return new Curve(2, new[]
    {
        new Point3D(left, 0, -depth),
        new Point3D(left + pitch / 2, 0, depth),
        new Point3D(left + pitch, 0, -depth)
    });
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

    double grooveWidth = Parameter(parameters, 12, "grooveWidth");
    double depth = Parameter(parameters, 6, "ad");
    double gaps = Parameter(parameters, 12.1, "gaps");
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
    // gaps requests repeat pitch; grooveWidth limits the minimum rib width.
    divisions = Math.Min(divisions, (int)Math.Max(1, Math.Floor(width / grooveWidth + 1e-9)));
    double pitch = width / divisions;
    if (depth == 0 && radius == 0)
        return new DoorResult(baseDoor);

    var curves = new List<ICurve>();
    Point3D start = new Point3D(0, 0, -depth);
    Point3D last = start;
    if (depth > 0)
    {
        for (int index = 0; index < divisions; index++)
        {
            Curve rib = RibProfile(index * pitch, pitch, depth);
            curves.Add(rib);
            last = rib.EndPoint;
        }
    }
    else
    {
        last = new Point3D(width, 0, 0);
        curves.Add(new Line(start, last));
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
