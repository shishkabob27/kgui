using System.Drawing;

namespace KGUI.Controls
{
	public class RadioButton : UIControl
	{
		public bool selected = false;

		public Action<bool>? OnSelected;

		public RadioButton()
		{
			OnClick += () =>
			{
				//TODO: support for multiple groups of radio buttons
				foreach (UIControl parentControl in parent.GetChildren())
				{
					if (parentControl is RadioButton)
					{
						RadioButton radioButton = (RadioButton)parentControl;
						radioButton.selected = false;
					}
				}

				selected = true;
				OnSelected?.Invoke(selected);
			};
		}

		public override void Draw()
		{
			base.Draw();

			if (Enabled)
			{
				if (mouseDown) DrawAppearance("active");
				else if (Focused && selected) DrawAppearance("selected_focused");
				else if (selected) DrawAppearance("selected");
				else if (Focused) DrawAppearance("focus");
				else DrawAppearance("normal");
			}
			else
			{
				if (selected) DrawAppearance("selected_disabled");
				else DrawAppearance("disabled");
			}

			//text
			Color textColor;
			if (!Enabled) textColor = StylesManager.Instance.GetColor("TextDisabled");
			else if (MouseOver || Focused) textColor = StylesManager.Instance.GetColor("TextHover");
			else textColor = StylesManager.Instance.GetColor("Text");
			int textX = 25;
			int textHeight = MeasureTextHeight("Default", Text);
			int textY = (Height - textHeight) / 2;
			DrawText("Default", Text, textX, textY, textColor);
		}
	}
}