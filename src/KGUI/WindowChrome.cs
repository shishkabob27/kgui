using System.Drawing;

namespace KGUI
{
	public enum WindowHitZone
	{
		Client,
		Drag,
		Minimize,
		Maximize,
		Close,
		ResizeLeft,
		ResizeRight,
		ResizeTop,
		ResizeBottom,
		ResizeTopLeft,
		ResizeTopRight,
		ResizeBottomLeft,
		ResizeBottomRight
	}

	public enum CaptionButton
	{
		Minimize,
		Maximize,
		Close
	}

	//The window decorations a designer defines in the "window" block of a styles file.
	public class WindowChrome
	{
		public struct Insets
		{
			public int Left;
			public int Top;
			public int Right;
			public int Bottom;
		}

		public class RectStyle
		{
			public string X = "0";
			public string Y = "0";
			public string Width = "0";
			public string Height = "0";

			public Rect Resolve(int windowWidth, int windowHeight) => new(
				AppearanceSteps.Evaluate(X, windowWidth, windowHeight),
				AppearanceSteps.Evaluate(Y, windowWidth, windowHeight),
				AppearanceSteps.Evaluate(Width, windowWidth, windowHeight),
				AppearanceSteps.Evaluate(Height, windowWidth, windowHeight));
		}

		public class TitleStyle
		{
			public string X = "8";
			public string Y = "0";
			public string Height = "26";
			public string Font = "Default";
			public string Color = "Text";
		}

		public class CaptionButtonStyle
		{
			public string Width = "16";
			public string Height = "16";
			public List<string> Normal = [];
			public List<string> Hover = [];
		}

		//One cluster anchored to an edge of the title bar, so a missing button leaves no hole.
		public class ButtonGroupStyle
		{
			public bool AlignRight = true;
			public string X = "0";
			public string Y = "0";
			public int Gap = 0;
			public List<CaptionButton> Order = [CaptionButton.Minimize, CaptionButton.Maximize, CaptionButton.Close];
			public Dictionary<CaptionButton, CaptionButtonStyle> Buttons = [];
		}

		public Insets Content = new() { Left = 1, Top = 26, Right = 1, Bottom = 1 };
		public List<string> Frame = [];
		public TitleStyle Title = new();
		public RectStyle Drag = new() { Width = "width + 1", Height = "26" };
		public int ResizeEdge = 4;
		public int ResizeCorner = 8;
		public ButtonGroupStyle ButtonGroup = new();

		//Popups draw no title bar, so the client area is inset by the frame border only.
		public Insets PopupContent => new() { Left = Content.Left, Top = Content.Bottom, Right = Content.Right, Bottom = Content.Bottom };

		public List<(CaptionButton Button, Rect Rect, CaptionButtonStyle Style)> ResolveButtons(int windowWidth, int windowHeight, bool resizable)
		{
			List<(CaptionButton, Rect, CaptionButtonStyle)> resolved = [];

			List<(CaptionButton Button, CaptionButtonStyle Style)> visible = [];
			foreach (CaptionButton button in ButtonGroup.Order)
			{
				if (button == CaptionButton.Maximize && !resizable) continue;
				if (!ButtonGroup.Buttons.TryGetValue(button, out CaptionButtonStyle? style)) continue;
				visible.Add((button, style));
			}

			if (visible.Count == 0) return resolved;

			int y = AppearanceSteps.Evaluate(ButtonGroup.Y, windowWidth, windowHeight);
			int inset = AppearanceSteps.Evaluate(ButtonGroup.X, windowWidth, windowHeight);

			int totalWidth = ButtonGroup.Gap * (visible.Count - 1);
			foreach (var entry in visible)
				totalWidth += AppearanceSteps.Evaluate(entry.Style.Width, windowWidth, windowHeight);

			int x = ButtonGroup.AlignRight ? windowWidth - inset - totalWidth : inset;
			foreach (var entry in visible)
			{
				int width = AppearanceSteps.Evaluate(entry.Style.Width, windowWidth, windowHeight);
				int height = AppearanceSteps.Evaluate(entry.Style.Height, windowWidth, windowHeight);
				resolved.Add((entry.Button, new Rect(x, y, width, height), entry.Style));
				x += width + ButtonGroup.Gap;
			}

			return resolved;
		}

		//The title text runs up to the button cluster, so it gains the space a missing button leaves behind.
		public Rect ResolveTitleRect(int windowWidth, int windowHeight, bool resizable)
		{
			int inset = AppearanceSteps.Evaluate(Title.X, windowWidth, windowHeight);
			int y = AppearanceSteps.Evaluate(Title.Y, windowWidth, windowHeight);
			int height = AppearanceSteps.Evaluate(Title.Height, windowWidth, windowHeight);

			int groupInset = AppearanceSteps.Evaluate(ButtonGroup.X, windowWidth, windowHeight);
			var buttons = ResolveButtons(windowWidth, windowHeight, resizable);

			int clusterStart = ButtonGroup.AlignRight ? windowWidth - groupInset : groupInset;
			int clusterEnd = clusterStart;
			if (buttons.Count > 0)
			{
				clusterStart = buttons[0].Rect.X;
				clusterEnd = buttons[^1].Rect.X + buttons[^1].Rect.W;
			}

			if (ButtonGroup.AlignRight)
				return new Rect(inset, y, Math.Max(0, clusterStart - inset), height);

			int left = clusterEnd + ButtonGroup.Gap;
			return new Rect(left, y, Math.Max(0, windowWidth - inset - left), height);
		}

		public WindowHitZone HitTest(int x, int y, int windowWidth, int windowHeight, bool resizable)
		{
			foreach (var (button, rect, _) in ResolveButtons(windowWidth, windowHeight, resizable))
			{
				if (!Contains(rect, x, y)) continue;
				return button switch
				{
					CaptionButton.Minimize => WindowHitZone.Minimize,
					CaptionButton.Maximize => WindowHitZone.Maximize,
					_ => WindowHitZone.Close
				};
			}

			if (resizable)
			{
				bool cornerLeft = x < ResizeCorner;
				bool cornerRight = x >= windowWidth - ResizeCorner;
				bool cornerTop = y < ResizeCorner;
				bool cornerBottom = y >= windowHeight - ResizeCorner;

				if (cornerLeft && cornerTop) return WindowHitZone.ResizeTopLeft;
				if (cornerRight && cornerTop) return WindowHitZone.ResizeTopRight;
				if (cornerLeft && cornerBottom) return WindowHitZone.ResizeBottomLeft;
				if (cornerRight && cornerBottom) return WindowHitZone.ResizeBottomRight;

				if (x < ResizeEdge) return WindowHitZone.ResizeLeft;
				if (x >= windowWidth - ResizeEdge) return WindowHitZone.ResizeRight;
				if (y < ResizeEdge) return WindowHitZone.ResizeTop;
				if (y >= windowHeight - ResizeEdge) return WindowHitZone.ResizeBottom;
			}

			if (Contains(Drag.Resolve(windowWidth, windowHeight), x, y)) return WindowHitZone.Drag;

			return WindowHitZone.Client;
		}

		public static bool Contains(Rect rect, int x, int y)
		{
			return x >= rect.X && y >= rect.Y && x < rect.X + rect.W && y < rect.Y + rect.H;
		}
	}

	//Draws appearance steps straight onto the window, offset to a chrome region.
	public class WindowChromeTarget : IAppearanceTarget
	{
		readonly WindowRenderer _renderer;
		readonly int _originX;
		readonly int _originY;

		public int Width { get; }
		public int Height { get; }

		public WindowChromeTarget(WindowRenderer renderer, int originX, int originY, int width, int height)
		{
			_renderer = renderer;
			_originX = originX;
			_originY = originY;
			Width = width;
			Height = height;
		}

		public void DrawPoint(int x, int y, Color color) => _renderer.RenderPoint(_originX + x, _originY + y, color);

		public void DrawLine(int x1, int y1, int x2, int y2, Color color) => _renderer.RenderLine(_originX + x1, _originY + y1, _originX + x2, _originY + y2, color);

		public void DrawBox(int x, int y, int width, int height, Color color) => _renderer.RenderBox(_originX + x, _originY + y, width, height, color);

		public void DrawGradientVertical(int x, int y, int width, int height, Color color1, Color color2) => AppearanceSteps.FillGradientVertical(this, x, y, width, height, color1, color2);

		public void DrawTexture(string texturePath, int x, int y) => _renderer.DrawTexture(texturePath, _originX + x, _originY + y);

		public void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom) => _renderer.DrawTexture9Grid(texturePath, _originX + x, _originY + y, width, height, left, right, top, bottom, 1);

		public void Execute(IEnumerable<string> steps)
		{
			foreach (string step in steps)
				AppearanceSteps.Execute(this, step);
		}
	}
}
