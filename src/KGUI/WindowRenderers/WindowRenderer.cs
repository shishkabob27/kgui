using System.Drawing;
using System.Numerics;

namespace KGUI
{
	public abstract class WindowRenderer
	{
		public abstract void RenderPoint(int x, int y, Color color);
		public abstract void RenderLine(int x1, int y1, int x2, int y2, Color color);
		public abstract void RenderBox(int x, int y, int width, int height, Color color);
		public abstract void RenderBoxBorder(int x, int y, int width, int height, Color color);

		public abstract void DrawTexture(string texturePath, int x, int y);
		public abstract void DrawTextureRect(string texturePath, int x, int y, int width, int height);
		public abstract void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom, float scale);
		public abstract void DrawTextureSheet(string texturePath, int x, int y, int indexX, int indexY, int cellWidth, int cellHeight);
		public abstract Vector2 GetTextureSize(string texturePath);

		public abstract Rect GetClipRect();
		public abstract void SetClipRect(Rect? rect);

		public abstract void DrawText(string fontName, string text, int x, int y, Color color);
		public abstract int MeasureTextHeight(string fontName, string text);
		public abstract int MeasureTextWidth(string fontName, string text);

		public virtual void EndFrame() { }
		public virtual void Dispose() { }
	}
}