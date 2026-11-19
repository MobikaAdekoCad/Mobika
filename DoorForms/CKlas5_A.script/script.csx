// 105_CKLAS5_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 250;
	double a = 65;
	double aa = 40;
	double ad = 6;
	double d = 3;
	double aV = 140;
	double gaps = 65;
	double sbt = 0;
	double cT = 6;
	double intGrooveExist = 2;
	double edgeCornerRExist = 2;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "ad") ad = p.value;
		if (p.name == "d") d = p.value;
		if (p.name == "aV") aV = p.value;
		if (p.name == "gaps") gaps = p.value;
		if (p.name == "sbt") sbt = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "intGrooveExist") intGrooveExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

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

	double sunkenWidth = (ad > 0 && aV > 0) ? ad * Math.Tan((Math.PI * aV / 180.0) / 2.0) : 0;
	if (S.BaseDoorWidth < 2 * a + 2 * sunkenWidth || S.BaseDoorHeight < 2 * ust + 2 * sunkenWidth)
		return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

	if (cT > 0)
	{
		double topGrooveExist = 3;
		double topDistance = a + cT / 2;
		double topDistance2 = ust + cT / 2;

		var p1 = new Point3D(topDistance, 0, 0);
		var p2 = new Point3D(topDistance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(S.BaseDoorWidth - topDistance, 0, 0);
		p2 = new Point3D(S.BaseDoorWidth - topDistance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(topDistance, topDistance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - topDistance, topDistance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		p1 = new Point3D(topDistance, S.BaseDoorHeight - topDistance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - topDistance, S.BaseDoorHeight - topDistance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);
	}

	if (ad > 0 && aV > 0)
	{
		var framePoints = new List<Point3D>
		{
			new Point3D(a + sunkenWidth, ust + sunkenWidth, 0),
			new Point3D(S.BaseDoorWidth - a - sunkenWidth, ust + sunkenWidth, 0),
			new Point3D(S.BaseDoorWidth - a - sunkenWidth, S.BaseDoorHeight - ust - sunkenWidth, 0),
			new Point3D(a + sunkenWidth, S.BaseDoorHeight - ust - sunkenWidth, 0),
			new Point3D(a + sunkenWidth, ust + sunkenWidth, 0)
		};

		doorFinal = S.PolylineOperationV2(doorFinal, framePoints, 2 * sunkenWidth, ad, "V-Shape", aV, null, false);

			if (intGrooveExist > 0)
			{
				double innerDistanceX = a + 2 * sunkenWidth + d;
				double innerDistanceY = ust + 2 * sunkenWidth + d;
				if (cT > 0 && innerDistanceX > 0 && innerDistanceY > 0 && S.BaseDoorWidth > 2 * innerDistanceX && S.BaseDoorHeight > 2 * innerDistanceY)
				{
					double lineOverlap = cT / 2.0;
					double leftX = Math.Max(0, innerDistanceX - lineOverlap);
					double rightX = Math.Min(S.BaseDoorWidth, S.BaseDoorWidth - innerDistanceX + lineOverlap);
					double topY = Math.Max(0, innerDistanceY - lineOverlap);
					double bottomY = Math.Min(S.BaseDoorHeight, S.BaseDoorHeight - innerDistanceY + lineOverlap);

					var leftTop = new Point3D(innerDistanceX, innerDistanceY, 0);
					var rightTop = new Point3D(S.BaseDoorWidth - innerDistanceX, innerDistanceY, 0);
					var rightBottom = new Point3D(S.BaseDoorWidth - innerDistanceX, S.BaseDoorHeight - innerDistanceY, 0);
					var leftBottom = new Point3D(innerDistanceX, S.BaseDoorHeight - innerDistanceY, 0);

					doorFinal = S.LineOperation(doorFinal, intGrooveExist, new Point3D(leftX, leftTop.Y, 0), new Point3D(rightX, rightTop.Y, 0), cT);
					doorFinal = S.LineOperation(doorFinal, intGrooveExist, new Point3D(rightTop.X, topY, 0), new Point3D(rightBottom.X, bottomY, 0), cT);
					doorFinal = S.LineOperation(doorFinal, intGrooveExist, new Point3D(rightX, rightBottom.Y, 0), new Point3D(leftX, leftBottom.Y, 0), cT);
					doorFinal = S.LineOperation(doorFinal, intGrooveExist, new Point3D(leftBottom.X, bottomY, 0), new Point3D(leftTop.X, topY, 0), cT);
				}

				double gobekGenislik = S.BaseDoorWidth - 2 * a - 4 * sunkenWidth - 2 * sbt - 2 * d;
				if (gaps > 0 && gobekGenislik > 0 && cT > 0)
				{
					int stepX = (int)Math.Floor(gobekGenislik / gaps);
					if ((gobekGenislik / gaps) - stepX >= 0.5) stepX++;

					double aprxGaps = gobekGenislik / (stepX + 1);
					double startX;
					if (sbt == 0)
					{
						startX = a + 2 * sunkenWidth + d + aprxGaps;
					}
					else
					{
						startX = a + 2 * sunkenWidth + sbt + d + aprxGaps / 2;
						stepX++;
					}

					double innerOffset = ust + d + 2 * sunkenWidth;
					if (innerOffset > 0 && S.BaseDoorHeight > 2 * innerOffset)
					{
						for (int i = 0; i <= stepX - 1; i++)
						{
							double x = startX + i * aprxGaps;
							doorFinal = S.LineOperation(doorFinal, intGrooveExist, new Point3D(x, innerOffset, 0), new Point3D(x, S.BaseDoorHeight - innerOffset, 0), cT);
						}
					}
				}
			}
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)