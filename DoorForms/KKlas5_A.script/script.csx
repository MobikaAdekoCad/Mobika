// ADekoCAM Model Script Translated to C#

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters from Lua
    double minimum = 150;
    double limit = 350;
    double a = 60;
    double aa = 20;
    double ad = 6;
    double b = 0;
    double d = 0;
    double aV = 120;
    double gaps = 50;
    double cT = 6;
    double sbt = 0;
    double intGrooveExist = 2;
    double extGrooveExist = 2;
    double extEdgeRtoolExist = 0;
    double edgeCornerRExist = 3;

    // Parse parameters
    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "a") a = p.value;
        if (p.name == "aa") aa = p.value;
        if (p.name == "ad") ad = p.value;
        if (p.name == "b") b = p.value;
        if (p.name == "d") d = p.value;
        if (p.name == "aV") aV = p.value;
        if (p.name == "gaps") gaps = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "sbt") sbt = p.value;
        if (p.name == "intGrooveExist") intGrooveExist = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
        if (p.name == "extEdgeRtoolExist") extEdgeRtoolExist = p.value;
        if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
    }

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
        return new DoorResult(baseDoor);

    // Adaptive Margin Logic
    double ust = a;
    if (aa <= 0) aa = a;

    if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit)
    {
        ust = aa;
        a = aa;
    }
    else if (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
    {
        ust = aa;
    }
    else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
    {
        a = aa;
    }

    if (d == 0) d = 0.1; // Safety fallback from Lua

    double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
    double minXCalculated = 2 * a + 2 * sunkenWidth;
    double minYCalculated = 2 * ust + 2 * sunkenWidth;

    if (S.BaseDoorWidth < minXCalculated || S.BaseDoorHeight < minYCalculated)
        return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    // 1. Edge Corner Radius (Corner Chamfer/Fillet)
    if (edgeCornerRExist > 0)
    {
        double q = Math.Tan(Math.PI / 8.0);
        var bulges = new List<double> { 0, -q, 0 };

        var leftUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(0, 0, 0), new Point3D(0, edgeCornerRExist, 0), new Point3D(edgeCornerRExist, 0, 0)
        };
        var rightUpperCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, 0, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, 0, 0), new Point3D(S.BaseDoorWidth, edgeCornerRExist, 0)
        };
        var rightLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0), new Point3D(S.BaseDoorWidth, S.BaseDoorHeight - edgeCornerRExist, 0), new Point3D(S.BaseDoorWidth - edgeCornerRExist, S.BaseDoorHeight, 0)
        };
        var leftLowerCornerFilletPtList = new List<Point3D> {
            new Point3D(0, S.BaseDoorHeight, 0), new Point3D(edgeCornerRExist, S.BaseDoorHeight, 0), new Point3D(0, S.BaseDoorHeight - edgeCornerRExist, 0)
        };

        doorFinal = S.PocketOperation(doorFinal, leftLowerCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, leftUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightUpperCornerFilletPtList, doorThickness, false, bulges);
        doorFinal = S.PocketOperation(doorFinal, rightLowerCornerFilletPtList, doorThickness, false, bulges);
    }

    // Local function to generate closed rectangular point loops
    List<Point3D> GetRectPts(double offsetX, double offsetY)
    {
        return new List<Point3D> {
            new Point3D(offsetX, offsetY, 0),
            new Point3D(S.BaseDoorWidth - offsetX, offsetY, 0),
            new Point3D(S.BaseDoorWidth - offsetX, S.BaseDoorHeight - offsetY, 0),
            new Point3D(offsetX, S.BaseDoorHeight - offsetY, 0),
            new Point3D(offsetX, offsetY, 0)
        };
    }

    // 2. External Groove
    if (extGrooveExist > 0)
    {
        double ex_x = a + cT / 2.0 - b;
        double ex_y = ust + cT / 2.0 - b;
        var extGroovePts = GetRectPts(ex_x, ex_y);
        doorFinal = S.PolylineOperationV2(doorFinal, extGroovePts, cT, extGrooveExist, "Rectangle", 0, null, false);
    }

    // 3. V-Shape Sunken Frame
    if (ad > 0 && aV > 0)
    {
        var vGroovePts = GetRectPts(a + sunkenWidth, ust + sunkenWidth);
        doorFinal = S.PolylineOperationV2(doorFinal, vGroovePts, 2 * sunkenWidth, ad, "V-Shape", aV, null, false);
    }

    // 4. External Edge Radius/Chamfer Sweep
    if (extEdgeRtoolExist > 0)
    {
        var extEdgePts = GetRectPts(0, 0);
        // Using Rectangle profile to mimic a direct edge drop path mapping exactly to perimeter bounds
        doorFinal = S.PolylineOperationV2(doorFinal, extEdgePts, extEdgeRtoolExist * 2, extEdgeRtoolExist, "Rectangle", 0, null, false);
    }

    // 5. Internal Groove & Center Lines
    if (intGrooveExist > 0)
    {
        double in_x = a + 2 * sunkenWidth + d;
        double in_y = ust + 2 * sunkenWidth + d;
        var intGroovePts = GetRectPts(in_x, in_y);
        doorFinal = S.PolylineOperationV2(doorFinal, intGroovePts, cT, intGrooveExist, "Rectangle", 0, null, false);

        // Center lines math matching original Lua logic
        double gobekGenislik = S.BaseDoorWidth - 2 * a - 2 * sunkenWidth - 2 * sbt - 2 * d;
        int stepX = (int)Math.Floor(gobekGenislik / gaps);
        
        if ((gobekGenislik / gaps) - stepX >= 0.5)
        {
            stepX++;
        }

        double aprxGaps = gobekGenislik / (stepX + 1);
        double eStart = 0;

        if (sbt == 0)
        {
            eStart = a + sunkenWidth + d + aprxGaps;
        }
        else
        {
            eStart = a + sunkenWidth + sbt + d + aprxGaps / 2.0;
            stepX++;
        }

        double lineOffset = ust + 2 * sunkenWidth + d;

        for (int i = 0; i < stepX; i++)
        {
            double xPos = eStart + (i * aprxGaps);
            var pStart = new Point3D(xPos, lineOffset, 0);
            var pEnd = new Point3D(xPos, S.BaseDoorHeight - lineOffset, 0);

            doorFinal = S.LineOperation(doorFinal, intGrooveExist, pStart, pEnd, cT);
        }
    }

    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)