
using System.Drawing;

namespace KGUI.Controls
{
	public class Checkbox : UIControl
	{
		public bool selected = false;

		public Action<bool>? OnSelected;

		public Checkbox()
		{
			OnClick += () =>
			{
				selected = !selected;
				OnSelected?.Invoke(selected);
			};
			OnDoubleClick += () => OnClick();
		}

		public override void Draw()
		{
			base.Draw();

			if (Enabled)
			{
				if (mouseDown) DrawAppearance("active");
				else if (selected && Focused) DrawAppearance("checked_focused");
				else if (selected) DrawAppearance("checked");
				else if (Focused) DrawAppearance("focus");
				else DrawAppearance("normal");
			}
			else
			{
				if (selected) DrawAppearance("checked_disabled");
				else DrawAppearance("disabled");
			}

			//text
			Color textColor;
			if (!Enabled) textColor = StylesManager.Instance.GetColor("TextDisabled");
			else if (MouseOver || Focused) textColor = StylesManager.Instance.GetColor("TextHover");
			else textColor = StylesManager.Instance.GetColor("Text");
			
			int textX = 28;
			int textHeight = MeasureTextHeight("Default", Text);
			int textY = ((Height - textHeight) / 2) - 2;
			DrawText("Default", Text, textX, textY, textColor);
		}
	}
}