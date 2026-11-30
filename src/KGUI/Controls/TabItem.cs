using System.Drawing;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class TabItem : UIControl
	{
		public bool selected = false;

		[XmlAttribute("tabId")]
		public string TabId = "";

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

		public override void Draw()
		{
			base.Draw();

			int textWidth = MeasureTextWidth("Default", Text);
			Width = Math.Max(64, textWidth + 16 + 8);

			if (selected) DrawAppearance("selected");
			else if (MouseOver) DrawAppearance("hover");
			else DrawAppearance("normal");

			//text
			Color textColor;
			if (!Enabled) textColor = Color.FromArgb(121, 126, 121);
			else textColor = Color.White;

			int textHeight = MeasureTextHeight("Default", Text);

			int textOffsetX = 8;
			int textOffsetY = ((Height - textHeight) / 2) - 2;

			DrawText("Default", Text, textOffsetX, textOffsetY, textColor);
		}
	}
}