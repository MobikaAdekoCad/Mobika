// ADekoCAM Model Script Translated to C#

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // Default Parameters from Lua
    double minimum = 150;
    double limit = 250;
    double a = 60;
    double aa = 30;
    double ad = 5;
    double b = 15; // Vbit Ustu Kanal Kaydirma Mesafesi (kanaloffset)
    double d = 0;
    double aV = 120;
    double howMany = 3;
    double pah = 100;
    double cT = 6;
    double sbt = 0;

    double extEdgeVtoolExist = 0;
    double topGrooveExist = 6;
    double extGrooveExist = 6;
    double edgeCornerRExist = 0;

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
        if (p.name == "howMany") howMany = p.value;
        if (p.name == "pah") pah = p.value;
        if (p.name == "cT") cT = p.value;
        if (p.name == "sbt") sbt = p.value;
        if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
        if (p.name == "topGrooveExist") topGrooveExist = p.value;
        if (p.name == "extGrooveExist") extGrooveExist = p.value;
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

    if (d == 0) d = 0.1;

    // Geometric constraint checks
    if (a * howMany > S.BaseDoorHeight - a || a * howMany > S.BaseDoorWidth - a)
        return new DoorResult(baseDoor);
        
    if (howMany < 2)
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

    // Local function to generate closed rectangular point loops with 2 chamfered corners
    List<Point3D> GetChamferedRectPts(double offX, double offY, double pVal)
    {
        return new List<Point3D> {
            new Point3D(S.BaseDoorWidth - offX, S.BaseDoorHeight - offY, 0),
            new Point3D(offX + pVal, S.BaseDoorHeight - offY, 0),
            new Point3D(offX, S.BaseDoorHeight - offY - pVal, 0),
            new Point3D(offX, offY, 0),
            new Point3D(S.BaseDoorWidth - offX - pVal, offY, 0),
            new Point3D(S.BaseDoorWidth - offX, offY + pVal, 0),
            new Point3D(S.BaseDoorWidth - offX, S.BaseDoorHeight - offY, 0)
        };
    }
    // Local function to generate closed rectangular point loops with 2 chamfered corners
    List<Point3D> GetNonChamferedRectPts(double offX, double offY)
    {
        return new List<Point3D> {
            new Point3D(offX, offY, 0),
            new Point3D(S.BaseDoorWidth - offX, offY, 0),
            new Point3D(S.BaseDoorWidth - offX, S.BaseDoorHeight - offY, 0),
            new Point3D(offX, S.BaseDoorHeight - offY, 0),
            new Point3D(offX, offY, 0)
        };
    }


    // 2. V-Shape Chamfered Inner Frame
    if (ad > 0 && aV > 0)
    {
        double sunkenWidth = ad * Math.Tan((Math.PI * aV / 180.0) / 2.0);
        var mainPts = GetChamferedRectPts(a, ust, pah);
        doorFinal = S.PolylineOperationV2(doorFinal, mainPts, 2 * sunkenWidth, ad+0.01, "V-Shape", aV, null, false);
    }

 // 4. Top Groove & Corner Line Fills
    if (topGrooveExist > 0)
    {
        // Outward offset simulated by subtracting `b` (kanaloffset) from the inset distance
        var topGroovePts = GetNonChamferedRectPts(a - b, ust - b);
        doorFinal = S.PolylineOperationV2(doorFinal, topGroovePts, cT, topGrooveExist, "Rectangle", 0, null, false);

        if (extGrooveExist > 0)
        {
            // Reconstruct the missing sharp corners on the outside
            var pts1 = new List<Point3D> {
                new Point3D(S.BaseDoorWidth - a + b, ust + pah + b, 0),
                new Point3D(S.BaseDoorWidth - a + b, ust - b, 0),
                new Point3D(S.BaseDoorWidth - a - pah, ust - b, 0)
            };
            
            var pts2 = new List<Point3D> {
                new Point3D(a - b, S.BaseDoorHeight - ust - pah - b, 0),
                new Point3D(a - b, S.BaseDoorHeight - ust + b, 0),
                new Point3D(a + pah, S.BaseDoorHeight - ust + b, 0)
            };
            
            doorFinal = S.PolylineOperationV2(doorFinal, pts1, cT, extGrooveExist+0.01, "Rectangle", 0, null, false);
            doorFinal = S.PolylineOperationV2(doorFinal, pts2, cT, extGrooveExist+0.01, "Rectangle", 0, null, false);

            // Parallel lines filling the corner
            int howManyInt = (int)howMany;
            double lineGap = (pah + b) / (howManyInt + 1.0);
            
            for (int i = 1; i <= howManyInt; i++)
            {
                // Bottom Right corner lines
                var bottomLinePts = new List<Point3D> {
                    new Point3D(S.BaseDoorWidth - a + b, ust + i * lineGap, 0),
                    new Point3D(S.BaseDoorWidth - a - i * lineGap, ust - b, 0)
                };
                doorFinal = S.PolylineOperationV2(doorFinal, bottomLinePts, cT, extGrooveExist+0.01, "Rectangle", 0, null, false);

                // Top Left corner lines
                var topLinePts = new List<Point3D> {
                    new Point3D(a + i * lineGap, S.BaseDoorHeight - ust + b, 0),
                    new Point3D(a - b, S.BaseDoorHeight - ust - i * lineGap, 0)
                };
                doorFinal = S.PolylineOperationV2(doorFinal, topLinePts, cT, extGrooveExist+0.01, "Rectangle", 0, null, false);
            }
        }
    }


    // 3. External Edge V-Tool Sweep
    if (extEdgeVtoolExist > 0)
    {
        var extEdgePts = new List<Point3D> {
            new Point3D(0, 0, 0),
            new Point3D(S.BaseDoorWidth, 0, 0),
            new Point3D(S.BaseDoorWidth, S.BaseDoorHeight, 0),
            new Point3D(0, S.BaseDoorHeight, 0),
            new Point3D(0, 0, 0)
        };
        doorFinal = S.PolylineOperationV2(doorFinal, extEdgePts, extEdgeVtoolExist * 2, extEdgeVtoolExist, "V-Shape", 90, null, false);
    }



    return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)