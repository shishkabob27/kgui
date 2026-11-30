using System.Xml;

namespace KGUI
{
	/// <summary>XmlDocument whose elements and attributes remember their line and column, for LayoutException.</summary>
	internal class LineInfoXmlDocument : XmlDocument
	{
		IXmlLineInfo? lineInfo;

		public override void Load(XmlReader reader)
		{
			lineInfo = reader as IXmlLineInfo;
			base.Load(reader);
		}

		public override XmlElement CreateElement(string? prefix, string localName, string? namespaceURI)
		{
			var element = new LineInfoElement(prefix ?? "", localName, namespaceURI ?? "", this);
			element.Capture(lineInfo);
			return element;
		}

		public override XmlAttribute CreateAttribute(string? prefix, string localName, string? namespaceURI)
		{
			var attribute = new LineInfoAttribute(prefix ?? "", localName, namespaceURI ?? "", this);
			attribute.Capture(lineInfo);
			return attribute;
		}

		sealed class LineInfoElement(string prefix, string localName, string ns, XmlDocument doc) : XmlElement(prefix, localName, ns, doc), IXmlLineInfo
		{
			int line, column;
			public void Capture(IXmlLineInfo? info) { if (info != null && info.HasLineInfo()) { line = info.LineNumber; column = info.LinePosition; } }
			public bool HasLineInfo() => line > 0;
			public int LineNumber => line;
			public int LinePosition => column;
		}

		sealed class LineInfoAttribute(string prefix, string localName, string ns, XmlDocument doc) : XmlAttribute(prefix, localName, ns, doc), IXmlLineInfo
		{
			int line, column;
			public void Capture(IXmlLineInfo? info) { if (info != null && info.HasLineInfo()) { line = info.LineNumber; column = info.LinePosition; } }
			public bool HasLineInfo() => line > 0;
			public int LineNumber => line;
			public int LinePosition => column;
		}
	}
}
