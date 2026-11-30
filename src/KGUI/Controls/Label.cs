using System.Drawing;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class Label : UIControl
	{
		[XmlAttribute("textAlignment")]
		public string TextAlignment = "west";

		[XmlAttribute("font")]
		public string Font = "Default";

		[XmlAttribute("textColor")]
		public string TextColor = "204,204,204";

		public Label()
		{
		}

		public override void Draw()
		{
			base.Draw();

			int drawY = (this.Height - MeasureTextHeight(Font, this.Text)) / 2;
			DrawText(Font, this.Text, 0, drawY, GetColor(TextColor), Alignment);
		}

		FontAlignment Alignment => TextAlignment.ToLowerInvariant() switch
		{
			"center" => FontAlignment.Center,
			"east" or "right" => FontAlignment.Right,
			_ => FontAlignment.Left
		};
	}
}