DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 20.6;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);
	
	// extract model parameters, customizable USER SECTION
	double glassThickness = 4.0;
	double glassBottomOffset = 14.0;
	double glassRightOffset = 14.0;
	double glassTopOffset = 14.0;
	double glassLeftOffset = 14.0;
	double glassBackOffset = 14.3;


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