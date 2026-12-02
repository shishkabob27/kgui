using System.Drawing;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public partial class RichText : UIControl
	{
		[XmlAttribute("font")]
		public string Font = "Default";

		[XmlAttribute("textColor")]
		public string TextColor = "Text";

		[XmlAttribute("linkColor")]
		public string LinkColor = "Link";

		[XmlAttribute("linkHoverColor")]
		public string LinkHoverColor = "LinkHover";

		// When false, lines only break at [br] and newlines.
		[XmlAttribute("wrap")]
		public bool Wrap = true;

		// Opens http, https and mailto links in the system's default app after OnLinkClicked runs.
		[XmlAttribute("openWebLinks")]
		public bool OpenWebLinks = true;

		public Action<string>? OnLinkClicked;

		/// <summary>Height of the laid-out text as of the last draw, for sizing the control to its content.</summary>
		public int ContentHeight { get; private set; }

		readonly record struct Fragment(int Run, string Text, int X, int Y, int Width, int Height, string FontName);

		List<TextRun> _runs = [];
		int[] _linkGroups = []; // per run: index shared by adjacent runs of the same link, -1 when not a link
		List<Fragment> _fragments = [];

		string? _parsedText;
		(int width, string font, bool wrap, int lineHeight)? _layoutKey;

		int _hoverGroup = -1;
		int _pressedGroup = -1;

		[GeneratedRegex(@"\S+\s*|\s+")]
		private static partial Regex TokenRegex();

		public RichText()
		{
			OnMouseDown += button => { if (button == 1) _pressedGroup = _hoverGroup; };
			OnMouseUp += button =>
			{
				if (button != 1) return;
				int pressed = _pressedGroup;
				_pressedGroup = -1;
				if (pressed < 0 || pressed != _hoverGroup || !MouseOver || !Enabled) return;
				int run = Array.IndexOf(_linkGroups, pressed);
				if (run < 0) return;
				string target = _runs[run].Link!;
				OnLinkClicked?.Invoke(target);
				if (OpenWebLinks) OpenInBrowser(target);
			};
		}

		static void OpenInBrowser(string target)
		{
			// Only web and mail links
			if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? uri)) return;
			if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeMailto) return;
			try
			{
				System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
			}
			catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
			{
				Console.WriteLine($"RichText: could not open {uri}: {ex.Message}");
			}
		}

		public override void Update()
		{
			base.Update();

			_hoverGroup = -1;
			if (!MouseOver || !Enabled) return;
			int mx = GetRelativeMouseX();
			int my = GetRelativeMouseY();
			foreach (Fragment fragment in _fragments)
			{
				if (_linkGroups[fragment.Run] < 0) continue;
				if (mx >= fragment.X && mx < fragment.X + fragment.Width && my >= fragment.Y && my < fragment.Y + fragment.Height)
				{
					_hoverGroup = _linkGroups[fragment.Run];
					break;
				}
			}
		}

		public override void Draw()
		{
			base.Draw();
			EnsureLayout();

			foreach (Fragment fragment in _fragments)
			{
				TextRun run = _runs[fragment.Run];
				int group = _linkGroups[fragment.Run];
				Color color = ColorFor(run, group);

				DrawText(fragment.FontName, fragment.Text, fragment.X, fragment.Y, color);
				if (run.Underline || group >= 0)
				{
					// Draw underline ourselves
					int underlineY = fragment.Y + fragment.Height * 4 / 5;
					int width = MeasureTextWidth(fragment.FontName, fragment.Text.TrimEnd());
					if (width > 0) DrawLine(fragment.X, underlineY, fragment.X + width - 1, underlineY, color);
				}
			}
		}

		Color ColorFor(TextRun run, int group)
		{
			StylesManager styles = StylesManager.Instance;
			if (!Enabled) return styles.GetColor("TextDisabled");
			if (group >= 0) return group == _hoverGroup ? styles.GetColor(LinkHoverColor, "#A6CCF5") : styles.GetColor(LinkColor, "#7AAEE8");
			if (run.Color != null) return GetColor(run.Color);
			return styles.GetColor(TextColor, "204 204 204");
		}

		void EnsureLayout()
		{
			if (_parsedText != Text)
			{
				_parsedText = Text;
				_runs = RichTextMarkup.Parse(Text);
				_linkGroups = new int[_runs.Count];
				int group = -1;
				for (int i = 0; i < _runs.Count; i++)
				{
					string? link = _runs[i].Link;
					if (link == null) _linkGroups[i] = -1;
					else _linkGroups[i] = i > 0 && _runs[i - 1].Link == link && _linkGroups[i - 1] >= 0 ? group : ++group;
				}
				_layoutKey = null;
			}

			// The line height is part of the key so a styles reload with a new font size lays out again.
			int lineHeight = MeasureTextHeight(Font, "Ag");
			var key = (Width, Font, Wrap, lineHeight);
			if (_layoutKey == key) return;
			_layoutKey = key;
			Layout(lineHeight);
		}

		void Layout(int baseLineHeight)
		{
			_fragments = [];
			List<Fragment> line = [];
			int x = 0, y = 0;

			void EndLine()
			{
				int height = baseLineHeight;
				foreach (Fragment f in line) height = Math.Max(height, f.Height);
				foreach (Fragment f in line) _fragments.Add(f with { Y = y });
				line.Clear();
				x = 0;
				y += height;
			}

			for (int runIndex = 0; runIndex < _runs.Count; runIndex++)
			{
				TextRun run = _runs[runIndex];
				string fontName = StylesManager.StyledFontName(Font, run.Style);
				int height = MeasureTextHeight(fontName, "Ag");

				string[] paragraphs = run.Text.Replace("\r\n", "\n").Split('\n');
				for (int p = 0; p < paragraphs.Length; p++)
				{
					if (p > 0) EndLine();

					foreach (Match token in TokenRegex().Matches(paragraphs[p]))
					{
						string word = token.Value.TrimEnd();
						if (word.Length == 0 && x == 0) continue; // no leading spaces on a wrapped line

						int wordWidth = MeasureTextWidth(fontName, word);
						if (Wrap && x > 0 && x + wordWidth > Width)
						{
							EndLine();
							if (word.Length == 0) continue;
						}

						int tokenWidth = MeasureTextWidth(fontName, token.Value);
						if (line.Count > 0 && line[^1].Run == runIndex && line[^1].X + line[^1].Width == x)
						{
							Fragment last = line[^1];
							line[^1] = last with { Text = last.Text + token.Value, Width = last.Width + tokenWidth };
						}
						else
						{
							line.Add(new Fragment(runIndex, token.Value, x, 0, tokenWidth, height, fontName));
						}
						x += tokenWidth;
					}
				}
			}

			if (line.Count > 0) EndLine();
			ContentHeight = y;
		}
	}
}
