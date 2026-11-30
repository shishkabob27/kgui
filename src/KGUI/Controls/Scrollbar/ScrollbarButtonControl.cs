using System.Drawing;

namespace KGUI.Controls
{
	public class ScrollbarButton : Scrollbar
	{
		public bool Up = false;

		public override void Draw()
		{
			base.Draw();

			//arrow
			Color arrowColor = Color.FromArgb(216, 222, 211);

			// this kinda sucks
			if (Up)
			{
				DrawLine(7, 5, 7, 5, arrowColor);
				DrawLine(6, 6, 8, 6, arrowColor);
				DrawLine(5, 7, 9, 7, arrowColor);
				DrawLine(4, 8, 10, 8, arrowColor);
			}
			else
			{
				DrawLine(4, 5, 10, 5, arrowColor);
				DrawLine(5, 6, 9, 6, arrowColor);
				DrawLine(6, 7, 8, 7, arrowColor);
				DrawLine(7, 8, 7, 8, arrowColor);
			}
		}
	}
}