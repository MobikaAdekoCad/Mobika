DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane,List<Par> parameters)
{
	ScriptingFunctions S = new ScriptingFunctions(baseDoor, 18, baseDoorPlane);
	return new DoorResult(S.AdjustEdgeStrips(parameters));
}
RunScript(baseDoor, baseDoorPlane, parameters)