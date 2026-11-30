namespace KGUI
{
	public static class Assets
	{
		static readonly string basePath = AppContext.BaseDirectory;

		public static string GetAssetPath(string assetName)
		{
			if (assetName.StartsWith("assembly:")) return assetName;
			return System.IO.Path.Combine(basePath, assetName);
		}

		public static Stream? GetAssetStream(string assetName)
		{
			if (File.Exists(assetName))
			{
				return new FileStream(assetName, FileMode.Open, FileAccess.Read);
			}
			else if (assetName.StartsWith("assembly:"))
			{
				return GetEmbeddedResourceStream(assetName.Substring(assetName.IndexOf(':') + 1));
			}

			return null;
		}

		public static Stream? GetEmbeddedResourceStream(string resourceName)
		{
			foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				var stream = assembly.GetManifestResourceStream(resourceName);
				if (stream != null)
				{
					return stream;
				}
			}
			return null;
		}
	}
}