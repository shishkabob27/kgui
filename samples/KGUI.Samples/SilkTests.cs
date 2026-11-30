using KGUI;
using KGUI.Silk;
using Silk.NET.SDL;

public class SilkTests
{
	const uint InitVideo = 0x00000020;
	const uint InitEvents = 0x00004000;

	public static void RunTests()
	{
		Sdl sdl = Sdl.GetApi();
		sdl.Init(InitVideo | InitEvents);

		string title = "Single Window";
		string executableName = Path.GetFileNameWithoutExtension(System.Diagnostics.Process.GetCurrentProcess().MainModule?.ModuleName ?? "");
		if (!string.IsNullOrEmpty(executableName))
		{
			title = executableName;
		}

		unsafe
		{
			Window* window = sdl.CreateWindow(title, 100, 100, 1280, 720, (uint)(WindowFlags.Resizable | WindowFlags.Shown));
			Renderer* renderer = sdl.CreateRenderer(window, -1, 0);

			var context = new SdlWindowContext
			{
				Sdl = sdl,
				Window = window,
				Renderer = renderer,
			};

			WindowManager.Instance.AddWindowEnvironment(new SingleWindowEnvironment(context, ownsWindowAndRenderer: true) { UUID = "single_window" });
			WindowManager.Instance.GetWindowEnvironment("single_window")?.AddWindow(new TestWindow("single_window_test_window"));
		}

		Loop();
	}

	public static void Loop()
	{
		Sdl sdl = Sdl.GetApi();
		bool running = true;
		uint lastTicks = sdl.GetTicks();

		while (running)
		{
			uint now = sdl.GetTicks();
			float deltaTime = (now - lastTicks) / 1000f;
			lastTicks = now;

			Update(deltaTime);
			Draw();
			WindowManager.Instance.WaitForNextFrame();

			if (WindowManager.Instance.GetWindowEnvironment("single_window") != null && WindowManager.Instance.GetWindowEnvironment("single_window")?.GetWindows().Count == 0)
				return;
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
