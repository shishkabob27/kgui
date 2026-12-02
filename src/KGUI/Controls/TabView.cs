namespace KGUI.Controls
{
	public class TabView : UIControl
	{
		public TabList? TabList;

		public TabPage? SelectedTabPage;
		public List<TabPage> TabPages = [];

		const int TAB_LIST_HEIGHT = 23;


		void GetTabList()
		{
			TabList = GetChildren().FirstOrDefault(child => child is TabList) as TabList;
		}

		public override void OnChildrenLayoutComplete()
		{
			base.OnChildrenLayoutComplete();

			GetTabList();

			foreach (var child in GetChildren())
			{
				if (child is TabPage tabPage)
				{
					TabPages.Add(tabPage);
				}
			}

			SelectedTabPage = TabPages.FirstOrDefault();
			if (SelectedTabPage != null) TabSelected(SelectedTabPage.ID);
			else if (TabList?.GetChildren().OfType<TabItem>().FirstOrDefault() is TabItem firstTab) firstTab.selected = true;
		}

		public override void Update()
		{
			base.Update();
			
			if (TabList != null)
			{
				TabList.Height = TAB_LIST_HEIGHT;
				TabList.Y = 0;
				TabList.ZIndex = 1;

				foreach (var tabItem in TabList.GetChildren())
				{
					tabItem.Height = TAB_LIST_HEIGHT;
					tabItem.Y = 0;
				}
			}

			if (SelectedTabPage != null)
			{
				SelectedTabPage.Width = Width;
				SelectedTabPage.Height = Height - (TabList?.Height ?? TAB_LIST_HEIGHT);
				SelectedTabPage.Y = (TabList?.Height ?? TAB_LIST_HEIGHT) - 1;
			}
		}

		public void TabSelected(string tabId)
		{
			if (TabList == null) {
				Console.WriteLine("WARNING: TabView: TabList is null. Unable to select tab.");
				return;
			}

			foreach (var tabItem in TabList.GetChildren())
			{
				if (tabItem is TabItem tabItemControl)
				{
					tabItemControl.selected = tabItemControl.TabId == tabId;
				}
			}
			
			
			SelectedTabPage = TabPages.FirstOrDefault(page => page.ID == tabId);
			foreach (var page in TabPages)
			{
				page.Visible = false;
			}

			if (SelectedTabPage != null) SelectedTabPage.Visible = true;
			OnTabSelected?.Invoke(tabId);
		}

		public Action<string>? OnTabSelected;
	}
}