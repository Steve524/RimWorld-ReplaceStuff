using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace Replace_Stuff.Tests;

[AttributeUsage(AttributeTargets.Assembly)]
public sealed class GameDirAttribute(string path) : Attribute
{
	public string Path { get; } = path;
}

// Game and Harmony DLLs are not copied next to the tests; resolve them from the install.
static class GameAssemblies
{
	public static readonly string GameDir =
		typeof(GameAssemblies).Assembly.GetCustomAttribute<GameDirAttribute>().Path;

	[ModuleInitializer]
	internal static void Init()
	{
		string[] dirs = [GameDir, Path.Combine(GameDir, @"Mods\Harmony\1.7\Assemblies")];
		AssemblyLoadContext.Default.Resolving += (ctx, name) =>
		{
			foreach (string dir in dirs)
			{
				string p = Path.Combine(dir, name.Name + ".dll");
				if (File.Exists(p)) return ctx.LoadFromAssemblyPath(p);
			}
			return null;
		};
	}
}
