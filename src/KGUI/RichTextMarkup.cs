using System.Text;

namespace KGUI
{
	public sealed record TextRun(string Text, TextStyle Style, bool Underline, string? Color, string? Link);

	public static class RichTextMarkup
	{
		public static List<TextRun> Parse(string markup)
		{
			List<TextRun> runs = [];
			StringBuilder text = new();
			int bold = 0, italic = 0, underline = 0;
			Stack<string> colors = new();
			string? link = null;
			int linkStart = -1; // run index where a bare [url] started, so its text can become the target

			void Flush()
			{
				if (text.Length == 0) return;
				TextStyle style = (bold > 0 ? TextStyle.Bold : 0) | (italic > 0 ? TextStyle.Italic : 0);
				runs.Add(new TextRun(text.ToString(), style, underline > 0, colors.Count > 0 ? colors.Peek() : null, link));
				text.Clear();
			}

			int i = 0;
			while (i < markup.Length)
			{
				char c = markup[i];
				if (c != '[')
				{
					text.Append(c);
					i++;
					continue;
				}

				if (i + 1 < markup.Length && markup[i + 1] == '[')
				{
					text.Append('[');
					i += 2;
					continue;
				}

				int end = markup.IndexOf(']', i + 1);
				if (end < 0)
				{
					text.Append(markup, i, markup.Length - i);
					break;
				}

				string tag = markup[(i + 1)..end];
				string name = tag;
				string? value = null;
				int eq = tag.IndexOf('=');
				if (eq >= 0)
				{
					name = tag[..eq];
					value = tag[(eq + 1)..].Trim().Trim('"');
				}
				name = name.Trim().ToLowerInvariant();

				bool handled = true;
				switch (name)
				{
					case "b": Flush(); bold++; break;
					case "/b": Flush(); bold = Math.Max(0, bold - 1); break;
					case "i": Flush(); italic++; break;
					case "/i": Flush(); italic = Math.Max(0, italic - 1); break;
					case "u": Flush(); underline++; break;
					case "/u": Flush(); underline = Math.Max(0, underline - 1); break;
					case "color" when value != null: Flush(); colors.Push(value); break;
					case "/color": Flush(); if (colors.Count > 0) colors.Pop(); break;
					case "br": text.Append('\n'); break;
					case "url":
						Flush();
						// A bare [url] uses its own text as the target, filled in at [/url].
						link = value ?? "";
						linkStart = value == null ? runs.Count : -1;
						break;
					case "/url":
						Flush();
						if (linkStart >= 0)
						{
							string target = string.Concat(runs.Skip(linkStart).Select(r => r.Text));
							for (int r = linkStart; r < runs.Count; r++) runs[r] = runs[r] with { Link = target };
						}
						link = null;
						linkStart = -1;
						break;
					default: handled = false; break;
				}

				if (handled) i = end + 1;
				else
				{
					text.Append('[');
					i++;
				}
			}

			Flush();
			return runs;
		}
	}
}
