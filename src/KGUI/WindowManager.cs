namespace KGUI
{
	public class WindowManager
	{
		public static WindowManager Instance
		{
			get
			{
				if (_instance == null)
				{
					_instance = new WindowManager();
				}
				return _instance;
			}
		}
		private static WindowManager? _instance;

		private List<WindowEnvironment> _windowEnvironments = [];

		public void AddWindowEnvironment(WindowEnvironment windowEnvironment)
		{
			_windowEnvironments.Add(windowEnvironment);
		}

		public void RemoveWindowEnvironment(WindowEnvironment windowEnvironment)
		{
			_windowEnvironments.Remove(windowEnvironment);
		}

		public WindowEnvironment? GetWindowEnvironment(string uuid)
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				if (windowEnvironment.UUID == uuid)
				{
					return windowEnvironment;
				}
			}
			return null;
		}

		public void Update(float deltaTime)
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				windowEnvironment.Update(deltaTime);
			}
		}

		public void Draw()
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				windowEnvironment.Draw();
			}
		}

		const float FallbackRefreshRate = 60;
		readonly System.Diagnostics.Stopwatch _frameClock = System.Diagnostics.Stopwatch.StartNew();
		long _nextFrameTicks;

		public void WaitForNextFrame()
		{
			float refreshRate = 0;
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
				refreshRate = Math.Max(refreshRate, windowEnvironment.GetRefreshRate());
			if (refreshRate <= 0) refreshRate = FallbackRefreshRate;

			long period = (long)(System.Diagnostics.Stopwatch.Frequency / refreshRate);
			long now = _frameClock.ElapsedTicks;
			_nextFrameTicks += period;
			if (now - _nextFrameTicks > System.Diagnostics.Stopwatch.Frequency / 10) _nextFrameTicks = now;

			long waitTicks = _nextFrameTicks - now;
			if (waitTicks <= 0) return;

			TimeSpan wait = TimeSpan.FromSeconds((double)waitTicks / System.Diagnostics.Stopwatch.Frequency);
			if (_windowEnvironments.Count > 0) _windowEnvironments[0].Sleep(wait);
			else Thread.Sleep(wait);
		}

		public void CloseWindow<T>(string uuid = "") where T : BaseWindow
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				windowEnvironment.RemoveWindow<T>(uuid);
			}
		}

		public void HighlightWindow<T>(string uuid = "") where T : BaseWindow
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				windowEnvironment.HighlightWindow<T>(uuid);
			}
		}

		public bool IsWindowOpen<T>(string uuid = "") where T : BaseWindow
		{
			foreach (WindowEnvironment windowEnvironment in _windowEnvironments)
			{
				if (windowEnvironment.IsWindowOpen<T>(uuid))
				{
					return true;
				}
			}
			return false;
		}
	}
}