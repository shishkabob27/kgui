using System.Drawing;

namespace KGUI.Controls
{
	public class Divider : UIControl
	{
		public int paddingX = 0;
		public Divider()
		{
		}

		public override void Draw()
		{
			DrawLine(paddingX, 0, Width - paddingX, 0, Color.FromArgb(45, 45, 43));
			DrawLine(paddingX, 1, Width - paddingX, 1, Color.FromArgb(110, 110, 108));
		}
	}
}