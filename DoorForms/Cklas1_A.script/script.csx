// 101_CKLAS1_A

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
	double doorThickness = 18;
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

	// Parameters (defaults match data.json)
	double minimum          = 150; // X-Y minimum kenar uzunlugu
	double limit            = 250; // Kucuk kapak deseni limit degeri
	double a                = 70;  // Kenardan ic kenara mesafe
	double aa               = 30;  // Dar kapaklar icin dis kenardan ic kenara mesafe
	double cT               = 6;   // Kanal bicak capi (line width)
	double extEdgeRtoolExist  = 6; // Dis kenar pah islemi var mi? (CAM marker only)
	double topGrooveExist     = 2; // Kanal cizgileri derinligi (Yok:0)
	double edgeCornerRExist   = 3; // Dis kenar kose radus (CAM marker only)

	foreach (Par p in parameters)
	{
		if (p.name == "minimum")            minimum = p.value;
		if (p.name == "limit")              limit = p.value;
		if (p.name == "a")                  a = p.value;
		if (p.name == "aa")                 aa = p.value;
		if (p.name == "cT")                 cT = p.value;
		if (p.name == "extEdgeRtoolExist")  extEdgeRtoolExist = p.value;
		if (p.name == "topGrooveExist")     topGrooveExist = p.value;
		if (p.name == "edgeCornerRExist")   edgeCornerRExist = p.value;
	}

	// Part-too-small guard
	if (S.BaseDoorWidth < minimum || S.BaseDoorHeight < minimum)
		return new DoorResult(baseDoor);

	// Narrow-door offset adjustment (mirrors Lua aa logic)
	double ust = a;
	if (aa <= 0) aa = a;

	if (S.BaseDoorWidth < limit && S.BaseDoorHeight < limit)
	{
		ust = aa;
		a   = aa;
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

	// 4 inner grooves (left, right, bottom, top)
	if (topGrooveExist > 0)
	{
		double distance  = a   + cT / 2;
		double distance2 = ust + cT / 2;

		// left vertical
		var p1 = new Point3D(distance, 0, 0);
		var p2 = new Point3D(distance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		// right vertical
		p1 = new Point3D(S.BaseDoorWidth - distance, 0, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		// bottom horizontal
		p1 = new Point3D(distance, distance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, distance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);

		// top horizontal
		p1 = new Point3D(distance, S.BaseDoorHeight - distance2, 0);
		p2 = new Point3D(S.BaseDoorWidth - distance, S.BaseDoorHeight - distance2, 0);
		doorFinal = S.LineOperation(doorFinal, topGrooveExist, p1, p2, cT);
	}

	return new DoorResult(doorFinal);
}

RunScript(baseDoor, baseDoorPlane, parameters)
