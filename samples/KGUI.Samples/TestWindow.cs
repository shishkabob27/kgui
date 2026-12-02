using KGUI;
using KGUI.Controls;

public class TestWindow(string uuid) : BaseWindow(uuid)
{
	ListView? EntriesListView;

	public override void PostInitialize()
	{
		EntriesListView = panel.GetControlByID<ListView>("EntriesListView");
	}

	public void LoadCrowbarStyles()
	{
		StylesManager.Instance.LoadStylesFile(Assets.GetAssetPath("resource/crowbar_styles.json"));
	}

	public void LoadDefaultStyles()
	{
		StylesManager.Instance.LoadDefaultStyles();
	}

	public void AddEntry()
	{
		EntriesListView?.AddChild(new Label { Text = "Entry " + EntriesListView.GetChildren().Count, Height = 24 });
	}

	public void RemoveEntry()
	{
		if (EntriesListView?.GetChildren().Count > 0)
		{
			EntriesListView?.RemoveChild(EntriesListView.GetChildren()[^1]);
		}
	}

	public void ClearEntries()
	{
		EntriesListView?.Clear();
	}

	public void LinkClicked(string target)
	{
		Console.WriteLine("Link clicked: " + target);
		if (target == "action:clear") ClearEntries();
	}

	public void DisabledButtonClick()
	{
		Console.WriteLine("should never be called");
	}

	public void OpenTabView()
	{
		TabViewWindow tabViewWindow = new TabViewWindow("TabViewWindow");
		windowEnvironment.AddWindow(tabViewWindow);
	}

	public void OpenImageTests()
	{
		ImageTestsWindow imageTestsWindow = new ImageTestsWindow("ImageTestsWindow");
		windowEnvironment.AddWindow(imageTestsWindow);
	}
}