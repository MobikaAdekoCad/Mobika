// 110_CIZGILI_B

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	double minimum = 150;
	double limit = 250;
	double a = 70;
	double aa = 30;
	double ad = 2.5;
	double gaps = 20;
	double cT = 5;
	double glassFrontDepth = 12;
	double glassBackDepth = 8;
	double glassOffset = 8;
	double extEdgeVtoolExist = 0;
	double edgeCornerRExist = 0;

	foreach (Par p in parameters)
	{
		if (p.name == "minimum") minimum = p.value;
		if (p.name == "limit") limit = p.value;
		if (p.name == "a") a = p.value;
		if (p.name == "aa") aa = p.value;
		if (p.name == "ad") ad = p.value;
		if (p.name == "gaps") gaps = p.value;
		if (p.name == "cT") cT = p.value;
		if (p.name == "extEdgeVtoolExist") extEdgeVtoolExist = p.value;
		if (p.name == "edgeCornerRExist") edgeCornerRExist = p.value;
	}

	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum || cT <= 0 || ad <= 0)
		return new DoorResult(baseDoor);

	gaps = 2 * cT;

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

	var doorFinal = S.AdjustEdgeStrips(parameters);
	double sideX = a + cT / 2;
	doorFinal = S.LineOperation(doorFinal, ad, new Point3D(sideX, 0, 0), new Point3D(sideX, S.BaseDoorHeight, 0), cT);

	sideX = S.BaseDoorWidth - a - cT / 2;
	doorFinal = S.LineOperation(doorFinal, ad, new Point3D(sideX, 0, 0), new Point3D(sideX, S.BaseDoorHeight, 0), cT);
	double y = 0;

	if (S.BaseDoorHeight >= 2 * a + cT)
	{
		y = ust + 3 * gaps + 7 * cT / 2;
		doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), y, 0), cT);
		doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, S.BaseDoorHeight - y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), S.BaseDoorHeight - y, 0), cT);

		if (S.BaseDoorHeight >= 2 * (a + gaps + 2 * cT))
		{
			y = ust + 2 * gaps + 5 * cT / 2;
			doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), y, 0), cT);
			doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, S.BaseDoorHeight - y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), S.BaseDoorHeight - y, 0), cT);

			if (S.BaseDoorHeight >= 2 * (a + 2 * gaps + 3 * cT))
			{
				y = ust + gaps + 3 * cT / 2;
				doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), y, 0), cT);
				doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, S.BaseDoorHeight - y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), S.BaseDoorHeight - y, 0), cT);

				if (S.BaseDoorHeight >= 2 * (a + 3 * gaps + 4 * cT))
				{
					y = ust + cT / 2;
					doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), y, 0), cT);
					doorFinal = S.LineOperation(doorFinal, ad, new Point3D(a + cT / 2, S.BaseDoorHeight - y, 0), new Point3D(S.BaseDoorWidth - (a + cT / 2), S.BaseDoorHeight - y, 0), cT);
				}
			}
		}
	}
	
	double glassStartLineY = ust + 3 * gaps + 7 * cT / 2;

    // Eğer kapak boyu yetmediği için çizgiler hiç çizilmemişse güvenlik kontrolü
    if (S.BaseDoorHeight < 2 * a + cT) {
        glassStartLineY = ust; // Çizgi yoksa varsayılan ofset
    }

    var glassCutPt1 = new Point3D(a + cT, glassStartLineY + cT/2, 0);
    var glassCutPt2 = new Point3D(S.BaseDoorWidth - (a + cT), S.BaseDoorHeight - (glassStartLineY + cT/2), 0);
	
	doorFinal = S.RectangleOperation(doorFinal, 18, glassCutPt1, glassCutPt2);
	
	//TODO: AddGlass fonksiyonu eklenecek.

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)