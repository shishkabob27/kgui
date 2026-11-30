using System.Drawing;

namespace KGUI.Controls
{
	public class Button : UIControl
	{
		public Button()
		{
		}

		public override void Draw()
		{
			base.Draw();
			
			if (!Enabled) DrawAppearance("disabled");
			else if (mouseDown) DrawAppearance("active");
			else if (MouseOver || Focused) DrawAppearance("hover");
			else DrawAppearance("normal");

			//text
			Color textColor;
			if (!Enabled) textColor = StylesManager.Instance.GetColor("TextDisabled");
			else if (MouseOver || Focused) textColor = StylesManager.Instance.GetColor("TextHover");
			else textColor = StylesManager.Instance.GetColor("Text");

			int textHeight = MeasureTextHeight("Default", Text);

			int textOffsetX = (Height / 2) - 2;
			int textOffsetY = (Height - textHeight) / 2;

			if (mouseDown)
			{
				textOffsetX += 2;
				textOffsetY += 1;
			}
			DrawText("Default", Text, textOffsetX, textOffsetY, textColor);
		}
	}
}