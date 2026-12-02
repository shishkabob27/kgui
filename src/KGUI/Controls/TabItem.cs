using System.Drawing;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class TabItem : UIControl
	{
		public bool selected = false;

		[XmlAttribute("tabId")]
		public string TabId = "";

		// Fits the width to the text unless the layout gave one.
		bool autoWidth = true;

		public TabItem()
		{
			OnClick = () =>
			{
				//move up parents to find TabControl
				UIControl parent = this.parent;
				while (parent != null && parent is not TabView)
				{
					parent = parent.parent;
				}
				if (parent is TabView tabControl)
				{
					tabControl.TabSelected(TabId);
					return;
				}

				Console.WriteLine("WARNING: TabItemControl: TabControl not found");
			};
		}

		public override void OnAttributesDeserialized()
		{
			base.OnAttributesDeserialized();
			autoWidth = Width == 0;
		}

		public override void Draw()
		{
			base.Draw();

			if (autoWidth)
			{
				int textWidth = MeasureTextWidth("Default", Text);
				Width = Math.Max(64, textWidth + 16 + 8);
			}

			if (selected) DrawAppearance("selected");
			else if (MouseOver) DrawAppearance("hover");
			else DrawAppearance("normal");

			//text
			StylesManager styles = StylesManager.Instance;
			Color textColor;
			if (!Enabled) textColor = styles.GetColor("TabTextDisabled", "TextDisabled");
			else if (selected) textColor = styles.GetColor("TabTextSelected", "TextSelected", "Text");
			else if (MouseOver) textColor = styles.GetColor("TabTextHover", "TextHover", "Text");
			else textColor = styles.GetColor("TabText", "Text");

			int textHeight = MeasureTextHeight("Default", Text);

			int textOffsetX = 8;
			int textOffsetY = (Height - 1 - textHeight) / 2;

			DrawText("Default", Text, textOffsetX, textOffsetY, textColor);
		}
	}
}
