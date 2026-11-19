// =============================================================================
//  KANKEN_B.script  (SOLID Brep port of modelLibrary/KANKEN1_B.model)
// =============================================================================
//  KANKEN_B is a parameter-driven concentric-channel door with a glazed centre.
//  The original Lua emits rectangular "Kanallar" on the front face, optional
//  paired edge-to-edge lines, optional center vertical/horizontal line sets, and
//  up to three matching back face channels. The centre opening uses the
//  innermost active K-channel offset (or an existing K*Opr=4 pocket) plus AddGlass.
//
//  Operation codes match the source model:
//    0 none, 1 flat groove, 2 ballnose, 3 fishback/rounded groove,
//    4 pocket, 5 angled V, 6 sunken V frame, 7 pattern groove.
// =============================================================================

using System;
using System.Collections.Generic;

const double DepthTolerance = 0.005;

double ParValue(List<Par> parameters, string name, double defaultValue)
{
    foreach (Par p in parameters)
    {
        if (string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase))
            return p.value;
    }

    return defaultValue;
}

double VWidth(double depth, double angle)
{
    double safeAngle = Math.Max(1.0, Math.Min(179.0, angle));
    return 2.0 * depth * Math.Tan((safeAngle * Math.PI / 180.0) / 2.0);
}

double DepthWithTolerance(double depth, double depthTolerance, double order)
{
    return depth + Math.Max(0.0, depthTolerance) * Math.Max(0.0, order);
}

bool RectExists(double width, double height, double offsetX, double offsetY)
{
    return width - 2.0 * offsetX > 0.001 && height - 2.0 * offsetY > 0.001;
}

List<Point3D> RectPts(double width, double height, double offsetX, double offsetY)
{
    return new List<Point3D>
    {
        new Point3D(offsetX, offsetY, 0),
        new Point3D(width - offsetX, offsetY, 0),
        new Point3D(width - offsetX, height - offsetY, 0),
        new Point3D(offsetX, height - offsetY, 0),
        new Point3D(offsetX, offsetY, 0)
    };
}

List<Point3D> RoundedRectPts(double width, double height, double offsetX, double offsetY, double radius)
{
    double r = Math.Abs(radius);
    double minSide = Math.Min(width, height) - 1.0;
    double maxRadius = Math.Max(0.0, (minSide - 2.0 * Math.Max(offsetX, offsetY)) / 2.0);
    r = Math.Min(r, maxRadius);

    if (r <= 0.001)
        return RectPts(width, height, offsetX, offsetY);

    return new List<Point3D>
    {
        new Point3D(offsetX + r, offsetY, 0),
        new Point3D(width - offsetX - r, offsetY, 0),
        new Point3D(width - offsetX, offsetY + r, 0),
        new Point3D(width - offsetX, height - offsetY - r, 0),
        new Point3D(width - offsetX - r, height - offsetY, 0),
        new Point3D(offsetX + r, height - offsetY, 0),
        new Point3D(offsetX, height - offsetY - r, 0),
        new Point3D(offsetX, offsetY + r, 0),
        new Point3D(offsetX + r, offsetY, 0)
    };
}

List<double> RoundedRectBulges(double radius)
{
    double b = Math.Tan(Math.PI / 8.0);
    if (radius < 0)
        b = -b;

    return new List<double> { 0, b, 0, b, 0, b, 0, b, 0 };
}

List<double> BulgesForRadius(double radius)
{
    return Math.Abs(radius) > 0.001 ? RoundedRectBulges(radius) : null;
}

Brep FirstOrOriginal(List<Brep> result, Brep original)
{
    return result != null && result.Count > 0 ? result[0] : original;
}

Brep ApplyCornerRadius(ScriptingFunctions script, Brep door, double radius, double doorThickness)
{
    if (radius <= 0)
        return door;

    double cr = Math.Min(radius, Math.Min(script.BaseDoorWidth, script.BaseDoorHeight) / 2.0);
    double q = Math.Tan(Math.PI / 8.0);
    var bulges = new List<double> { 0, -q, 0 };

    door = FirstOrOriginal(script.PocketOperation(door, new List<Point3D>
    {
        new Point3D(0, 0, 0),
        new Point3D(0, cr, 0),
        new Point3D(cr, 0, 0)
    }, doorThickness, false, bulges), door);

    door = FirstOrOriginal(script.PocketOperation(door, new List<Point3D>
    {
        new Point3D(script.BaseDoorWidth, 0, 0),
        new Point3D(script.BaseDoorWidth - cr, 0, 0),
        new Point3D(script.BaseDoorWidth, cr, 0)
    }, doorThickness, false, bulges), door);

    door = FirstOrOriginal(script.PocketOperation(door, new List<Point3D>
    {
        new Point3D(script.BaseDoorWidth, script.BaseDoorHeight, 0),
        new Point3D(script.BaseDoorWidth, script.BaseDoorHeight - cr, 0),
        new Point3D(script.BaseDoorWidth - cr, script.BaseDoorHeight, 0)
    }, doorThickness, false, bulges), door);

    door = FirstOrOriginal(script.PocketOperation(door, new List<Point3D>
    {
        new Point3D(0, script.BaseDoorHeight, 0),
        new Point3D(cr, script.BaseDoorHeight, 0),
        new Point3D(0, script.BaseDoorHeight - cr, 0)
    }, doorThickness, false, bulges), door);

    return door;
}

List<Brep> ApplyChannel(ScriptingFunctions script,
                        List<Brep> door,
                        double offset,
                        double operation,
                        double depth,
                        double diaAngle,
                        double radius,
                        bool onBack,
                        double depthTolerance,
                        double depthOrder)
{
    double width = script.BaseDoorWidth;
    double height = script.BaseDoorHeight;

    if (operation <= 0 || depth <= 0 || !RectExists(width, height, offset, offset))
        return door;

    double cutDepth = DepthWithTolerance(depth, depthTolerance, depthOrder);

    var pts = Math.Abs(radius) > 0.001
        ? RoundedRectPts(width, height, offset, offset, radius)
        : RectPts(width, height, offset, offset);
    var bulges = BulgesForRadius(radius);

    if (operation == 1)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "Rectangle", 0, bulges, onBack);

    if (operation == 2)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "D-Shape", 0, bulges, onBack);

    if (operation == 3)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "D-Shape", 0, bulges, onBack);

    if (operation == 4)
        return script.PocketOperation(door, pts, cutDepth, onBack, bulges);

    if (operation == 5)
        return script.PolylineOperationV2(door, pts, VWidth(cutDepth, diaAngle), cutDepth, "V-Shape", diaAngle, bulges, onBack);

    if (operation == 6)
    {
        double sunkenWidth = cutDepth * Math.Tan((Math.Max(1.0, Math.Min(179.0, diaAngle)) * Math.PI / 180.0) / 2.0);
        double frameOffset = offset + sunkenWidth;
        if (!RectExists(width, height, frameOffset, frameOffset))
            return door;

        var framePts = Math.Abs(radius) > 0.001
            ? RoundedRectPts(width, height, frameOffset, frameOffset, radius)
            : RectPts(width, height, frameOffset, frameOffset);
        var frameBulges = BulgesForRadius(radius);
        return script.PolylineOperationV2(door, framePts, 2.0 * sunkenWidth, cutDepth, "V-Shape", diaAngle, frameBulges, onBack);
    }

    if (operation == 7)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "Rectangle", 0, bulges, onBack);

    return door;
}

List<Brep> ApplyLineOperation(ScriptingFunctions script,
                              List<Brep> door,
                              List<Point3D> pts,
                              double operation,
                              double depth,
                              double diaAngle,
                              bool onBack,
                              double depthTolerance,
                              double depthOrder)
{
    if (operation <= 0 || depth <= 0 || pts.Count < 2)
        return door;

    double cutDepth = DepthWithTolerance(depth, depthTolerance, depthOrder);

    if (operation == 1)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "Rectangle", 0, null, onBack);

    if (operation == 2 || operation == 3)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "D-Shape", 0, null, onBack);

    if (operation == 4)
        return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "Rectangle", 0, null, onBack);

    if (operation == 5)
        return script.PolylineOperationV2(door, pts, VWidth(cutDepth, diaAngle), cutDepth, "V-Shape", diaAngle, null, onBack);

    return script.PolylineOperationV2(door, pts, Math.Max(0.1, diaAngle), cutDepth, "Rectangle", 0, null, onBack);
}

List<Brep> ApplyCenterLines(ScriptingFunctions script,
                            List<Brep> door,
                            double operation,
                            double diaAngle,
                            double depth,
                            double offset,
                            double gaps,
                            double rotation,
                            double onEdge,
                            double depthTolerance,
                            double depthOrderStart)
{
    if (operation <= 0 || depth <= 0 || gaps <= 0 || offset < 0)
        return door;

    double width = script.BaseDoorWidth;
    double height = script.BaseDoorHeight;
    double span = rotation == 0 ? height - 2.0 * offset : width - 2.0 * offset;
    if (span <= 0)
        return door;

    double floorCount = Math.Floor(span / gaps);
    if (floorCount <= 0)
        return door;

    double exact = span / gaps;
    double steps = exact - floorCount >= 0.5 ? Math.Ceiling(exact) : floorCount;
    if (steps <= 0)
        return door;

    double actualGap = span / steps;
    double start = onEdge == 0 ? offset + actualGap : offset;
    double endTrim = onEdge == 0 ? 3.0 : 1.0;
    if (offset > 0)
        steps += 1.0;

    for (int i = 0; i <= (int)(steps - endTrim); i++)
    {
        double pos = start + i * actualGap;
        if (start == 0 && i == 0)
            continue;

        if (rotation == 0)
        {
            door = ApplyLineOperation(script, door, new List<Point3D>
            {
                new Point3D(offset, pos, 0),
                new Point3D(width - offset, pos, 0)
            }, operation, depth, diaAngle, false, depthTolerance, depthOrderStart + i);
        }
        else
        {
            door = ApplyLineOperation(script, door, new List<Point3D>
            {
                new Point3D(pos, offset, 0),
                new Point3D(pos, height - offset, 0)
            }, operation, depth, diaAngle, false, depthTolerance, depthOrderStart + i);
        }
    }

    return door;
}

double InnermostActiveChannelOffset(ScriptingFunctions script, List<Par> parameters)
{
    double innermost = 0;

    for (int i = 1; i <= 12; i++)
    {
        double operation = ParValue(parameters, "K" + i + "Opr", 0.0);
        if (i > 1 && operation <= 0)
            break;

        double offset = ParValue(parameters, "K" + i + "Off", 0.0);
        if (i > 1 && !RectExists(script.BaseDoorWidth, script.BaseDoorHeight, offset, offset))
            break;

        if (operation > 0 && offset > 0 && (innermost == 0 || offset < innermost))
            innermost = offset;
    }

    return innermost;
}

bool HasPocketChannel(List<Par> parameters)
{
    for (int i = 1; i <= 12; i++)
    {
        double operation = ParValue(parameters, "K" + i + "Opr", 0.0);
        if (i > 1 && operation <= 0)
            break;

        if (operation == 4)
            return true;
    }

    return false;
}

List<Brep> ApplyNestedFrontChannels(ScriptingFunctions script,
                                     List<Brep> door,
                                     List<Par> parameters,
                                     double depthTolerance)
{
    door = ApplyChannel(
        script,
        door,
        ParValue(parameters, "K1Off", 0.0),
        ParValue(parameters, "K1Opr", 0.0),
        ParValue(parameters, "K1Depth", 5.0),
        ParValue(parameters, "K1DiaAngle", 5.0),
        ParValue(parameters, "K1Radius", 0.0),
        false,
        depthTolerance,
        1);

    for (int i = 2; i <= 12; i++)
    {
        double operation = ParValue(parameters, "K" + i + "Opr", 0.0);
        if (operation <= 0)
            break;

        double offset = ParValue(parameters, "K" + i + "Off", 0.0);
        if (!RectExists(script.BaseDoorWidth, script.BaseDoorHeight, offset, offset))
            break;

        door = ApplyChannel(
            script,
            door,
            offset,
            operation,
            ParValue(parameters, "K" + i + "Depth", 5.0),
            ParValue(parameters, "K" + i + "DiaAngle", 5.0),
            ParValue(parameters, "K" + i + "Radius", 0.0),
            false,
            depthTolerance,
            i);
    }

    return door;
}

List<Brep> ApplyNestedBackChannels(ScriptingFunctions script,
                                   List<Brep> door,
                                   List<Par> parameters,
                                   double depthTolerance)
{
    for (int i = 1; i <= 3; i++)
    {
        double operation = ParValue(parameters, "KB" + i + "Opr", 0.0);
        if (operation <= 0)
            break;

        double offset = ParValue(parameters, "KB" + i + "Off", 0.0);
        if (!RectExists(script.BaseDoorWidth, script.BaseDoorHeight, offset, offset))
            break;

        door = ApplyChannel(
            script,
            door,
            offset,
            operation,
            ParValue(parameters, "KB" + i + "Depth", 5.0),
            ParValue(parameters, "KB" + i + "DiaAngle", 5.0),
            ParValue(parameters, "KB" + i + "Radius", 0.0),
            true,
            depthTolerance,
            i);
    }

    return door;
}

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18.0;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
double minimum = ParValue(parameters, "minimum", 150.0);
    double extEdgeVtoolExist = ParValue(parameters, "extEdgeVtoolExist", 0.0);
    double edgeCornerRExist = ParValue(parameters, "edgeCornerRExist", 0.0);
    double depthTolerance = DepthTolerance;

    double kLineAvailable = ParValue(parameters, "KLineAvailable", 0.0);
    double kLineRotation = ParValue(parameters, "KLineRotation", 1.0);
    double kLineOffset = ParValue(parameters, "KLineOffset", 50.0);
    double kLineDepth = ParValue(parameters, "KLineDepth", 5.0);
    double kLineToolDia = ParValue(parameters, "KLineToolDia", 5.0);

    double kVerHorOperation = ParValue(parameters, "K_VerHor_LName", 0.0);
    double kVerHorDiaAngle = ParValue(parameters, "K_VerHor_DiaAng", 5.0);
    double kVerHorOffset = ParValue(parameters, "K_VerHor_Off", 50.0);
    double kVerHorDepth = ParValue(parameters, "K_VerHor_Depth", 2.0);
    double kVerHorRotation = ParValue(parameters, "K_VerHor_Rot", 0.0);
    double kVerHorGaps = ParValue(parameters, "K_VerHor_Gaps", 20.0);
    double kVerHorOnEdge = ParValue(parameters, "K_VerHor_OnEdge", 0.0);

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    var doorParts = S.AdjustEdgeStrips(parameters);
    var doorFinal = new List<Brep> { doorParts[0] };
    doorFinal[0] = ApplyCornerRadius(S, doorFinal[0], edgeCornerRExist, doorThickness);

    if (extEdgeVtoolExist > 0)
    {
        double extDepth = DepthWithTolerance(extEdgeVtoolExist, depthTolerance, 1);
        doorFinal = S.PolylineOperationV2(doorFinal, RectPts(S.BaseDoorWidth, S.BaseDoorHeight, 0, 0), VWidth(extDepth, 90), extDepth, "V-Shape", 90, null, false);
    }

    doorFinal = ApplyCenterLines(S, doorFinal, kVerHorOperation, kVerHorDiaAngle, kVerHorDepth, kVerHorOffset, kVerHorGaps, kVerHorRotation, kVerHorOnEdge, depthTolerance, 1);

    if (kLineAvailable == 1 && kLineDepth > 0)
    {
        if (kLineRotation == 0)
        {
            doorFinal = ApplyLineOperation(S, doorFinal, new List<Point3D> { new Point3D(0, kLineOffset, 0), new Point3D(S.BaseDoorWidth, kLineOffset, 0) }, 1, kLineDepth, kLineToolDia, false, depthTolerance, 1);
            doorFinal = ApplyLineOperation(S, doorFinal, new List<Point3D> { new Point3D(0, S.BaseDoorHeight - kLineOffset, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - kLineOffset, 0) }, 1, kLineDepth, kLineToolDia, false, depthTolerance, 2);
        }
        else
        {
            doorFinal = ApplyLineOperation(S, doorFinal, new List<Point3D> { new Point3D(kLineOffset, 0, 0), new Point3D(kLineOffset, S.BaseDoorHeight, 0) }, 1, kLineDepth, kLineToolDia, false, depthTolerance, 1);
            doorFinal = ApplyLineOperation(S, doorFinal, new List<Point3D> { new Point3D(S.BaseDoorWidth - kLineOffset, 0, 0), new Point3D(S.BaseDoorWidth - kLineOffset, S.BaseDoorHeight, 0) }, 1, kLineDepth, kLineToolDia, false, depthTolerance, 2);
        }
    }

    doorFinal = ApplyNestedFrontChannels(S, doorFinal, parameters, depthTolerance);
    doorFinal = ApplyNestedBackChannels(S, doorFinal, parameters, depthTolerance);

    double windowDepthFront = Math.Max(0.0, ParValue(parameters, "windowDepthFront", 14));
    double windowDepthBack = Math.Max(0.0, ParValue(parameters, "windowDepthBack", 4));
    double glassOffset = InnermostActiveChannelOffset(S, parameters);

    if (glassOffset > 0
        && RectExists(S.BaseDoorWidth, S.BaseDoorHeight, glassOffset, glassOffset))
    {
        if (!HasPocketChannel(parameters) && windowDepthFront > 0)
        {
            doorFinal = S.PocketOperation(
                doorFinal,
                RectPts(S.BaseDoorWidth, S.BaseDoorHeight, glassOffset, glassOffset),
                windowDepthFront);
        }

        if (windowDepthBack > 0)
            doorFinal = S.AddGlass(doorFinal, windowDepthBack, glassOffset);
    }

    for (int i = 1; i < doorParts.Count; i++)
        doorFinal.Add(doorParts[i]);

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)
