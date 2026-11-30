using System.Reflection;
using KGUI.Controls;

namespace KGUI
{
	/// <summary>
	/// Maps XML tag names to control types. Every public, non-abstract UIControl subclass with a public
	/// parameterless constructor in any loaded assembly that references KGUI is found automatically,
	/// so &lt;HealthBar/&gt; just works. Register() is only needed to use a different tag name or to
	/// pick one type when two assemblies define the same class name.
	/// </summary>
	public static class ControlRegistry
	{
		static readonly Dictionary<string, Type> explicitTypes = new(StringComparer.Ordinal);
		static readonly Dictionary<string, List<Type>> discovered = new(StringComparer.Ordinal);
		static readonly HashSet<Assembly> scanned = [];
		static readonly object gate = new();

		/// <summary>Optional. Registers the control under its class name and wins over discovery.</summary>
		public static void Register<T>() where T : UIControl, new() => Register(typeof(T).Name, typeof(T));

		/// <summary>Optional. Registers a control under a custom tag name and wins over discovery.</summary>
		public static void Register(string tagName, Type type)
		{
			if (!IsUsable(type))
				throw new ArgumentException($"{type.Name} must be a public, non-abstract UIControl with a public parameterless constructor", nameof(type));

			lock (gate)
			{
				explicitTypes[tagName] = type;
			}
		}

		/// <summary>Throws InvalidOperationException when two discovered controls share the tag name.</summary>
		public static bool TryGetType(string tagName, out Type? type)
		{
			lock (gate)
			{
				if (explicitTypes.TryGetValue(tagName, out type)) return true;

				// Assemblies can load later (plugins, lazy references), so look again on a miss.
				if (!TryFind(tagName, out type)) ScanNewAssemblies();
				return TryFind(tagName, out type);
			}
		}

		public static IReadOnlyList<string> Names
		{
			get
			{
				lock (gate)
				{
					ScanNewAssemblies();
					return [.. explicitTypes.Keys.Concat(discovered.Keys).Distinct().Order()];
				}
			}
		}

		static bool TryFind(string tagName, out Type? type)
		{
			type = null;
			if (!discovered.TryGetValue(tagName, out List<Type>? candidates)) return false;
			if (candidates.Count > 1)
				throw new InvalidOperationException($"More than one control is named '{tagName}': {string.Join(", ", candidates.Select(t => t.FullName))}. Call ControlRegistry.Register to choose one");
			type = candidates[0];
			return true;
		}

		static bool IsUsable(Type type)
		{
			return type.IsPublic && !type.IsAbstract && typeof(UIControl).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null;
		}

		static void ScanNewAssemblies()
		{
			Assembly kgui = typeof(UIControl).Assembly;
			string kguiName = kgui.GetName().Name!;

			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				if (assembly.IsDynamic || scanned.Contains(assembly)) continue;
				// Only KGUI itself and assemblies that reference it can contain controls; skips the framework.
				if (assembly != kgui && !assembly.GetReferencedAssemblies().Any(r => r.Name == kguiName)) continue;
				scanned.Add(assembly);

				Type?[] types;
				try { types = assembly.GetTypes(); }
				catch (ReflectionTypeLoadException ex) { types = ex.Types; }

				foreach (Type? type in types)
				{
					if (type == null || !IsUsable(type)) continue;
					if (!discovered.TryGetValue(type.Name, out List<Type>? list)) discovered[type.Name] = list = [];
					list.Add(type);
				}
			}
		}
	}
}
