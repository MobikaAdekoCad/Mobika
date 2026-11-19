DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    double offset = 0.0;
    double offset2 = 0.0;
    double minimum = 150.0;
    double limit = 350.0;
    double depth = 3.0;
    double frameThickness = 0.0;
    double spacing = 50.0;
    double lineWidth = 6.0;

    foreach (Par p in parameters)
    {
        if (p.name == "minimum") minimum = p.value;
        if (p.name == "limit") limit = p.value;
        if (p.name == "offset") offset = p.value;
        if (p.name == "depth") depth = p.value;
        if (p.name == "offset2") offset2 = p.value;
        if (p.name == "frameThickness") frameThickness = p.value;
        if (p.name == "spacing") spacing = p.value;
        if (p.name == "lineWidth") lineWidth = p.value;
    }

    if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
    {
        // print("Part dimension too small")
        return new DoorResult(baseDoor);
    }

    var ust = offset;
    if (offset2 <= 0)
    {
        offset2 = offset;
    }

    if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit)
    {
        ust = offset2;
        offset = offset2;
    }
    else if (S.BaseDoorHeight < limit && S.BaseDoorWidth > limit)
    {
        ust = offset2;
    }
    else if (S.BaseDoorWidth < limit && S.BaseDoorHeight > limit)
    {
        offset = offset2;
    }

	//DISTAKI DIKDORTGEN KANAL
    var p1 = new Point3D(offset, ust, 0);
    var p2 = new Point3D(S.BaseDoorWidth - offset, S.BaseDoorHeight - ust, 0);
	var doorFinal = S.AdjustEdgeStrips(parameters);
    doorFinal = S.FrameOperation(doorFinal, depth, p1, p2, frameThickness);

	//IC dik kanallar
	var horDist = S.BaseDoorWidth - 2 * offset;
    var verDist = S.BaseDoorHeight - 2 * ust;
    int nLines = (int)Math.Floor(horDist / spacing);

    if ((horDist / spacing) - nLines >= 0.5)
    {
        nLines += 1;
    }

    var modifiedSpacing = horDist / nLines;
	
	List<double> distances = new List<double>();
	for (var i = 1; i <= nLines-1; i++)
    {
		distances.Add(offset + i * modifiedSpacing);
    }
	
	doorFinal = S.SweepVerticalOperation(doorFinal, distances, lineWidth, depth, ust + 0.1, ust + verDist - 0.1);
    DoorResult result = new DoorResult(doorFinal);
    return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)