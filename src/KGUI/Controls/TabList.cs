namespace KGUI.Controls
{
	public class TabList : UIControl
	{
		private int childSpacing = 2;

		public TabList()
		{
			AcceptMouseEvents = false;
		}

		public override void Update()
		{
			base.Update();

			//layout children horizontally
			int totalWidth = 0;
			int maxHeight = 0;
			int cx = 0;
			foreach (var child in GetChildren())
			{
				child.Y = 0;
				child.X = cx;
				cx += child.Width + childSpacing;
				totalWidth += child.Width + childSpacing;
				if (child.Height > maxHeight) maxHeight = child.Height;
			}

			Width = totalWidth;
			Height = maxHeight;
		}
	}
}