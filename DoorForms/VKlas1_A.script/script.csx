// =============================================================================
//  801_VKLAS1_Standalone.script
// =============================================================================
//  Standalone translation of modelLibrary/801_VKLAS1.model/script.lua.
//
//  Lua-compatible parameters:
//    minimum, limit, a, aa, ad, yy, gaps, cW, cT,
//    extEdgeVtoolExist, edgeCornerRExist
//
//  Uses a pocket ring for the outer rustic frame and swept rectangular profiles
//  for internal vertical grooves. Optional outside V chamfer is swept around
//  the door border.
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

Arc BulgeArc(Point3D p1, Point3D p2, double bulge, Plane plane)
{
    if (Math.Abs(bulge) < 1e-9)
        throw new ArgumentException("Bulge arc requires non-zero bulge.");

    double theta = 4.0 * Math.Atan(bulge);
    var chord = new Vector3D(p1, p2);
    double chordLength = chord.Length;
    double radius = Math.Abs(chordLength / (2.0 * Math.Sin(theta / 2.0)));

    var mid = (p1 + p2) / 2.0;
    var perpendicular = Vector3D.Cross(chord, plane.AxisZ);
    perpendicular.Normalize();
    double sag = Math.Sqrt(Math.Max(0, radius * radius - chordLength * chordLength / 4.0));
    var directionToCenter = (Vector3D)perpendicular.Clone();
    if (bulge > 0)
        directionToCenter.Negate();

    var center = mid + directionToCenter * sag;
    var arcPlane = plane;
    if (bulge < 0)
    {
        var flippedY = (Vector3D)plane.AxisY.Clone();
        flippedY.Negate();
        arcPlane = new Plane(center, plane.AxisX, flippedY);
    }

    var startVector = new Vector3D(center, p1);
    var endVector = new Vector3D(center, p2);
    double startAngle = Math.Atan2(Vector3D.Dot(startVector, arcPlane.AxisY), Vector3D.Dot(startVector, arcPlane.AxisX));
    double endAngle = Math.Atan2(Vector3D.Dot(endVector, arcPlane.AxisY), Vector3D.Dot(endVector, arcPlane.AxisX));
    if (endAngle <= startAngle)
        endAngle += 2.0 * Math.PI;

    return new Arc(arcPlane, center, radius, startAngle, endAngle);
}

CompositeCurve LoopToCurve(ScriptingFunctions script, Loop2D loop)
{
    var points = new List<Point3D>(loop.Points);
    if (points.Count < 3)
        throw new ArgumentException("Loop needs at least three points.");

    if (points[0].DistanceTo(points[^1]) > GeometryTolerance)
        points.Add(points[0]);

    var curves = new List<ICurve>();
    for (int index = 0; index < points.Count - 1; index++)
    {
        Point3D from = LocalPoint(script, points[index].X, points[index].Y);
        Point3D to = LocalPoint(script, points[index + 1].X, points[index + 1].Y);
        double bulge = index < loop.Bulges.Count ? loop.Bulges[index] : 0;

        if (Math.Abs(bulge) < 1e-9)
            curves.Add(new Line(from, to));
        else
            curves.Add(BulgeArc(from, to, bulge, script.BaseDoorPlane));
    }

    return new CompositeCurve(curves);
}

void AddUniquePoint(List<Point3D> points, Point3D point)
{
    if (points.Count == 0 || points[^1].DistanceTo(point) > GeometryTolerance)
        points.Add(new Point3D(point.X, point.Y, 0));
}

double SignedArea2D(List<Point3D> points)
{
    int count = points.Count;
    if (count < 3)
        return 0;

    if (points[0].DistanceTo(points[^1]) <= GeometryTolerance)
        count -= 1;

    if (count < 3)
        return 0;

    double sum = 0;
    for (int index = 0; index < count; index++)
    {
        int next = (index + 1) % count;
        sum += points[index].X * points[next].Y - points[next].X * points[index].Y;
    }

    return sum * 0.5;
}

bool IntersectLines2D(Point2D p1, Vector2D d1, Point2D p2, Vector2D d2, out Point2D intersection)
{
    double denominator = d1.X * d2.Y - d1.Y * d2.X;
    if (Math.Abs(denominator) < GeometryTolerance)
    {
        intersection = new Point2D(0, 0);
        return false;
    }

    double dx = p2.X - p1.X;
    double dy = p2.Y - p1.Y;
    double t = (dx * d2.Y - dy * d2.X) / denominator;

    intersection = new Point2D(p1.X + d1.X * t, p1.Y + d1.Y * t);
    return true;
}

List<Point3D> TessellateBulgedLoop(Loop2D loop, int arcSamplesPerQuarter = 12)
{
    var source = new List<Point3D>(loop.Points);
    if (source.Count < 3)
        return source;

    if (source[0].DistanceTo(source[^1]) > GeometryTolerance)
        source.Add(source[0]);

    var sampled = new List<Point3D>();
    for (int index = 0; index < source.Count - 1; index++)
    {
        Point3D p0 = source[index];
        Point3D p1 = source[index + 1];
        double bulge = index < loop.Bulges.Count ? loop.Bulges[index] : 0;

        if (Math.Abs(bulge) < 1e-9)
        {
            AddUniquePoint(sampled, p0);
            continue;
        }

        Arc arc;
        try
        {
            arc = BulgeArc(p0, p1, bulge, WCS());
        }
        catch
        {
            AddUniquePoint(sampled, p0);
            continue;
        }

        double sweep = arc.Domain.Max - arc.Domain.Min;
        int segments = Math.Max(4, (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2.0) * arcSamplesPerQuarter));
        for (int arcStep = 0; arcStep < segments; arcStep++)
        {
            double t = arc.Domain.Min + sweep * arcStep / segments;
            AddUniquePoint(sampled, arc.PointAt(t));
        }
    }

    if (sampled.Count > 0 && sampled[0].DistanceTo(sampled[^1]) > GeometryTolerance)
        sampled.Add(new Point3D(sampled[0].X, sampled[0].Y, 0));

    return sampled;
}

Loop2D OffsetLoop(Loop2D loop, double offsetDistance)
{
    try
    {
        if (Math.Abs(offsetDistance) < GeometryTolerance)
            return new Loop2D(loop.Points, loop.Bulges);

        var poly = TessellateBulgedLoop(loop);
        if (poly.Count < 4)
            return loop;

        int count = poly.Count;
        if (poly[0].DistanceTo(poly[^1]) <= GeometryTolerance)
            count -= 1;
        if (count < 3)
            return loop;

        bool ccw = SignedArea2D(poly) > 0;

        // Keep Lua-style usage: negative offset moves inward, positive outward.
        double inwardDistance = -offsetDistance;

        var directions = new List<Vector2D>(count);
        var inwardNormals = new List<Vector2D>(count);

        for (int index = 0; index < count; index++)
        {
            Point3D p0 = poly[index];
            Point3D p1 = poly[(index + 1) % count];

            var direction = new Vector2D(p1.X - p0.X, p1.Y - p0.Y);
            if (direction.Length < GeometryTolerance)
            {
                direction = directions.Count > 0 ? directions[^1] : new Vector2D(1, 0);
            }
            else
            {
                direction.Normalize();
            }

            directions.Add(direction);

            var normal = ccw
                ? new Vector2D(-direction.Y, direction.X)
                : new Vector2D(direction.Y, -direction.X);
            normal.Normalize();
            inwardNormals.Add(normal);
        }

        var offsetVertices = new List<Point3D>(count + 1);
        for (int index = 0; index < count; index++)
        {
            int prev = (index - 1 + count) % count;
            var vertex = new Point2D(poly[index].X, poly[index].Y);

            var prevShifted = new Point2D(
                vertex.X + inwardNormals[prev].X * inwardDistance,
                vertex.Y + inwardNormals[prev].Y * inwardDistance);
            var currShifted = new Point2D(
                vertex.X + inwardNormals[index].X * inwardDistance,
                vertex.Y + inwardNormals[index].Y * inwardDistance);

            if (IntersectLines2D(prevShifted, directions[prev], currShifted, directions[index], out Point2D intersection))
            {
                AddUniquePoint(offsetVertices, new Point3D(intersection.X, intersection.Y, 0));
            }
            else
            {
                var averageNormal = new Vector2D(
                    inwardNormals[prev].X + inwardNormals[index].X,
                    inwardNormals[prev].Y + inwardNormals[index].Y);

                if (averageNormal.Length < GeometryTolerance)
                    averageNormal = inwardNormals[index];
                averageNormal.Normalize();

                AddUniquePoint(offsetVertices, new Point3D(
                    vertex.X + averageNormal.X * inwardDistance,
                    vertex.Y + averageNormal.Y * inwardDistance,
                    0));
            }
        }

        if (offsetVertices.Count < 3)
            return loop;

        if (offsetVertices[0].DistanceTo(offsetVertices[^1]) > GeometryTolerance)
            offsetVertices.Add(new Point3D(offsetVertices[0].X, offsetVertices[0].Y, 0));

        var bulges = new List<double>(offsetVertices.Count - 1);
        for (int index = 0; index < offsetVertices.Count - 1; index++)
            bulges.Add(0);

        return new Loop2D(offsetVertices, bulges);
    }
    catch
    {
        return loop;
    }
}

bool TryInsetRusticLoop(double centerX,
                        double centerY,
                        double radius,
                        double a,
                        double ust,
                        double inset,
                        double topBulge,
                        out Loop2D innerLoop)
{
    innerLoop = new Loop2D(new List<Point3D>(), new List<double>());

    if (inset <= GeometryTolerance)
        return false;

    double halfChord = centerX - a;
    double innerHalfChord = halfChord - inset;
    double innerRadius = radius - inset;

    if (innerHalfChord <= GeometryTolerance || innerRadius <= GeometryTolerance)
        return false;

    double inside = innerRadius * innerRadius - innerHalfChord * innerHalfChord;
    if (inside <= GeometryTolerance)
        return false;

    double yEnd = centerY + Math.Sqrt(Math.Max(0, inside));
    double yBottom = ust + inset;
    if (yEnd - yBottom <= GeometryTolerance)
        return false;

    double yCrown = centerY + innerRadius;
    double innerSagitta = yCrown - yEnd;
    double innerBulgeMagnitude = innerSagitta / innerHalfChord;
    double innerTopBulge = topBulge >= 0 ? innerBulgeMagnitude : -innerBulgeMagnitude;

    double leftX = centerX - innerHalfChord;
    double rightX = centerX + innerHalfChord;

    innerLoop = new Loop2D(new List<Point3D>
    {
        new Point3D(rightX, yEnd, 0),
        new Point3D(leftX, yEnd, 0),
        new Point3D(leftX, yBottom, 0),
        new Point3D(rightX, yBottom, 0),
        new Point3D(rightX, yEnd, 0)
    }, new List<double>
    {
        innerTopBulge,
        0,
        0,
        0
    });

    return true;
}

ICurve RectProfile(double width, double depth)
{
    width = Math.Max(0.1, width);
    depth = Math.Max(0.01, depth);
    double halfWidth = width / 2.0;

    var profile = new LinearPath(new List<Point3D>
    {
        P2(-halfWidth, -SurfaceLift),
        P2(halfWidth, -SurfaceLift),
        P2(halfWidth, depth),
        P2(-halfWidth, depth),
        P2(-halfWidth, -SurfaceLift)
    });

    profile.Regen(0.1);
    return profile;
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

bool TryStartFrame(ICurve rail, Plane facePlane, out Point3D start, out Vector3D radial, out Vector3D axial, out Vector3D tangent)
{
    Interval domain = rail.Domain;
    start = rail.PointAt(domain.Min);
    Point3D near = rail.PointAt(domain.Min + (domain.Max - domain.Min) * 0.001);
    tangent = new Vector3D(start, near);
    radial = Vector3D.AxisX;
    axial = Vector3D.AxisZ;

    if (tangent.Length < GeometryTolerance)
        return false;

    tangent.Normalize();
    axial = (Vector3D)facePlane.AxisZ.Clone();
    radial = Vector3D.Cross(tangent, axial);
    if (radial.Length < GeometryTolerance)
        radial = (Vector3D)facePlane.AxisX.Clone();
    radial.Normalize();

    axial = Vector3D.Cross(radial, tangent);
    axial.Normalize();
    if (Vector3D.Dot(axial, facePlane.AxisZ) < 0)
    {
        axial.Negate();
        radial.Negate();
    }

    return true;
}

Brep ApplyCutter(Brep door, Brep cutter)
{
    try
    {
        Brep[]? diff = Brep.Difference(door, cutter);
        if (diff != null && diff.Length > 0)
        {
            diff[0].Regen(DisplayRegenTolerance);
            return diff[0];
        }
    }
    catch
    {
    }

    return door;
}

Brep? BuildPocketCutter(ScriptingFunctions script, ICurve loop, double depth)
{
    if (depth <= 0)
        return null;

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
    catch
    {
        return null;
    }
}

Brep PocketRingWithCurves(ScriptingFunctions script, Brep door, ICurve outerLoop, ICurve innerLoop, double depth)
{
    var outerCutter = BuildPocketCutter(script, outerLoop, depth);
    var innerCutter = BuildPocketCutter(script, innerLoop, depth + 0.1);
    if (outerCutter == null || innerCutter == null)
        return door;

    try
    {
        var ring = Brep.Difference(outerCutter, innerCutter);
        if (ring == null || ring.Length == 0)
            return door;

        ring[0].MaterialName = script.MaterialName;
        ring[0].ColorMethod = script.ColorMethod;
        ring[0].MergeFaces();
        ring[0].Regen(DisplayRegenTolerance);
        return ApplyCutter(door, ring[0]);
    }
    catch
    {
        return door;
    }
}

Brep SweepTool(ScriptingFunctions script, Brep door, ICurve rail, ICurve profile)
{
    if (!TryStartFrame(rail, script.BaseDoorPlane, out Point3D start, out Vector3D radial, out Vector3D axial, out Vector3D tangent))
        return door;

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

Brep ApplyLineSweep(ScriptingFunctions script, Brep door, ICurve profile, double x0, double y0, double x1, double y1)
{
    if (Math.Abs(x1 - x0) < GeometryTolerance && Math.Abs(y1 - y0) < GeometryTolerance)
        return door;

    var rail = new LinearPath(new List<Point3D>
    {
        LocalPoint(script, x0, y0),
        LocalPoint(script, x1, y1)
    });

    return SweepTool(script, door, rail, profile);
}

Brep ApplyRectangleRail(ScriptingFunctions script, Brep door, ICurve profile, double x0, double y0, double x1, double y1)
{
    double minX = Math.Min(x0, x1);
    double maxX = Math.Max(x0, x1);
    double minY = Math.Min(y0, y1);
    double maxY = Math.Max(y0, y1);
    double midX = (minX + maxX) / 2.0;

    var rail = new LinearPath(new List<Point3D>
    {
        LocalPoint(script, midX, minY),
        LocalPoint(script, maxX, minY),
        LocalPoint(script, maxX, maxY),
        LocalPoint(script, minX, maxY),
        LocalPoint(script, minX, minY),
        LocalPoint(script, midX, minY)
    });

    return SweepTool(script, door, rail, profile);
}

bool TryArcGeometry(double width,
                    double a,
                    double ust,
                    double yy,
                    double height,
                    out double centerX,
                    out double centerY,
                    out double radius)
{
    centerX = width / 2.0;
    centerY = 0;
    radius = 0;

    double halfChord = (width - 2.0 * a) / 2.0;
    if (halfChord <= GeometryTolerance || yy <= GeometryTolerance)
        return false;

    radius = (halfChord * halfChord + yy * yy) / (2.0 * yy);
    centerY = height - ust - radius;
    return yy / halfChord <= 1.0 + GeometryTolerance;
}

double ArcTopY(double x, double centerX, double centerY, double radius)
{
    double dx = x - centerX;
    double inside = radius * radius - dx * dx;
    if (inside < 0 && inside > -0.001)
        inside = 0;

    return centerY + Math.Sqrt(Math.Max(0, inside));
}

CompositeCurve ArchedRectLoop(ScriptingFunctions script,
                              double leftX,
                              double rightX,
                              double bottomY,
                              double centerX,
                              double centerY,
                              double radius)
{
    double minX = Math.Min(leftX, rightX);
    double maxX = Math.Max(leftX, rightX);

    var bottomLeft = LocalPoint(script, minX, bottomY);
    var bottomRight = LocalPoint(script, maxX, bottomY);

    if (radius <= GeometryTolerance || maxX - minX <= GeometryTolerance)
    {
        return new CompositeCurve(new List<ICurve>
        {
            new Line(bottomLeft, bottomRight),
            new Line(bottomRight, bottomLeft)
        });
    }

    double leftSpringY = ArcTopY(minX, centerX, centerY, radius);
    double rightSpringY = ArcTopY(maxX, centerX, centerY, radius);
    double crownY = centerY + radius;

    if (leftSpringY <= bottomY + GeometryTolerance || rightSpringY <= bottomY + GeometryTolerance)
    {
        return new CompositeCurve(new List<ICurve>
        {
            new Line(bottomLeft, bottomRight),
            new Line(bottomRight, bottomLeft)
        });
    }

    var rightSpring = LocalPoint(script, maxX, rightSpringY);
    var crown = LocalPoint(script, centerX, crownY);
    var leftSpring = LocalPoint(script, minX, leftSpringY);

    return new CompositeCurve(new List<ICurve>
    {
        new Line(bottomLeft, bottomRight),
        new Line(bottomRight, rightSpring),
        new Arc(rightSpring, crown, leftSpring, false),
        new Line(leftSpring, bottomLeft)
    });
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = Math.Max(0.1, ParValueAny(parameters, 18, "materialThickness", "doorThickness"));
    var script = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
    double width = script.BaseDoorWidth;
    double height = script.BaseDoorHeight;

    double minimum = ParValueAny(parameters, 150, "minimum", "xMin", "yMin");
    double limit = ParValue(parameters, "limit", 350);
    double a = ParValue(parameters, "a", 50);
    double aa = ParValue(parameters, "aa", 30);
    double ad = Math.Max(0.01, ParValue(parameters, "ad", 6));
    double yy = Math.Max(0.01, ParValue(parameters, "yy", 60));
    double gaps = Math.Max(0.1, ParValue(parameters, "gaps", 60));
    double cW = Math.Max(0.1, ParValue(parameters, "cW", 20));
    double cT = Math.Max(0.1, ParValue(parameters, "cT", 6));
    double extEdgeVtoolExist = Math.Max(0, ParValue(parameters, "extEdgeVtoolExist", 0));
    double edgeCornerRExist = Math.Max(0, ParValue(parameters, "edgeCornerRExist", 0));
    double extVAngle = ParValueAny(parameters, 90, "extVAngle", "vToolAngle", "aV", "tipAngle");

    double ust = a;
    if (aa <= 0)
        aa = a;

    if (width < limit && height < limit)
    {
        ust = aa;
        a = aa;
    }
    else if (height < limit && width > limit)
    {
        ust = aa;
    }
    else if (width < limit && height > limit)
    {
        a = aa;
    }    if (width < minimum || height < minimum) return new DoorResult(baseDoor);


    var doorParts = script.AdjustEdgeStrips(parameters);
    Brep door = doorParts[0];


    door = ApplyCornerRadius(script, door, edgeCornerRExist, doorThickness);


    if (extEdgeVtoolExist > 0)
        door = ApplyRectangleRail(script, door, VProfile(extEdgeVtoolExist, extVAngle), 0, 0, width, height);

    if (!TryArcGeometry(width, a, ust, yy, height, out double centerX, out double centerY, out double radius))
    {
        doorParts[0] = door;
        return new DoorResult(doorParts);
    }

    double yh = ust + yy;
    double halfChord = (width - 2.0 * a) / 2.0;
    if (halfChord <= GeometryTolerance) { doorParts[0] = door; return new DoorResult(doorParts); }

    if (cW > 0)
    {
        var outerCurve = ArchedRectLoop(script, a, width - a, ust, centerX, centerY, radius);

        double innerLeft = a + cW;
        double innerRight = width - a - cW;
        double innerBottom = ust + cW;
        double innerRadius = radius - cW;

        if (innerRight - innerLeft > GeometryTolerance && innerRadius > GeometryTolerance)
        {
            var innerCurve = ArchedRectLoop(script, innerLeft, innerRight, innerBottom, centerX, centerY, innerRadius);
            door = PocketRingWithCurves(script, door, outerCurve, innerCurve, ad);
        }
    }

    double gobekGenislik = width - 2.0 * a;
    int nLines = (int)Math.Floor(gobekGenislik / gaps);
    if ((gobekGenislik / gaps) - nLines >= 0.5)
        nLines += 1;
    nLines = Math.Max(1, nLines);

    if (cT > 0 && nLines > 1)
    {
        var narrowProfile = RectProfile(cT, ad);
        double modifiedSpacing = gobekGenislik / nLines;

        bool hasRingFrame = cW > 0 && radius - cW > GeometryTolerance;
        double grooveRadius = hasRingFrame ? radius - cW : radius;
        double grooveBottomCenter = hasRingFrame ? ust + cW - cT / 2.0 : ust;
        double topClearance = Math.Max(0.05, cT * 0.1);

        double minCenterX = hasRingFrame ? a + cW + cT / 2.0 : a + cT / 2.0;
        double maxCenterX = hasRingFrame ? width - a - cW - cT / 2.0 : width - a - cT / 2.0;

        for (int index = 1; index < nLines; index++)
        {
            double x = a + index * modifiedSpacing;
            if (x < minCenterX - GeometryTolerance || x > maxCenterX + GeometryTolerance)
                continue;

            double topY = ArcTopY(x, centerX, centerY, grooveRadius);
            double grooveTopCenter = topY + cT / 2.0 - topClearance;

            if (grooveTopCenter > grooveBottomCenter + GeometryTolerance)
                door = ApplyLineSweep(script, door, narrowProfile, x, grooveTopCenter, x, grooveBottomCenter);
        }
    }

    doorParts[0] = door;
    return new DoorResult(doorParts);
}

RunScript(baseDoor, baseDoorPlane, parameters)
