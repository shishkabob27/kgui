using SDL;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace KGUI.SDL
{
	public class DesktopBackendWindow : BackendWindow
	{
		private unsafe SDL_Window* _window;
		private SDL_WindowID _windowID;
		private unsafe SDL_Renderer* _sdl3Renderer;
		private unsafe SDL_Texture* _renderTexture;

		string _mTitle = "";

		int _mWidth = 0;
		int _mHeight = 0;

		float _renderScale = 1.0f;
		float _windowScale = 1.0f;

		bool _shown = false;

		unsafe delegate* unmanaged[Cdecl]<SDL_Window*, SDL_Point*, nint, SDL_HitTestResult> _hitTestCallbackDelegate;
		GCHandle _hitTestGCHandle;

		public override uint GetInternalWindowID()
		{
			unsafe
			{
				return (uint)_windowID;
			}
		}

		public float GetRefreshRate()
		{
			unsafe
			{
				return SDLUtils.GetRefreshRate(_window);
			}
		}

		public override void CreateWindow(BaseWindow window, string title, int width, int height, bool resizable, int minimumWidth, int minimumHeight, bool useCustomWindowDecorations, bool isPopupWindow)
		{
			this.Window = window;

			unsafe
			{
				SDL_WindowFlags windowFlags = SDL_WindowFlags.SDL_WINDOW_HIDDEN | SDL_WindowFlags.SDL_WINDOW_INPUT_FOCUS | SDL_WindowFlags.SDL_WINDOW_MOUSE_FOCUS | SDL_WindowFlags.SDL_WINDOW_HIGH_PIXEL_DENSITY;
				if (useCustomWindowDecorations)
				{
					windowFlags |= SDL_WindowFlags.SDL_WINDOW_BORDERLESS | SDL_WindowFlags.SDL_WINDOW_TRANSPARENT;
				}

				if (isPopupWindow)
				{
					windowFlags |= SDL_WindowFlags.SDL_WINDOW_ALWAYS_ON_TOP;
				}

				_mTitle = title;
				_mWidth = width;
				_mHeight = height;

				_window = SDL3.SDL_CreateWindow((Utf8String)title, width, height, windowFlags);

				if (_window == null)
				{
					Console.WriteLine("Failed to create window: " + SDL3.SDL_GetError());
					return;
				}

				this._windowID = SDL3.SDL_GetWindowID(_window);
				SDL3.SDL_StartTextInput(_window);

				_sdl3Renderer = SDL3.SDL_CreateRenderer(_window, (byte*)null);
				if (_sdl3Renderer == null)
				{
					Console.WriteLine("Failed to create renderer: " + SDL3.SDL_GetError());
					return;
				}

				int win_w, pix_w;
				SDL3.SDL_GetWindowSize(_window, &win_w, null);
				SDL3.SDL_GetWindowSizeInPixels(_window, &pix_w, null);
				_windowScale = (float)pix_w / win_w;
				_renderScale = _windowScale;

				RecreateRenderTexture();

				this.Renderer = new SDL3WindowRenderer(_sdl3Renderer, _renderScale);
				if (useCustomWindowDecorations && !isPopupWindow)
				{
					_hitTestCallbackDelegate = &HitTestCallback;
					_hitTestGCHandle = GCHandle.Alloc(this);
					SDL3.SDL_SetWindowHitTest(_window, _hitTestCallbackDelegate, (nint)_hitTestGCHandle);
				}
			}
		}

		[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
		unsafe static SDL_HitTestResult HitTestCallback(SDL_Window* window, SDL_Point* point, nint data)
		{
			if (data == nint.Zero)
				return SDL_HitTestResult.SDL_HITTEST_NORMAL;

			GCHandle handle = GCHandle.FromIntPtr(data);
			DesktopBackendWindow instance = (DesktopBackendWindow)handle.Target!;

			// caption buttons stay normal so clicks reach the window
			return instance.Window.HitTest(point->x, point->y) switch
			{
				WindowHitZone.Drag => SDL_HitTestResult.SDL_HITTEST_DRAGGABLE,
				WindowHitZone.ResizeLeft => SDL_HitTestResult.SDL_HITTEST_RESIZE_LEFT,
				WindowHitZone.ResizeRight => SDL_HitTestResult.SDL_HITTEST_RESIZE_RIGHT,
				WindowHitZone.ResizeTop => SDL_HitTestResult.SDL_HITTEST_RESIZE_TOP,
				WindowHitZone.ResizeBottom => SDL_HitTestResult.SDL_HITTEST_RESIZE_BOTTOM,
				WindowHitZone.ResizeTopLeft => SDL_HitTestResult.SDL_HITTEST_RESIZE_TOPLEFT,
				WindowHitZone.ResizeTopRight => SDL_HitTestResult.SDL_HITTEST_RESIZE_TOPRIGHT,
				WindowHitZone.ResizeBottomLeft => SDL_HitTestResult.SDL_HITTEST_RESIZE_BOTTOMLEFT,
				WindowHitZone.ResizeBottomRight => SDL_HitTestResult.SDL_HITTEST_RESIZE_BOTTOMRIGHT,
				_ => SDL_HitTestResult.SDL_HITTEST_NORMAL
			};
		}

		void RecreateRenderTexture()
		{
			unsafe
			{
				SDL3.SDL_DestroyTexture(_renderTexture);
				
				if (_mWidth <= 0 || _mHeight <= 0) return;

				_renderTexture = SDL3.SDL_CreateTexture(_sdl3Renderer, SDL_PixelFormat.SDL_PIXELFORMAT_RGBA8888, SDL_TextureAccess.SDL_TEXTUREACCESS_TARGET, (int)(_mWidth * _windowScale), (int)(_mHeight * _windowScale));
				if (_renderTexture == null)
				{
					Console.WriteLine("Failed to create render texture: " + SDL3.SDL_GetError());
					return;
				}
				SDL3.SDL_SetTextureScaleMode(_renderTexture, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
			}
		}

		public override void DestroyWindow()
		{
			unsafe
			{
				SDL3.SDL_SetWindowHitTest(_window, null, nint.Zero);
				if (_hitTestGCHandle.IsAllocated)
					_hitTestGCHandle.Free();

				Renderer?.Dispose();
				SDL3.SDL_DestroyRenderer(_sdl3Renderer);
				SDL3.SDL_DestroyWindow(_window);
			}
		}

		public override void MinimizeWindow()
		{
			unsafe
			{
				SDL3.SDL_MinimizeWindow(_window);
			}
		}

		public override void MaximizeWindow()
		{
			unsafe
			{
				if (SDL3.SDL_GetWindowFlags(_window).HasFlag(SDL_WindowFlags.SDL_WINDOW_MAXIMIZED))
					SDL3.SDL_RestoreWindow(_window);
				else
					SDL3.SDL_MaximizeWindow(_window);
			}
		}

		public override void FocusWindow()
		{
			if (!_shown) return; // the first EndDraw shows and raises it
			unsafe
			{
				SDL3.SDL_ShowWindow(_window);
				SDL3.SDL_RaiseWindow(_window);
			}
		}

		public override void HideWindow()
		{
			unsafe
			{
				SDL3.SDL_HideWindow(_window);
			}
		}

		public override void SetWindowResizable(bool resizable, int minimumWidth = 0, int minimumHeight = 0)
		{
			unsafe
			{
				SDL3.SDL_SetWindowResizable(_window, resizable);
				if (!resizable) return;
				if (minimumWidth > 0 && minimumHeight > 0)
				{
					SDL3.SDL_SetWindowMinimumSize(_window, minimumWidth, minimumHeight);
				}
			}
		}

		public override void SetWindowPosition(int x, int y)
		{
			unsafe
			{
				SDL3.SDL_SetWindowPosition(_window, x, y);
			}
		}

		public override void SetWindowPositionCentered()
		{
			unsafe
			{
				SDL3.SDL_SetWindowPosition(_window, (int)SDL3.SDL_WINDOWPOS_CENTERED, (int)SDL3.SDL_WINDOWPOS_CENTERED);
			}
		}

		public override void GetWindowPosition(out int x, out int y)
		{
			int _x, _y;
			unsafe
			{
				SDL3.SDL_GetWindowPosition(_window, &_x, &_y);
			}
			x = _x;
			y = _y;
		}


		public override void SetWindowSize(int width, int height, bool UpdateWindow = true)
		{
			unsafe
			{
				if (UpdateWindow) SDL3.SDL_SetWindowSize(_window, width, height);
				_mWidth = width;
				_mHeight = height;
			}

			RecreateRenderTexture();
		}

		public override string GetTitle()
		{
			return _mTitle;
		}

		public override void SetTitle(string title)
		{
			_mTitle = title;
			unsafe
			{
				SDL3.SDL_SetWindowTitle(_window, (Utf8String)title);
			}
		}

		public override void SetWindowOpacity(float opacity)
		{
			unsafe
			{
				SDL3.SDL_SetWindowOpacity(_window, opacity);
			}
		}

		public override void BeginDraw()
		{
			unsafe
			{
				//ensure renderer targets the window
				SDL3.SDL_SetRenderTarget(_sdl3Renderer, _renderTexture);

				//set clear color and clear renderer
				SDL3.SDL_SetRenderDrawColor(_sdl3Renderer, 0, 0, 0, 0);
				SDL3.SDL_RenderClear(_sdl3Renderer);
			}
		}

		public override void EndDraw()
		{
			unsafe
			{
				SDL3.SDL_SetRenderScale(_sdl3Renderer, 1.0f, 1.0f);
				SDL3.SDL_SetRenderTarget(_sdl3Renderer, null);

				SDL3.SDL_RenderTexture(_sdl3Renderer, _renderTexture, null, null);

				// show right before the first present, so the first thing on screen is a drawn frame
				if (!_shown)
				{
					_shown = true;
					SDL3.SDL_ShowWindow(_window);
					SDL3.SDL_RaiseWindow(_window);
				}

				SDL3.SDL_RenderPresent(_sdl3Renderer);
			}
		}

		public override int GetWindowWidth()
		{
			return _mWidth;
		}

		public override int GetWindowHeight()
		{
			return _mHeight;
		}
	}
}