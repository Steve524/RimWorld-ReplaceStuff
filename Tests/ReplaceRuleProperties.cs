using FsCheck.Xunit;
using RimWorld;
using Verse;
using Xunit;

namespace Replace_Stuff.Tests;

// Rules from past fixes, checked over generated inputs.
public class ReplaceRuleProperties
{
	static readonly ThingDef Wood = new() { defName = "WoodLog" };
	static readonly ThingDef Stone = new() { defName = "BlocksGranite" };

	static ThingDef Building(string name, bool stuffed, bool rotatable = true, Type thingClass = null) => new()
	{
		defName = name,
		rotatable = rotatable,
		thingClass = thingClass ?? typeof(Building),
		building = new BuildingProperties(),
		stuffCategories = stuffed ? [new StuffCategoryDef { defName = "Woody" }] : null,
	};

	// Wrap a built def the way blueprints/frames do (entityDefToBuild points at the building).
	static ThingDef Wrap(ThingDef built, string kind) => new() { defName = kind + built.defName, entityDefToBuild = built };

	static ThingDef Pick(ThingDef[] stuffs, int i) => stuffs[Math.Abs(i) % stuffs.Length];

	static bool StuffReplace(BuildableDef placing, BuildableDef existing, ThingDef placingStuff, ThingDef existingStuff, bool vanilla)
	{
		bool result = vanilla;
		CanReplaceAnyStuff.Postfix(ref result, placing, existing, placingStuff, existingStuff);
		return result;
	}

	// 4a3c850 and the 1.7 op_Inequality rewrite: a door or non-rotatable building replaces at any rotation;
	// everything else still needs a matching rotation.
	[Property]
	public bool RotationOnlyMattersForRotatableNonDoors(bool rotatable, bool door, bool rotationsDiffer)
	{
		ThingDef def = Building("B", stuffed: true, rotatable, door ? typeof(Building_Door) : typeof(Building));
		bool skipsAsDifferent = CanPlaceBlueprintRotDoesntMatter.AndRotMatters(rotationsDiffer, def);
		return skipsAsDifferent == (rotationsDiffer && rotatable && !door);
	}

	// The stuff postfix only adds replace cases; it never vetoes vanilla's yes.
	[Property]
	public bool NeverOverridesVanillaTrue(bool stuffed, bool sameDef, int ps, int es)
	{
		ThingDef[] stuffs = [Wood, Stone, null];
		ThingDef a = Building("A", stuffed), b = sameDef ? a : Building("B", stuffed);
		return StuffReplace(a, b, Pick(stuffs, ps), Pick(stuffs, es), vanilla: true);
	}

	// 87e2630: same building, different stuff is a replace; same stuff is not (nothing to do).
	// Holds whether the existing thing is the building, its blueprint or its frame.
	[Property]
	public bool SameBuildingDifferentStuffIsAReplace(int ps, int es, int existingKind)
	{
		ThingDef[] stuffs = [Wood, Stone];
		ThingDef wall = Building("Wall", stuffed: true);
		ThingDef existing = (Math.Abs(existingKind) % 3) switch { 0 => wall, 1 => Wrap(wall, "Blueprint_"), _ => Wrap(wall, "Frame_") };
		ThingDef placingStuff = Pick(stuffs, ps), existingStuff = Pick(stuffs, es);
		// placing is always the building def (CanPlaceBlueprintAt passes entDef)
		return StuffReplace(wall, existing, placingStuff, existingStuff, vanilla: false)
			== (placingStuff != existingStuff);
	}

	// Different buildings, or buildings without stuff, are never a stuff replace.
	[Property]
	public bool OnlyStuffedSameBuildingsQualify(bool stuffed, bool sameDef, int ps, int es)
	{
		ThingDef[] stuffs = [Wood, Stone, null];
		ThingDef a = Building("A", stuffed), b = sameDef ? a : Building("B", stuffed);
		bool result = StuffReplace(a, b, Pick(stuffs, ps), Pick(stuffs, es), vanilla: false);
		return !result || (stuffed && sameDef);
	}

	[Fact]
	public void TerrainIsNeverAStuffReplace()
	{
		var floor = new TerrainDef { defName = "WoodFloor" };
		Assert.False(StuffReplace(floor, floor, Wood, Stone, vanilla: false));
	}
}
