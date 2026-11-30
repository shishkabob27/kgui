using System.Xml;

namespace KGUI
{
	public class LayoutException : Exception
	{
		public LayoutException(string message, Exception? inner = null) : base(message, inner) { }

		public static LayoutException At(XmlNode node, string message, Exception? inner = null)
		{
			string location = "";
			string? baseUri = node.OwnerDocument?.BaseURI;
			if (!string.IsNullOrEmpty(baseUri))
			{
				location = Uri.TryCreate(baseUri, UriKind.Absolute, out Uri? uri) && uri.IsFile ? uri.LocalPath : baseUri;
			}

			IXmlLineInfo? lineInfo = node as IXmlLineInfo;
			if ((lineInfo == null || !lineInfo.HasLineInfo()) && node is XmlAttribute attribute)
				lineInfo = attribute.OwnerElement as IXmlLineInfo;
			if (lineInfo != null && lineInfo.HasLineInfo())
				location += $"({lineInfo.LineNumber},{lineInfo.LinePosition})";

			return new LayoutException(location == "" ? message : location + ": " + message, inner);
		}
	}
}
