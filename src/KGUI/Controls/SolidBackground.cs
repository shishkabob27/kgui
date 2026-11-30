using System.Drawing;

namespace KGUI.Controls
{
	public class SolidBackground : UIControl
	{
		public SolidBackground()
		{
			AcceptMouseEvents = false;
		}

		public override void Draw()
		{
			DrawBox(0, 0, Width, Height, GetColor(BackgroundColor));
		}
	}
}