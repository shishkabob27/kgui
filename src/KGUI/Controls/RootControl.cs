using System.Drawing;
using System.Numerics;

namespace KGUI.Controls
{
	public class RootControl : UIControl
	{
		public UIPanel panel;

		public RootControl(UIPanel panel)
		{
			this.panel = panel;
		}

		public override void DrawTexture(string texturePath, int x, int y)
		{
			panel.window.backendWindow.Renderer.DrawTexture(texturePath, this.X + x, this.Y + y);
		}

		public override void DrawTextureRect(string texturePath, int x, int y, int width, int height)
		{
			panel.window.backendWindow.Renderer.DrawTextureRect(texturePath, this.X + x, this.Y + y, width, height);
		}

		public override void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom, float scale)
		{
			panel.window.backendWindow.Renderer.DrawTexture9Grid(texturePath, this.X + x, this.Y + y, width, height, left, right, top, bottom, scale);
		}

		public override void DrawTextureSheet(string texturePath, int x, int y, int indexX, int indexY, int cellWidth, int cellHeight)
		{
			panel.window.backendWindow.Renderer.DrawTextureSheet(texturePath, this.X + x, this.Y + y, indexX, indexY, cellWidth, cellHeight);
		}

		public override Vector2 GetTextureSize(string texturePath)
		{
			return panel.window.backendWindow?.Renderer?.GetTextureSize(texturePath) ?? Vector2.Zero;
		}

		public override void DrawPoint(int x, int y, Color color)
		{
			panel.window.backendWindow.Renderer.RenderPoint(this.X + x, this.Y + y, color);
		}

		public override void DrawLine(int x1, int y1, int x2, int y2, Color color)
		{
			panel.window.backendWindow.Renderer.RenderLine(this.X + x1, this.Y + y1, this.X + x2, this.Y + y2, color);
		}

		public override void DrawBox(int x, int y, int width, int height, Color color)
		{
			panel.window.backendWindow.Renderer.RenderBox(this.X + x, this.Y + y, width, height, color);
		}

		public override void DrawBoxBorder(int x, int y, int width, int height, Color color)
		{
			panel.window.backendWindow.Renderer.RenderBoxBorder(this.X + x, this.Y + y, width, height, color);
		}

		public override void DrawText(string fontName, string text, int x, int y, Color color)
		{
			panel.DrawText(fontName, text, this.X + x, this.Y + y, color);
		}

		public override int MeasureTextHeight(string fontName, string text)
		{
			return panel.MeasureTextHeight(fontName, text);
		}

		public override int MeasureTextWidth(string fontName, string text)
		{
			return panel.MeasureTextWidth(fontName, text);
		}

		public override void Reposition(int x, int y)
		{
		}

		public override int GetRelativeMouseX() { return panel.MouseX - X; }
		public override int GetRelativeMouseY() { return panel.MouseY - Y; }
	}
}