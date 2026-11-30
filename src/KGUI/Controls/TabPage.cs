namespace KGUI.Controls
{
	public class TabPage : UIControl
	{
		public override void Draw()
		{
			base.Draw();
			
			if (!Enabled) return;

			DrawAppearance("normal");
		}
	}
}