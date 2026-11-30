using KGUI;
using KGUI.SDL;
using SDL;

public class SDLTests
{
	public static void RunTests()
	{
		WindowManager.Instance.AddWindowEnvironment(new DesktopWindowEnvironment() { UUID = "desktop" });
		// WindowManager.Instance.AddWindowEnvironment(new SingleWindowEnvironment() { UUID = "single_window" });

		//create a test window
		WindowManager.Instance.GetWindowEnvironment("desktop")?.AddWindow(new TestWindow("test_window"));
		// WindowManager.Instance.GetWindowEnvironment("single_window")?.AddWindow(new TestWindow("single_window_test_window"));
		Loop();
	}

	public static void Loop()
	{
		bool running = true;
		float now;
		float lastTime = 0;
		while (running)
		{
			now = SDL3.SDL_GetTicks() / 1000f;
			float deltaTime = now - lastTime;
			lastTime = now;

			Update(deltaTime);
			Draw();
			WindowManager.Instance.WaitForNextFrame();

			//if all windows are closed, exit
			if (WindowManager.Instance.GetWindowEnvironment("desktop") != null && WindowManager.Instance.GetWindowEnvironment("desktop")?.GetWindows().Count == 0)
				running = false;
			if (WindowManager.Instance.GetWindowEnvironment("single_window") != null && WindowManager.Instance.GetWindowEnvironment("single_window")?.GetWindows().Count == 0)
				running = false;
		}
	}

	public static void Update(float deltaTime)
	{
		WindowManager.Instance.Update(deltaTime);
	}

	public static void Draw()
	{
		WindowManager.Instance.Draw();
	}
}