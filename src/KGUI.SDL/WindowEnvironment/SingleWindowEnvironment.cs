using SDL;

namespace KGUI.SDL
{
	public class SingleWindowEnvironment : WindowEnvironment
	{
		unsafe SDL_Window* _window;
		unsafe SDL_Renderer* _renderer;

		SDL_WindowID _windowID = 0;

		int envWidth = 1280;
		int envHeight = 720;

		int _mouseX = 0;
		int _mouseY = 0;

		BaseWindow? _focusedWindow = null;

		readonly WindowDragResize _dragResize = new();

		public SingleWindowEnvironment()
		{
			SDL3.SDL_SetHint((Utf8String)"SDL_MOUSE_FOCUS_CLICKTHROUGH", (Utf8String)"1");
			SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_EVENTS);
			SDL3_ttf.TTF_Init();
			SDLUtils.InstallClipboard();

			string title = "Single Window";
			//attempt to get title executable name
			string executableName = Path.GetFileNameWithoutExtension(System.Diagnostics.Process.GetCurrentProcess().MainModule?.ModuleName ?? "");
			if (!string.IsNullOrEmpty(executableName))
			{
				title = executableName;
			}
			
			unsafe
			{
				_window = SDL3.SDL_CreateWindow(title, envWidth, envHeight, SDL_WindowFlags.SDL_WINDOW_INPUT_FOCUS | SDL_WindowFlags.SDL_WINDOW_RESIZABLE);
				_renderer = SDL3.SDL_CreateRenderer(_window, (byte*)null);
				_windowID = SDL3.SDL_GetWindowID(_window);
				SDL3.SDL_StartTextInput(_window);
			}

			SDLEventsUtils.SubscribeToEvents(HandleEvent);
		}

		public override BackendWindow GetBackendWindow()
		{
			unsafe
			{
				return new SingleWindowBackendWindow { _sdl3Renderer = _renderer, Renderer = new SDL3WindowRenderer(_renderer, 1.0f) };
			}
		}

		public override float GetRefreshRate()
		{
			unsafe
			{
				return SDLUtils.GetRefreshRate(_window);
			}
		}

		public override void Sleep(TimeSpan duration) => SDLUtils.Sleep(duration);

		protected override void OnWindowAdded(BaseWindow window)
		{
			window.useCustomWindowDecorations = true;
			base.OnWindowAdded(window);
			_focusedWindow = window;
		}

		protected override void OnWindowDestroying(BaseWindow window)
		{
			base.OnWindowDestroying(window);

			if (_dragResize.Window == window) _dragResize.End();
			if (_focusedWindow == window) _focusedWindow = _windows.LastOrDefault(w => w != null && w != window);
		}

		bool _closing = false;
		bool _closed = false;

		public void CloseEnvironment()
		{
			if (_closing) return;
			_closing = true;

			foreach (BaseWindow window in _windows)
			{
				if (window == null) continue;
				RemoveWindow(window);
			}
		}

		void DestroyEnvironment()
		{
			_closed = true;
			SDLEventsUtils.UnsubscribeFromEvents(HandleEvent);

			unsafe
			{
				SDL3.SDL_DestroyRenderer(_renderer);
				SDL3.SDL_DestroyWindow(_window);
			}
		}

		public override void Update(float deltaTime)
		{
			if (_closed) return;

			base.Update(deltaTime);

			if (_closing && GetWindows().Count == 0)
			{
				DestroyEnvironment();
				return;
			}

			SDLEventsUtils.ProcessEvents();

			foreach (BaseWindow window in _windows)
			{
				if (window == null) continue;
				window.backendWindow.GetWindowPosition(out int windowX, out int windowY);

				if (window != _focusedWindow)
				{
					window.OnMouseButtonStateChanged(1, false);
					window.OnMouseButtonStateChanged(3, false);
				}

				if (windowX == (int)SDL3.SDL_WINDOWPOS_CENTERED && windowY == (int)SDL3.SDL_WINDOWPOS_CENTERED)
				{
					int newX = envWidth / 2 - (window.backendWindow.GetWindowWidth() / 2);
					int newY = envHeight / 2 - (window.backendWindow.GetWindowHeight() / 2);
					window.backendWindow.SetWindowPosition(newX, newY);
				}
			}
		}

		BaseWindow? GetTopMostWindow(int x, int y)
		{
			for (int i = _windows.Count - 1; i >= 0; i--)
			{
				if (_windows[i] == null || _windows[i].backendWindow == null) continue;
				//
				BaseWindow window = _windows[i];
				window.backendWindow.GetWindowPosition(out int windowX, out int windowY);
				if (x >= windowX && x <= windowX + window.backendWindow.GetWindowWidth() && y >= windowY && y <= windowY + window.backendWindow.GetWindowHeight())
				{
					return window;
				}
			}
			return null;
		}

		private void HandleEvent(SDL_Event e)
		{
			if ((uint)e.window.windowID != (uint)_windowID) return;

			unsafe
			{
				if (e.Type == SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN || e.Type == SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP)
				{
					_mouseX = (int)e.button.x;
					_mouseY = (int)e.button.y;
				}

				BaseWindow? mMouseOverWindow = null;
				for (int i = _windows.Count - 1; i >= 0; i--)
				{
					if (_windows[i] == null) continue;
					BaseWindow window = _windows[i];
					window.backendWindow.GetWindowPosition(out int x, out int y);
					if (_mouseX >= x && _mouseX <= x + window.backendWindow.GetWindowWidth() && _mouseY >= y && _mouseY <= y + window.backendWindow.GetWindowHeight())
					{
						mMouseOverWindow = window;
						break;
					}
				}


				switch (e.Type)
				{
					case SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED:
						CloseEnvironment();
						break;

					case SDL_EventType.SDL_EVENT_WINDOW_RESIZED:
						envWidth = (int)e.window.data1;
						envHeight = (int)e.window.data2;
						break;

					case SDL_EventType.SDL_EVENT_MOUSE_MOTION:
					{
						_mouseX = (int)e.motion.x;
						_mouseY = (int)e.motion.y;

						BaseWindow? topMostWindow = GetTopMostWindow(_mouseX, _mouseY);
						if (topMostWindow != null)
						{
							topMostWindow.backendWindow.GetWindowPosition(out int x, out int y);
							int relX = _mouseX - x;
							int relY = _mouseY - y;
							topMostWindow.OnMouseMotion(relX, relY);
						}

						_dragResize.Move(_mouseX, _mouseY);
						break;
					}
					case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN:
						if (mMouseOverWindow != _focusedWindow && mMouseOverWindow != null)
						{
							_focusedWindow = mMouseOverWindow;

							lock (_lock)
							{
								_windows.Remove(_focusedWindow);
								_windows.Add(_focusedWindow);
							}
						}

						if (_focusedWindow != null)
						{
							_focusedWindow.backendWindow.GetWindowPosition(out int windowX, out int windowY);
							int relX = _mouseX - windowX;
							int relY = _mouseY - windowY;
							_focusedWindow.OnMouseMotion(relX, relY);

							if (e.button.button == 1) _dragResize.Begin(_focusedWindow, _mouseX, _mouseY);

							_focusedWindow.OnMouseButtonStateChanged((int)e.button.button, true);
						}
						break;
					case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP:
						if (_focusedWindow != null)
						{
							if (e.button.button == 1) _dragResize.End();

							_focusedWindow.backendWindow.GetWindowPosition(out int windowX, out int windowY);
							int relX = _mouseX - windowX;
							int relY = _mouseY - windowY;
							_focusedWindow.OnMouseMotion(relX, relY);
							_focusedWindow.OnMouseButtonStateChanged((int)e.button.button, false);
							_focusedWindow.OnMouseUp(relX, relY, (int)e.button.button);
						}
						break;
					case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
					{
						BaseWindow? topMostWindow = GetTopMostWindow(_mouseX, _mouseY);
						topMostWindow?.OnMouseScroll(e.wheel.integer_x, e.wheel.integer_y);
						break;
					}
					case SDL_EventType.SDL_EVENT_KEY_DOWN:
						_focusedWindow?.OnKeyDown(SDLUtils.KeyCodeToKGUIKeyCode(e.key.key), SDLUtils.KeyModifierToKGUIKeyModifier(e.key.mod));
						break;
					case SDL_EventType.SDL_EVENT_KEY_UP:
						_focusedWindow?.OnKeyUp(SDLUtils.KeyCodeToKGUIKeyCode(e.key.key), SDLUtils.KeyModifierToKGUIKeyModifier(e.key.mod));
						break;
					case SDL_EventType.SDL_EVENT_TEXT_INPUT:
						_focusedWindow?.OnTextInput(SDLUtils.TextInputToString(e.text));
						break;
				}
			}
		}

		public override void Draw()
		{
			if (_closed) return;

			unsafe
			{
				SDL3.SDL_SetRenderTarget(_renderer, null);
				SDL3.SDL_SetRenderDrawColor(_renderer, 0, 0, 0, 255);
				SDL3.SDL_RenderClear(_renderer);
			}

			base.Draw();

			unsafe
			{
				SDL3.SDL_RenderPresent(_renderer);
			}
		}
	}
}