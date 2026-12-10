using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Xunit;

namespace Replace_Stuff.Tests;

// Every [HarmonyPatch] class in the mod, checked against the installed game's real code without patching it.
// Guards the bug class that broke this mod on most game updates: a target renamed or turned into a
// forwarder (the *_NewTemp pattern), a renamed parameter, or a transpiler whose IL anchor vanished
// and now silently changes nothing.
public class HarmonyPatchTests
{
	const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

	public static TheoryData<string> PatchClasses()
	{
		var data = new TheoryData<string>();
		foreach (Type t in typeof(Mod).Assembly.GetTypes())
			if (t.GetCustomAttributes<HarmonyPatch>().Any())
				data.Add(t.FullName);
		return data;
	}

	static Type Patch(string name) => typeof(Mod).Assembly.GetType(name, true);

	static List<MethodBase> Targets(Type t)
	{
		if (t.GetMethod("TargetMethod", All) is MethodInfo tm)
			return [(MethodBase)tm.Invoke(null, tm.GetParameters().Length == 0 ? null : [null])];
		if (t.GetMethod("TargetMethods", All) is MethodInfo tms)
			return ((IEnumerable<MethodBase>)tms.Invoke(null, null)).ToList();

		HarmonyMethod hm = HarmonyMethod.Merge(HarmonyMethodExtensions.GetFromType(t));
		return [hm.methodType switch
		{
			MethodType.Getter => AccessTools.PropertyGetter(hm.declaringType, hm.methodName),
			MethodType.Setter => AccessTools.PropertySetter(hm.declaringType, hm.methodName),
			MethodType.Constructor => AccessTools.Constructor(hm.declaringType, hm.argumentTypes),
			_ => AccessTools.Method(hm.declaringType, hm.methodName, hm.argumentTypes),
		}];
	}

	[Fact]
	public void FindsThePatches() => Assert.True(PatchClasses().Count > 50);

	[Theory, MemberData(nameof(PatchClasses))]
	public void TargetExists(string patch)
	{
		Assert.All(Targets(Patch(patch)), m => Assert.NotNull(m));
	}

	// 1.7 keeps the old name as a one-line forwarder to *_NewTemp; patching the forwarder misses direct callers
	// and transpilers on it find nothing (ba950c9, 530d283, ce64690, 85cd916 were all this).
	[Theory, MemberData(nameof(PatchClasses))]
	public void TargetIsNotAnObsoleteForwarder(string patch)
	{
		foreach (MethodBase m in Targets(Patch(patch)))
		{
			Assert.Null(m.GetCustomAttribute<ObsoleteAttribute>());
			Assert.Null(AccessTools.Method(m.DeclaringType, m.Name + "_NewTemp"));
		}
	}

	// Harmony binds prefix/postfix arguments by name; a renamed game parameter throws in PatchAll,
	// which aborts every patch after it.
	[Theory, MemberData(nameof(PatchClasses))]
	public void PrefixAndPostfixArgumentsBind(string patch)
	{
		Type t = Patch(patch);
		foreach (MethodBase target in Targets(t))
		{
			var names = target.GetParameters().Select(p => p.Name).ToHashSet();
			foreach (MethodInfo fix in t.GetMethods(All).Where(IsPrefixPostfixOrFinalizer))
				foreach (ParameterInfo p in fix.GetParameters())
					Assert.True(p.Name.StartsWith("__") || names.Contains(p.Name) || p.GetCustomAttribute<HarmonyArgument>() != null,
						$"{fix.Name}({p.Name}) has no matching parameter in {target.DeclaringType.Name}.{target.Name}({string.Join(", ", names)})");
		}
	}

	// A transpiler that returns the original IL unchanged means its anchor is gone (b871f10, FramesDontBlock on 1.7).
	[Theory, MemberData(nameof(PatchClasses))]
	public void TranspilerChangesTheRealIL(string patch)
	{
		Type t = Patch(patch);
		if (t.GetMethod("Transpiler", All) is not MethodInfo transpiler) return;

		foreach (MethodBase target in Targets(t))
		{
			List<CodeInstruction> original = PatchProcessor.GetOriginalInstructions(target, out ILGenerator gen);
			object[] args = transpiler.GetParameters().Select(p =>
				p.ParameterType == typeof(ILGenerator) ? gen :
				typeof(MethodBase).IsAssignableFrom(p.ParameterType) ? target :
				(object)original.Select(i => i.Clone()).ToList()).ToArray();
			var patched = ((IEnumerable<CodeInstruction>)transpiler.Invoke(null, args)).ToList();

			Assert.False(Text(original).SequenceEqual(Text(patched)),
				$"{t.Name} changed nothing in {target.DeclaringType.Name}.{target.Name}");
		}
	}

	// DesignatorContext.designating is a global read by bridge and blueprint code. A Postfix is skipped when
	// CanDesignateCell throws, leaving it stuck true; only a Finalizer always clears it.
	[Fact]
	public void DesignatingFlagIsClearedByAFinalizer()
	{
		Type t = Patch("Replace_Stuff.DesignatorContext"); // internal
		FieldInfo flag = t.GetField("designating", All);
		Assert.NotNull(t.GetMethod("Finalizer", All));
		Assert.Null(t.GetMethod("Postfix", All));

		t.GetMethod("Prefix", All).Invoke(null, [null]);
		Assert.True((bool)flag.GetValue(null));
		t.GetMethod("Finalizer", All).Invoke(null, null);
		Assert.False((bool)flag.GetValue(null));
	}

	// RefundDeconstruct's flag is set when a new-thing frame completes. If it outlived that completion,
	// the next unrelated refund would deconstruct at 50% and skip minifying.
	[Fact]
	public void NewThingRefundFlagEndsWithTheCompletion()
	{
		Type remember = Patch("Replace_Stuff.NewThing.RememberWasNewThing");
		FieldInfo flag = Patch("Replace_Stuff.NewThing.RefundDeconstruct").GetField("__STATIC_STUPID_WAS_NEW_THING", All);

		flag.SetValue(null, true); // completion started, no Refund ran
		remember.GetMethod("Finalizer", All).Invoke(null, null);
		Assert.False((bool)flag.GetValue(null));
	}

	// Harmony finds these by name or by attribute ([HarmonyPostfix] AddButton in BlueprintOverRockToggle).
	static bool IsPrefixPostfixOrFinalizer(MethodInfo m) =>
		m.Name is "Prefix" or "Postfix" or "Finalizer" ||
		m.IsDefined(typeof(HarmonyPrefix)) || m.IsDefined(typeof(HarmonyPostfix)) || m.IsDefined(typeof(HarmonyFinalizer));

	static IEnumerable<string> Text(List<CodeInstruction> il) => il.Select(i => $"{i.opcode} {i.operand}");
}
