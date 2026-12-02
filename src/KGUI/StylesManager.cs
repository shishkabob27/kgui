using KGUI.Controls;
using System.Drawing;
using System.Text.Json;

namespace KGUI
{
	public class StylesManager
	{
		public static StylesManager Instance
		{
			get => _instance ??= new StylesManager();
			private set => _instance = value;
		}

		private static StylesManager? _instance;

		public JsonSerializerOptions serializerOptions = new()
		{
			AllowTrailingCommas = true,
			ReadCommentHandling = JsonCommentHandling.Skip,
		};

		public Dictionary<string, string> colors = [];

		public Dictionary<string, object> settings = [];

		public Dictionary<string, Font> fonts = [];

		public Dictionary<string, Appearance> appearances = [];

		public WindowChrome chrome = new();

		public StylesManager()
		{
			LoadDefaultStyles();
		}

		public void LoadDefaultStyles()
		{
			using Stream stream = Assets.GetEmbeddedResourceStream("KGUI.assets.default_styles.json") ?? throw new Exception("StylesManager: default styles file not found!");
			LoadStylesStream(stream, true);
		}

		public void LoadStylesFile(string stylesPath, bool overrideStyles = false)
		{
			if (!File.Exists(stylesPath))
			{
				Console.WriteLine("StylesManager: styles file not found at \"" + stylesPath + "\"!");
				return;
			}
			string stylesContent = File.ReadAllText(stylesPath);
			LoadStylesContent(stylesContent, overrideStyles);
		}

		public void LoadStylesStream(Stream stylesStream, bool overrideStyles = false)
		{
			using StreamReader reader = new StreamReader(stylesStream);
			LoadStylesContent(reader.ReadToEnd(), overrideStyles);
		}

		public void LoadStylesContent(string stylesContent, bool overrideStyles = false)
		{
			Dictionary<string, object>? styles = null;
			try
			{
				styles = JsonSerializer.Deserialize<Dictionary<string, object>>(stylesContent, serializerOptions);
			}
			catch (Exception ex)
			{
				Console.WriteLine("StylesManager: error parsing styles: " + ex.Message);
				return;
			}

			if (styles == null)
			{
				Console.WriteLine("StylesManager: styles is invalid!");
				return;
			}

			ParseSection("settings", () => ParseSettings(styles, overrideStyles));
			ParseSection("colors", () => ParseColors(styles, overrideStyles));
			ParseSection("fonts", () => ParseFonts(styles, overrideStyles));
			ParseSection("appearances", () => ParseAppearances(styles, overrideStyles));
			ParseSection("window", () => ParseWindowChrome(styles, overrideStyles));
		}

		static void ParseSection(string section, Action parse)
		{
			try
			{
				parse();
			}
			catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException)
			{
				Console.WriteLine($"StylesManager: error in \"{section}\", rest of that section skipped: {ex.Message}");
			}
		}

		void ParseSettings(Dictionary<string, object> styles, bool overrideStyles)
		{
			if (styles.TryGetValue("settings", out object? settingsObject))
			{
				if (settingsObject == null)
				{
					Console.WriteLine("StylesManager: settings object is null!");
					return;
				}
				if (settingsObject is not JsonElement jsonElement)
				{
					Console.WriteLine("StylesManager: settings object is not a JSON object!");
					return;
				}
				Dictionary<string, object>? settingsDict = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonElement.GetRawText(), serializerOptions);
				if (settingsDict == null)
				{
					Console.WriteLine("StylesManager: settings dictionary is null!");
					return;
				}

				if (overrideStyles)
					settings.Clear();

				foreach (KeyValuePair<string, object> setting in settingsDict)
				{
					JsonValueKind kind = setting.Value is JsonElement element ? element.ValueKind : JsonValueKind.Null;
					switch (kind)
					{
						case JsonValueKind.True:
							settings[setting.Key] = true;
							break;
						case JsonValueKind.False:
							settings[setting.Key] = false;
							break;
						default:
							Console.WriteLine("StylesManager: setting \"" + setting.Key + "\" is not a valid type! (type: " + kind + ")");
							break;
					}
				}
			}
		}

		void ParseColors(Dictionary<string, object> styles, bool overrideStyles)
		{
			if (styles.TryGetValue("colors", out object? colorsObject))
			{
				if (colorsObject == null)
				{
					Console.WriteLine("StylesManager: colors object is null!");
					return;
				}
				if (colorsObject is not JsonElement jsonElement)
				{
					Console.WriteLine("StylesManager: colors object is not a JSON object!");
					return;
				}

				var colorsDict = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonElement.GetRawText(), serializerOptions);
				if (colorsDict == null)
				{
					Console.WriteLine("StylesManager: colors dictionary is null!");
					return;
				}

				if (overrideStyles)
					colors.Clear();
				InvalidateColorCache();

				foreach (var color in colorsDict)
				{
					colors[color.Key] = color.Value ?? "0 200 0 255";
				}
			}
		}

		void ParseFonts(Dictionary<string, object> styles, bool overrideStyles)
		{
			if (styles.TryGetValue("fonts", out object? fontsObject))
			{
				if (overrideStyles)
					fonts.Clear();

				if (fontsObject == null)
				{
					Console.WriteLine("StylesManager: fonts object is null!");
					return;
				}
				if (fontsObject is not JsonElement jsonElement)
				{
					Console.WriteLine("StylesManager: fonts object is not a JSON object!");
					return;
				}
				var fontsDict = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonElement.GetRawText(), serializerOptions);
				if (fontsDict == null)
				{
					Console.WriteLine("StylesManager: fonts dictionary is null!");
					return;
				}

				foreach (var font in fontsDict)
				{
					if (font.Value is not JsonElement fontElement)
					{
						Console.WriteLine("StylesManager: font \"" + font.Key + "\" is not a JSON object!");
						continue;
					}

					if (fontElement.ValueKind != JsonValueKind.Object
						|| !fontElement.TryGetProperty("path", out JsonElement pathElement) || pathElement.ValueKind != JsonValueKind.String
						|| !fontElement.TryGetProperty("size", out JsonElement sizeElement) || !sizeElement.TryGetInt32(out int size))
					{
						Console.WriteLine("StylesManager: font \"" + font.Key + "\" needs a string \"path\" and a whole-number \"size\"!");
						continue;
					}

					fonts[font.Key] = new Font
					{
						path = pathElement.GetString()!,
						size = size,
						bold = ReadOptionalString(fontElement, "bold"),
						italic = ReadOptionalString(fontElement, "italic"),
						boldItalic = ReadOptionalString(fontElement, "boldItalic"),
						antialias = !fontElement.TryGetProperty("antialias", out JsonElement antialiasElement) || antialiasElement.ValueKind != JsonValueKind.False,
					};
				}
			}
		}

		void ParseAppearances(Dictionary<string, object> styles, bool overrideStyles)
		{
			if (styles.TryGetValue("appearances", out object? appearancesObject))
			{

				if (appearancesObject == null)
				{
					Console.WriteLine("StylesManager: appearances object is null!");
					return;
				}
				if (appearancesObject is not JsonElement jsonElement)
				{
					Console.WriteLine("StylesManager: appearances object is not a JSON object!");
					return;
				}
				var appearancesDict = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonElement.GetRawText(), serializerOptions);
				if (appearancesDict == null)
				{
					Console.WriteLine("StylesManager: appearances dictionary is null!");
					return;
				}

				if (overrideStyles)
					appearances.Clear();

				foreach (var appearance in appearancesDict)
				{
					if (appearance.Value is not JsonElement appearanceElement)
					{
						Console.WriteLine("StylesManager: appearance \"" + appearance.Key + "\" is not a JSON object!");
						continue;
					}

					Appearance? parsedAppearance = ParseAppearance(appearanceElement);
					if (parsedAppearance == null)
					{
						Console.WriteLine("StylesManager: appearance \"" + appearance.Key + "\" needs a \"render\" object!");
						continue;
					}

					//if the appearance already exists, update the states
					if (appearances.TryGetValue(appearance.Key, out Appearance existingAppearance))
					{
						foreach (var state in parsedAppearance.Value.states)
						{
							existingAppearance.states[state.Key] = state.Value;
						}
					}
					else
					{
						appearances[appearance.Key] = parsedAppearance.Value;
					}
				}
			}
		}

		void ParseWindowChrome(Dictionary<string, object> styles, bool overrideStyles)
		{
			if (!styles.TryGetValue("window", out object? windowObject)) return;

			if (windowObject is not JsonElement windowElement || windowElement.ValueKind != JsonValueKind.Object)
			{
				Console.WriteLine("StylesManager: window object is not a JSON object!");
				return;
			}

			if (overrideStyles)
				chrome = new WindowChrome();

			if (windowElement.TryGetProperty("content", out JsonElement contentElement))
			{
				chrome.Content = new WindowChrome.Insets
				{
					Left = ReadInt(contentElement, "left", chrome.Content.Left),
					Top = ReadInt(contentElement, "top", chrome.Content.Top),
					Right = ReadInt(contentElement, "right", chrome.Content.Right),
					Bottom = ReadInt(contentElement, "bottom", chrome.Content.Bottom)
				};
			}

			if (windowElement.TryGetProperty("frame", out JsonElement frameElement))
				chrome.Frame = ReadSteps(frameElement);

			if (windowElement.TryGetProperty("title", out JsonElement titleElement))
			{
				chrome.Title = new WindowChrome.TitleStyle
				{
					X = ReadExpression(titleElement, "x", chrome.Title.X),
					Y = ReadExpression(titleElement, "y", chrome.Title.Y),
					Height = ReadExpression(titleElement, "height", chrome.Title.Height),
					Font = ReadString(titleElement, "font", chrome.Title.Font),
					Color = ReadString(titleElement, "color", chrome.Title.Color)
				};
			}

			if (windowElement.TryGetProperty("drag", out JsonElement dragElement))
			{
				chrome.Drag = new WindowChrome.RectStyle
				{
					X = ReadExpression(dragElement, "x", chrome.Drag.X),
					Y = ReadExpression(dragElement, "y", chrome.Drag.Y),
					Width = ReadExpression(dragElement, "width", chrome.Drag.Width),
					Height = ReadExpression(dragElement, "height", chrome.Drag.Height)
				};
			}

			if (windowElement.TryGetProperty("resize", out JsonElement resizeElement))
			{
				chrome.ResizeEdge = ReadInt(resizeElement, "edge", chrome.ResizeEdge);
				chrome.ResizeCorner = ReadInt(resizeElement, "corner", chrome.ResizeCorner);
			}

			if (windowElement.TryGetProperty("buttons", out JsonElement buttonsElement))
				chrome.ButtonGroup = ParseButtonGroup(buttonsElement);
		}

		WindowChrome.ButtonGroupStyle ParseButtonGroup(JsonElement buttonsElement)
		{
			WindowChrome.ButtonGroupStyle group = new();

			if (buttonsElement.ValueKind != JsonValueKind.Object)
			{
				Console.WriteLine("StylesManager: window buttons object is not a JSON object!");
				return group;
			}

			group.AlignRight = !string.Equals(ReadString(buttonsElement, "align", "right"), "left", StringComparison.OrdinalIgnoreCase);
			group.X = ReadExpression(buttonsElement, "x", group.X);
			group.Y = ReadExpression(buttonsElement, "y", group.Y);
			group.Gap = ReadInt(buttonsElement, "gap", group.Gap);

			if (buttonsElement.TryGetProperty("order", out JsonElement orderElement) && orderElement.ValueKind == JsonValueKind.Array)
			{
				group.Order = [];
				foreach (JsonElement entry in orderElement.EnumerateArray())
				{
					if (!Enum.TryParse(entry.GetString(), true, out CaptionButton button))
					{
						Console.WriteLine("StylesManager: \"" + entry.GetString() + "\" is not a window button!");
						continue;
					}
					group.Order.Add(button);
				}
			}

			foreach (JsonProperty property in buttonsElement.EnumerateObject())
			{
				if (!Enum.TryParse(property.Name, true, out CaptionButton button)) continue;

				group.Buttons[button] = new WindowChrome.CaptionButtonStyle
				{
					Width = ReadExpression(property.Value, "width", "16"),
					Height = ReadExpression(property.Value, "height", "16"),
					Normal = property.Value.TryGetProperty("normal", out JsonElement normal) ? ReadSteps(normal) : [],
					Hover = property.Value.TryGetProperty("hover", out JsonElement hover) ? ReadSteps(hover) : []
				};
			}

			return group;
		}

		static int ReadInt(JsonElement element, string propertyName, int fallback)
		{
			if (!element.TryGetProperty(propertyName, out JsonElement value)) return fallback;
			if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)) return number;
			if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out int parsed)) return parsed;
			return fallback;
		}

		static string ReadString(JsonElement element, string propertyName, string fallback)
		{
			if (!element.TryGetProperty(propertyName, out JsonElement value)) return fallback;
			return value.GetString() ?? fallback;
		}

		static string ReadExpression(JsonElement element, string propertyName, string fallback)
		{
			if (!element.TryGetProperty(propertyName, out JsonElement value)) return fallback;
			if (value.ValueKind == JsonValueKind.Number) return value.GetRawText();
			return value.GetString() ?? fallback;
		}

		static List<string> ReadSteps(JsonElement element)
		{
			List<string> steps = [];
			if (element.ValueKind != JsonValueKind.Array) return steps;
			foreach (JsonElement step in element.EnumerateArray())
				steps.Add(step.GetString() ?? "");
			return steps;
		}

		public static Appearance? ParseAppearance(JsonElement appearanceElement)
		{
			if (appearanceElement.ValueKind != JsonValueKind.Object
				|| !appearanceElement.TryGetProperty("render", out JsonElement renderElement)
				|| renderElement.ValueKind != JsonValueKind.Object)
				return null;

			Appearance appearance = new()
			{
				states = []
			};

			foreach (var state in renderElement.EnumerateObject())
			{
				appearance.states[state.Name] = ParseAppearanceRenderState(state.Name, state.Value);
			}
			return appearance;
		}

		public static AppearanceRenderState ParseAppearanceRenderState(string stateName, JsonElement stateElement)
		{
			if (stateElement.ValueKind == JsonValueKind.String)
			{
				return new AppearanceRenderState { referenceState = stateElement.GetString() ?? "" };
			}
			else if (stateElement.ValueKind != JsonValueKind.Array)
			{
				Console.WriteLine("StylesManager: appearance render state \"" + stateName + "\" is not a valid type! (type: " + stateElement.ValueKind + ")");
				return new AppearanceRenderState { steps = [] };
			}

			List<string> steps = [];
			foreach (var step in stateElement.EnumerateArray())
			{
				steps.Add(step.GetString() ?? "");
			}

			return new AppearanceRenderState { steps = steps };
		}

		readonly System.Collections.Concurrent.ConcurrentDictionary<string, Color> colorCache = new();

		public void InvalidateColorCache() => colorCache.Clear();

		public Color GetColor(string colorName)
		{
			return colorCache.GetOrAdd(colorName, ParseColor);
		}

		// Uses the first name the styles define, so a theme can leave optional colors out.
		public Color GetColor(string colorName, params string[] fallbacks)
		{
			if (colors.ContainsKey(colorName)) return GetColor(colorName);
			foreach (string fallback in fallbacks)
			{
				if (colors.ContainsKey(fallback)) return GetColor(fallback);
			}
			return GetColor(fallbacks.Length > 0 ? fallbacks[^1] : colorName);
		}

		// for colors that cant be parsed
		static readonly Color InvalidColor = Color.Magenta;

		Color ParseColor(string colorName)
		{
			string value = colorName.Trim();
			if (value.Length == 0) return Color.FromArgb(0, 0, 0);

			for (int depth = 0; depth < MaxReferenceDepth; depth++)
			{
				if (colors.TryGetValue(value, out string? referenced))
				{
					value = referenced.Trim();
					continue;
				}

				if (TryParseColorLiteral(value, out Color color)) return color;
				Console.WriteLine($"StylesManager: color \"{value}\" is not a known color name or a valid color!");
				return InvalidColor;
			}

			Console.WriteLine($"StylesManager: color \"{colorName}\" references form a loop!");
			return InvalidColor;
		}

		static bool TryParseColorLiteral(string value, out Color color)
		{
			color = default;
			byte[] channels;

			string hex = value.StartsWith('#') ? value[1..] : value;
			if (hex.Length == 3 && value.StartsWith('#')) hex = string.Concat(hex.Select(c => new string(c, 2))); // #RGB -> #RRGGBB

			if ((hex.Length == 6 || hex.Length == 8) && hex.All(Uri.IsHexDigit))
			{
				channels = new byte[hex.Length / 2];
				for (int i = 0; i < channels.Length; i++)
					channels[i] = byte.Parse(hex.AsSpan(i * 2, 2), System.Globalization.NumberStyles.HexNumber);
				// AARRGGBB puts alpha first; move it last to match "R G B A"
				if (channels.Length == 4) channels = [channels[1], channels[2], channels[3], channels[0]];
			}
			else
			{
				string[] parts = value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length != 3 && parts.Length != 4) return false;
				channels = new byte[parts.Length];
				for (int i = 0; i < parts.Length; i++)
				{
					if (!byte.TryParse(parts[i], System.Globalization.CultureInfo.InvariantCulture, out channels[i])) return false;
				}
			}

			color = Color.FromArgb(channels.Length == 4 ? channels[3] : 255, channels[0], channels[1], channels[2]);
			return true;
		}

		public bool GetSetting(string settingName)
		{
			if (settings.TryGetValue(settingName, out object? value))
			{
				if (value is bool boolValue)
				{
					return boolValue;
				}
				return false;
			}
			return false;
		}

		const int MaxReferenceDepth = 16;

		public AppearanceRenderState? GetAppearanceRenderState(string controlName, string stateName)
		{
			if (!appearances.TryGetValue(controlName, out Appearance appearance)) return null;

			for (int depth = 0; depth < MaxReferenceDepth; depth++)
			{
				if (!appearance.states.TryGetValue(stateName, out AppearanceRenderState renderState)) return null;
				if (renderState.referenceState == null) return renderState;
				stateName = renderState.referenceState;
			}

			Console.WriteLine($"StylesManager: appearance \"{controlName}\" state \"{stateName}\" references form a loop!");
			return null;
		}

		static string? ReadOptionalString(JsonElement element, string name)
		{
			return element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
		}

		public Font? GetFont(string fontName)
		{
			if (fonts.TryGetValue(fontName, out Font font))
			{
				return font;
			}
			return null;
		}

		/// <summary>
		/// Resolves a font name that may carry a style suffix ("Default:bold", "Default:italic", "Default:bolditalic")
		/// to the file to load. When the font has no file for that style, the style comes back in syntheticStyle
		/// so the renderer can fake it.
		/// </summary>
		public FontFace? GetFontFace(string fontName)
		{
			string baseName = fontName;
			TextStyle style = TextStyle.Regular;
			int colon = fontName.LastIndexOf(':');
			if (colon >= 0)
			{
				baseName = fontName[..colon];
				style = fontName[(colon + 1)..].ToLowerInvariant() switch
				{
					"bold" => TextStyle.Bold,
					"italic" => TextStyle.Italic,
					"bolditalic" => TextStyle.Bold | TextStyle.Italic,
					_ => TextStyle.Regular
				};
			}

			if (!fonts.TryGetValue(baseName, out Font font)) return null;

			string? variant = style switch
			{
				TextStyle.Bold => font.bold,
				TextStyle.Italic => font.italic,
				TextStyle.Bold | TextStyle.Italic => font.boldItalic,
				_ => null
			};
			if (variant != null) return new FontFace(variant, font.size, TextStyle.Regular, font.antialias);
			return new FontFace(font.path, font.size, style, font.antialias);
		}

		/// <summary>The font name to pass to DrawText/MeasureText* for a style of a font from the styles.</summary>
		public static string StyledFontName(string fontName, TextStyle style) => style switch
		{
			TextStyle.Bold => fontName + ":bold",
			TextStyle.Italic => fontName + ":italic",
			TextStyle.Bold | TextStyle.Italic => fontName + ":bolditalic",
			_ => fontName
		};

		public readonly record struct FontFace(string Path, int Size, TextStyle SyntheticStyle, bool Antialias);

		public struct Font
		{
			public string path;
			public int size;
			public string? bold;
			public string? italic;
			public string? boldItalic;
			public bool antialias;
		}

		public struct Appearance
		{
			public Dictionary<string, AppearanceRenderState> states;
		}

		public struct AppearanceRenderState
		{
			public List<string>? steps;
			public string? referenceState;
		}
	}
}