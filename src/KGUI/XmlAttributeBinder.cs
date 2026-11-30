using System.Globalization;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace KGUI
{
	internal static class XmlAttributeBinder
	{
		const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		static string NameOf(MemberInfo member, XmlAttributeAttribute xmlAttribute)
		{
			return string.IsNullOrWhiteSpace(xmlAttribute.AttributeName) ? member.Name : xmlAttribute.AttributeName;
		}

		static IEnumerable<(MemberInfo member, string name, Type type)> Members(Type type)
		{
			foreach (FieldInfo field in type.GetFields(Flags))
			{
				XmlAttributeAttribute? xmlAttribute = field.GetCustomAttribute<XmlAttributeAttribute>();
				if (xmlAttribute != null) yield return (field, NameOf(field, xmlAttribute), field.FieldType);
			}
			foreach (PropertyInfo property in type.GetProperties(Flags))
			{
				XmlAttributeAttribute? xmlAttribute = property.GetCustomAttribute<XmlAttributeAttribute>();
				if (xmlAttribute != null && property.CanWrite) yield return (property, NameOf(property, xmlAttribute), property.PropertyType);
			}
		}

		public static void Bind(object target, XmlAttribute attribute)
		{
			Type targetType = target.GetType();
			foreach (var (member, name, memberType) in Members(targetType))
			{
				if (!string.Equals(name, attribute.Name, StringComparison.OrdinalIgnoreCase)) continue;

				object value;
				try
				{
					value = Convert(attribute.Value, memberType);
				}
				catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
				{
					throw LayoutException.At(attribute, $"'{targetType.Name}' attribute '{attribute.Name}' expects {Describe(memberType)}, got \"{attribute.Value}\"", ex);
				}

				if (member is FieldInfo field) field.SetValue(target, value);
				else ((PropertyInfo)member).SetValue(target, value);
				return;
			}

			Console.WriteLine("Warning: " + LayoutException.At(attribute, $"'{targetType.Name}' has no attribute '{attribute.Name}', ignoring it.").Message);
		}

		static object Convert(string text, Type targetType)
		{
			Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
			if (underlying.IsEnum)
			{
				if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int enumInt))
					return Enum.ToObject(underlying, enumInt);
				return Enum.Parse(underlying, text, true);
			}
			return System.Convert.ChangeType(text, underlying, CultureInfo.InvariantCulture);
		}

		static string Describe(Type type)
		{
			Type underlying = Nullable.GetUnderlyingType(type) ?? type;
			return underlying.IsEnum ? "one of " + string.Join("/", Enum.GetNames(underlying)) : underlying.Name;
		}
	}
}
