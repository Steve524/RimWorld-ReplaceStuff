using HarmonyLib;
using RimWorld;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Verse;

namespace Replace_Stuff.Utilities
{
	public static class RemoveThingFromStatWorkerCache
	{
		// StatWorker caches are private; the publicizer gives direct access.
		public static void RemoveFromStatWorkerCaches(this Thing thing)
		{
			foreach (StatDef statDef in DefDatabase<StatDef>.AllDefsListForReading)
			{
				var worker = statDef.workerInt;
				if (worker != null)
				{
					worker.temporaryStatCache?.Remove(thing);
					worker.immutableStatCache?.TryRemove(thing, out _);
				}
			}
		}
	}
}
