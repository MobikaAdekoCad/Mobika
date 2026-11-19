DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18.0;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
	
	// extract model parameters, customizable USER SECTION
	double glassThickness = 4.0;
	double glassBottomOffset = 1.5;
	double glassRightOffset = 1.5;
	double glassTopOffset = 1.5;
	double glassLeftOffset = 1.5;
	double glassBackOffset = 14.0;


	foreach (Par p in parameters)
	{
		if (p.name == "glassThickness") glassThickness = p.value;
		if (p.name == "glassBottomOffset") glassBottomOffset = p.value;
		if (p.name == "glassRightOffset") glassRightOffset = p.value;
		if (p.name == "glassTopOffset") glassTopOffset = p.value;
		if (p.name == "glassLeftOffset") glassLeftOffset = p.value;
		if (p.name == "glassBackOffset") glassBackOffset = p.value;

	}
    
     var doorBody = S.SweepProfiles(
        hasGlass: true,
        glassThickness: glassThickness,
        glassBottomOffset: glassBottomOffset,
        glassRightOffset: glassRightOffset,
        glassTopOffset: glassTopOffset,
        glassLeftOffset: glassLeftOffset,
        glassBackOffset: glassBackOffset
    );
    
    DoorResult result = new DoorResult(doorBody);
    return result;
}
RunScript(baseDoor, baseDoorPlane, parameters)