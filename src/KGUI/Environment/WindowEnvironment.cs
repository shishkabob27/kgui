namespace KGUI
{
	public class WindowEnvironment
	{
		public string UUID = "";

		protected readonly object _lock = new();
		protected readonly int _ownerThreadId = Environment.CurrentManagedThreadId;

		protected List<BaseWindow> _windows = [];

		protected List<BaseWindow> _pendingWindows = [];
		protected List<BaseWindow> _pendingRemovals = [];

		readonly List<BaseWindow> _closingWindows = [];

		protected bool IsOwnerThread => Environment.CurrentManagedThreadId == _ownerThreadId;

		public virtual void Update(float deltaTime)
		{
			List<BaseWindow> toAdd;
			List<BaseWindow> toRemove;
			lock (_lock)
			{
				toAdd = [.. _pendingWindows];
				toRemove = [.. _pendingRemovals];
				_pendingWindows.Clear();
				_pendingRemovals.Clear();
			}

			foreach (BaseWindow window in toAdd)
			{
				if (window.windowEnvironment == null)
				{
					OnWindowAdded(window);
				}
				lock (_lock) _windows.Add(window);
			}

			foreach (BaseWindow window in toRemove)
			{
				if (_windows.Contains(window) && !_closingWindows.Contains(window))
				{
					_closingWindows.Add(window);
				}
			}

			for (int i = _closingWindows.Count - 1; i >= 0; i--)
			{
				BaseWindow window = _closingWindows[i];

				//check if window is already faded out
				if (window.windowOpacity <= 0.0f)
				{
					OnWindowDestroying(window);
					window.backendWindow.DestroyWindow();
					lock (_lock) _windows.Remove(window);
					_closingWindows.RemoveAt(i);
					continue;
				}

				window.isFadingOut = true;
			}

			foreach (BaseWindow window in _windows)
			{
				window?.Update(deltaTime);
			}
		}

		public virtual void Draw()
		{
			foreach (BaseWindow window in _windows)
			{
				window?.PreDraw();
				window?.Draw();
				window?.PostDraw();
			}
		}

		public virtual BackendWindow GetBackendWindow()
		{
			throw new NotImplementedException();
		}

		public virtual float GetRefreshRate() => 0;

		public virtual void Sleep(TimeSpan duration) => Thread.Sleep(duration);

		public void AddWindow(BaseWindow window)
		{
			if (IsOwnerThread)
			{
				OnWindowAdded(window);
			}

			lock (_lock) _pendingWindows.Add(window);
		}

		public void RemoveWindow(BaseWindow window)
		{
			if (window == null)
			{
				return;
			}

			lock (_lock) _pendingRemovals.Add(window);
		}

		public void RemoveWindow<T>(string uuid = "") where T : BaseWindow
		{
			foreach (BaseWindow window in FindWindows<T>(uuid))
			{
				RemoveWindow(window);
			}
		}

		public void HighlightWindow<T>(string uuid = "") where T : BaseWindow
		{
			foreach (BaseWindow window in FindWindows<T>(uuid))
			{
				window.backendWindow?.FocusWindow();
			}
		}

		public bool IsWindowOpen<T>(string uuid = "") where T : BaseWindow
		{
			return FindWindows<T>(uuid).Count > 0;
		}

		public List<BaseWindow> GetWindows()
		{
			lock (_lock) return [.. _windows];
		}

		protected virtual void OnWindowAdded(BaseWindow window)
		{
			window.Initialize(this, GetBackendWindow());
		}

		protected virtual void OnWindowDestroying(BaseWindow window)
		{
		}

		List<BaseWindow> FindWindows<T>(string uuid) where T : BaseWindow
		{
			lock (_lock)
			{
				return [.. _windows.Concat(_pendingWindows).Where(window => window is T && (window.UUID == uuid || string.IsNullOrEmpty(uuid)))];
			}
		}
	}
}
