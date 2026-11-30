using System.Drawing;

namespace KGUI.Controls
{
	public class Scrollbar : Button
	{
		public override void Draw()
		{
			//content
			DrawBox(1, 1, Width - 2, Height - 2, Color.FromArgb(104, 106, 101));

			//border
			Color borderColor = Color.FromArgb(88, 88, 88);
			DrawLine(1, 0, Width - 2, 0, borderColor); // top
			DrawLine(0, 1, 0, Height - 2, borderColor); // left
			DrawLine(1, Height - 1, Width - 2, Height - 1, borderColor); // bottom
			DrawLine(Width - 1, 1, Width - 1, Height - 2, borderColor); // right

			//corners
			Color cornerColor = Color.FromArgb(100, 101, 97);
			DrawPoint(1, 1, cornerColor);
			DrawPoint(Width - 2, 1, cornerColor);
			DrawPoint(1, Height - 2, cornerColor);
			DrawPoint(Width - 2, Height - 2, cornerColor);
		}
	}
}