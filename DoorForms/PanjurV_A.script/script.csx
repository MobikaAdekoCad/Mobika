// =============================================================================
//  406_Panjur_V_A.script  (C# translation of modelLibrary/406_Panjur_V.model/script.lua)
// =============================================================================
//  Inclined-louver ("Panjur V") door: a single section of ramped louver slats
//  spanning the full inner height (Y - 2*a) with uniform margin `a` on all
//  sides. Each band (~b tall) is an inclined pocket ramping from startingDepth
//  at its lower edge to finalDepth at its upper edge.
//
//  Simplest of the panjur family: no corner radius / edge chamfer / narrow-door
//  margin logic. cThickDiameter (rough) and cThinDiameter (fine) are CNC tool
//  passes with no csx primitive; each band is modelled as one inclined wedge.
// =============================================================================

using devDept.Eyeshot.Entities;
using devDept.Geometry;
using static adekoCAD.Functions;

DoorResult RunScript(Brep baseDoor, Plane baseDoorPlane, List<Par> parameters)
{
    double doorThickness = 18;
    ScriptingFunctions S = new ScriptingFunctions(baseDoor, doorThickness, baseDoorPlane);

    // --- Default Parameters (match data.json) ---
    double a              = 50;   // Kenardan ic kenara mesafe (uniform margin)
    double b              = 45;   // Bir egimli yuzeyin / panjur yuksekligi (band height)
    double dist           = 0;   // Kaba talas / panjur bicak capi
    double cThinDiameter  = 5;    // Ince tarama bicak capi (0: calismaz)
    double startingDepth  = 0;    // Panjur yuzey tarama baslangic derinligi
    double finalDepth     = 5;    // Panjur yuzey tarama bitis derinligi

    // --- Parse User Parameters ---
    foreach (Par p in parameters)
    {
        if (p.name == "a")              a = p.value;
        if (p.name == "b")              b = p.value;
        if (p.name == "dist")            dist = p.value;
        if (p.name == "cThinDiameter")  cThinDiameter = p.value;
        if (p.name == "startingDepth")  startingDepth = p.value;
        if (p.name == "finalDepth")     finalDepth = p.value;
    }

    // --- Hard minimum-size guard (mirrors Lua: X<200 or Y<200) ---
    if (S.BaseDoorWidth < 200 || S.BaseDoorHeight < 200)
        return new DoorResult(baseDoor);

    if (b <= 0 || a * 2.0 >= S.BaseDoorWidth) return new DoorResult(baseDoor);

	var doorFinal = S.AdjustEdgeStrips(parameters);

    doorFinal = S.PanjurOperation(doorFinal, startingDepth, finalDepth, doorThickness,dist,a,a,a,a);

    return new DoorResult(doorFinal);
}
RunScript(baseDoor, baseDoorPlane, parameters)
