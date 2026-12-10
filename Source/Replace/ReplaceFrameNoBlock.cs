using HarmonyLib;
using RimWorld;
using Verse;

namespace Replace_Stuff
{
	[HarmonyPatch(typeof(GenConstruct), "BlocksConstruction")]
	class ReplaceFrameNoBlock
	{
		//public static bool BlocksConstruction(Thing constructible, Thing t)
		public static void Postfix(Thing constructible, Thing t, ref bool __result)
		{
			if (!__result) return;

			if (constructible is ReplaceFrame frame) __result = false;
		}
	}
}
