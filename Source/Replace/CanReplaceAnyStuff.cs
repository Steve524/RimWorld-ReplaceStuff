using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Replace_Stuff
{
	//public override AcceptanceReport CanDesignateCell(IntVec3 c)
	[HarmonyPatch(typeof(Designator_Build), "CanDesignateCell")]
	static class DesignatorContext
	{
		public static bool designating;

		public static void Prefix(Designator_Build __instance)
		{
			designating = true;
		}
		// Finalizer, not Postfix: it also runs when CanDesignateCell throws, so the flag never sticks on.
		public static void Finalizer()
		{
			designating = false;
		}
	}


	[HarmonyPatch(typeof(GenConstruct), nameof(GenConstruct.CanReplace))]
	public static class CanReplaceAnyStuff
	{
		// Normal stuff replacement only here.
		// public static bool CanReplace(BuildableDef placing, BuildableDef existing, ThingDef placingStuff = null, ThingDef existingStuff = null)
		public static void Postfix(ref bool __result,  BuildableDef placing, BuildableDef existing, ThingDef placingStuff = null, ThingDef existingStuff = null)
		{
			// Only care to find new cases of true
			if (__result) return;

			if (placing is not ThingDef) return;

			if (!placing.MadeFromStuff) return;

			ThingDef placingDef = placing as ThingDef;
			ThingDef existingDef = existing as ThingDef;
			if (placingDef == null || existingDef == null)
				return;
			BuildableDef placingBuiltDef = placingDef.entityDefToBuild ?? placingDef;
			BuildableDef existingBuiltDef = existingDef.entityDefToBuild ?? existingDef;

			// Whether or not this an existing thing, blueprint or frame,
			// if it's the same builtDef and different stuff, so it can be replaced.
			__result = 
				placingBuiltDef == existingBuiltDef && 
				placingBuiltDef.MadeFromStuff && 
				placingStuff != existingStuff;
		}
	}

	[HarmonyPatch(typeof(GenConstruct), nameof(GenConstruct.CanPlaceBlueprintAt_NewTemp))]
	public static class CanPlaceBlueprintRotDoesntMatter
	{ 
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			//1.7: if (... || thing2.Rotation != rot) continue;  =>  ... || (thing2.Rotation != rot && rotation matters)
			MethodInfo RotationNotEquals = AccessTools.Method(typeof(Rot4), "op_Inequality");
			MethodInfo AndRotMatters = AccessTools.Method(typeof(CanPlaceBlueprintRotDoesntMatter), nameof(AndRotMatters));

			foreach (CodeInstruction i in instructions)
			{
				yield return i;
				if (i.Calls(RotationNotEquals))
				{
					yield return new CodeInstruction(OpCodes.Ldarg_0);//BuildableDef entDef
					yield return new CodeInstruction(OpCodes.Call, AndRotMatters);
				}
			}
		}

		public static bool AndRotMatters(bool notEqual, BuildableDef entDef)
		{
			return notEqual && !PlacingRotationDoesntMatter(entDef);
		}

		public static bool PlacingRotationDoesntMatter(BuildableDef entDef)
		{
			return entDef is ThingDef def &&
				(!def.rotatable ||
				typeof(Building_Door).IsAssignableFrom(def.thingClass));
		}
	}
}