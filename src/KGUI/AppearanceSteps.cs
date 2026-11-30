using System.Collections.Concurrent;
using System.Drawing;
using System.Text.RegularExpressions;

namespace KGUI
{
	public interface IAppearanceTarget
	{
		int Width { get; }
		int Height { get; }

		void DrawPoint(int x, int y, Color color);
		void DrawLine(int x1, int y1, int x2, int y2, Color color);
		void DrawBox(int x, int y, int width, int height, Color color);
		void DrawGradientVertical(int x, int y, int width, int height, Color color1, Color color2);
		void DrawTexture(string texturePath, int x, int y);
		void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom);
	}

	public static class AppearanceSteps
	{
		static readonly ConcurrentDictionary<string, Expression> expressions = new();
		static readonly ConcurrentDictionary<string, Step> steps = new();
		static readonly Regex tokenizer = new(@"\+|\-|\d+|\w+", RegexOptions.Compiled);

		enum TermKind { Number, Width, Height }
		readonly record struct Term(int Sign, TermKind Kind, int Value);

		sealed class Expression(Term[] terms)
		{
			public int Evaluate(int width, int height)
			{
				int result = 0;
				foreach (Term term in terms)
				{
					result += term.Sign * term.Kind switch
					{
						TermKind.Width => width - 1,
						TermKind.Height => height - 1,
						_ => term.Value,
					};
				}
				return result;
			}
		}

		enum StepKind 
		{ 
			Invalid,
			Fill,
			Line,
			Point,
			Gradient,
			Image,
			NineSlice
		}

		sealed class Step
		{
			public StepKind Kind;
			public Expression[] Numbers = [];
			public string[] Colors = [];
			public string Texture = "";
		}

		static Expression CompileExpression(string value)
		{
			List<Term> terms = [];
			int sign = 1;
			foreach (Match match in tokenizer.Matches(value))
			{
				switch (match.Value)
				{
					case "+": sign = 1; break;
					case "-": sign = -1; break;
					case "width": terms.Add(new Term(sign, TermKind.Width, 0)); sign = 1; break;
					case "height": terms.Add(new Term(sign, TermKind.Height, 0)); sign = 1; break;
					default:
						if (!int.TryParse(match.Value, out int parsed))
						{
							Console.WriteLine($"Appearance expression \"{value}\": \"{match.Value}\" is not valid; using 0");
						}
						terms.Add(new Term(sign, TermKind.Number, parsed));
						sign = 1;
						break;
				}
			}
			return new Expression([.. terms]);
		}

		static Step Invalid(string step, string reason)
		{
			Console.WriteLine($"Invalid appearance step \"{step}\": {reason}");
			return new Step { Kind = StepKind.Invalid };
		}

		static Step CompileStep(string step)
		{
			int open = step.IndexOf('(');
			if (open < 0) return Invalid(step, "missing '('");

			string functionName = step.Substring(0, open).Trim().ToLowerInvariant();
			string[] arguments = step.Substring(open + 1).Split('(')[0].Split(',');
			for (int i = 0; i < arguments.Length; i++)
			{
				arguments[i] = arguments[i].TrimEnd(')').Trim();
			}

			(StepKind kind, int numbers, int colors, bool texture) = functionName switch
			{
				"fill" => (StepKind.Fill, 4, 1, false),
				"line" => (StepKind.Line, 4, 1, false),
				"point" => (StepKind.Point, 2, 1, false),
				"gradient" => (StepKind.Gradient, 4, 2, false),
				"image" => (StepKind.Image, 2, 0, true),
				"nine-slice" => (StepKind.NineSlice, 8, 0, true),
				_ => (StepKind.Invalid, 0, 0, false),
			};
			if (kind == StepKind.Invalid) return Invalid(step, $"unknown function \"{functionName}\"");

			int expected = numbers + colors + (texture ? 1 : 0);
			if (arguments.Length < expected) return Invalid(step, $"{functionName} needs {expected} arguments, got {arguments.Length}");

			return new Step
			{
				Kind = kind,
				Numbers = [.. arguments.Take(numbers).Select(arg => expressions.GetOrAdd(arg, CompileExpression))],
				Colors = [.. arguments.Skip(numbers).Take(colors)],
				Texture = texture ? Assets.GetAssetPath(arguments[numbers].Trim('"')) : "",
			};
		}

		// "width" and "height" are the last pixel coordinate, not the size.
		public static int Evaluate(string value, int width, int height)
		{
			return expressions.GetOrAdd(value, CompileExpression).Evaluate(width, height);
		}

		public static void Execute(IAppearanceTarget target, string step)
		{
			Step compiled = steps.GetOrAdd(step, CompileStep);
			int w = target.Width;
			int h = target.Height;
			Expression[] n = compiled.Numbers;

			switch (compiled.Kind)
			{
				case StepKind.Fill:
					target.DrawBox(n[0].Evaluate(w, h), n[1].Evaluate(w, h), n[2].Evaluate(w, h), n[3].Evaluate(w, h), StylesManager.Instance.GetColor(compiled.Colors[0]));
					break;
				case StepKind.Line:
					target.DrawLine(n[0].Evaluate(w, h), n[1].Evaluate(w, h), n[2].Evaluate(w, h), n[3].Evaluate(w, h), StylesManager.Instance.GetColor(compiled.Colors[0]));
					break;
				case StepKind.Point:
					target.DrawPoint(n[0].Evaluate(w, h), n[1].Evaluate(w, h), StylesManager.Instance.GetColor(compiled.Colors[0]));
					break;
				case StepKind.Gradient:
				{
					int x0 = n[0].Evaluate(w, h);
					int y0 = n[1].Evaluate(w, h);
					int x1 = n[2].Evaluate(w, h);
					int y1 = n[3].Evaluate(w, h);
					target.DrawGradientVertical(x0, y0, x1 - x0, y1 - y0, StylesManager.Instance.GetColor(compiled.Colors[0]), StylesManager.Instance.GetColor(compiled.Colors[1]));
					break;
				}
				case StepKind.Image:
					target.DrawTexture(compiled.Texture, n[0].Evaluate(w, h), n[1].Evaluate(w, h));
					break;
				case StepKind.NineSlice:
					target.DrawTexture9Grid(compiled.Texture, n[0].Evaluate(w, h), n[1].Evaluate(w, h), n[2].Evaluate(w, h), n[3].Evaluate(w, h), n[4].Evaluate(w, h), n[5].Evaluate(w, h), n[6].Evaluate(w, h), n[7].Evaluate(w, h));
					break;
			}
		}

		public static void FillGradientVertical(IAppearanceTarget target, int x, int y, int width, int height, Color color1, Color color2)
		{
			int currentY = y;
			while (currentY <= y + height)
			{
				float progress = (float)(currentY - y) / (height);
				Color color = Color.FromArgb((int)(color1.A + (color2.A - color1.A) * progress),
					(int)(color1.R + (color2.R - color1.R) * progress),
					(int)(color1.G + (color2.G - color1.G) * progress),
					(int)(color1.B + (color2.B - color1.B) * progress));
				target.DrawLine(x, currentY, x + width, currentY, color);
				currentY++;
			}
		}
	}
}
