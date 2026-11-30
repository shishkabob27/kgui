using SDL;

namespace KGUI.SDL
{
	public class SingleWindowBackendWindow : BackendWindow
	{
		public uint _windowID = 0;
		string _mTitle = "";

		int _mWidth = 0;
		int _mHeight = 0;

		int _x = 0;
		int _y = 0;

		float _windowOpacity = 1.0f;

		private bool _resizable = false;
		private int _minimumWidth = 0;
		private int _minimumHeight = 0;
		public bool Resizable { get { return _resizable; } }

		public unsafe SDL_Renderer* _sdl3Renderer;
		public unsafe SDL_Texture* RenderTexture;

		public override uint GetInternalWindowID()
		{
			return _windowID;
		}

		public override void CreateWindow(BaseWindow window, string title, int width, int height, bool resizable, int minimumWidth, int minimumHeight, bool useCustomWindowDecorations, bool isPopupWindow)
		{
			this.Window = window;

			_mTitle = title;
			_mWidth = width;
			_mHeight = height;

			_minimumWidth = minimumWidth;
			_minimumHeight = minimumHeight;

			EnsureRenderTexture();
		}

		public override void DestroyWindow()
		{
			Renderer?.Dispose();
			unsafe
			{
				if (RenderTexture != null) SDL3.SDL_DestroyTexture(RenderTexture);
				RenderTexture = null;
			}
		}

		// Inner windows have no OS window, so these are no-ops.
		public override void MinimizeWindow() { }
		public override void MaximizeWindow() { }
		public override void FocusWindow() { }
		public override void HideWindow() { }

		public override void SetWindowResizable(bool resizable, int minimumWidth = 0, int minimumHeight = 0)
		{
			_resizable = resizable;
		}

		public override void SetWindowPosition(int x, int y)
		{
			_x = x;
			_y = y;
		}

		public override void SetWindowPositionCentered()
		{
			_x = (int)SDL3.SDL_WINDOWPOS_CENTERED;
			_y = (int)SDL3.SDL_WINDOWPOS_CENTERED;
		}

		public override void GetWindowPosition(out int x, out int y)
		{
			x = _x;
			y = _y;
		}

		public void EnsureRenderTexture()
		{
			unsafe
			{
				if (_sdl3Renderer == null) return;

				if (RenderTexture != null)
				{
					SDL3.SDL_DestroyTexture(RenderTexture);
					RenderTexture = null;
				}

				if (_mWidth <= 0 || _mHeight <= 0) return;

				RenderTexture = SDL3.SDL_CreateTexture(_sdl3Renderer, SDL_PixelFormat.SDL_PIXELFORMAT_RGBA8888, SDL_TextureAccess.SDL_TEXTUREACCESS_TARGET, _mWidth, _mHeight);
				if (RenderTexture == null)
				{
					Console.WriteLine("SingleWindowBackendWindow: failed to create render texture: " + SDL3.SDL_GetError());
					return;
				}

				SDL3.SDL_SetTextureScaleMode(RenderTexture, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
			}
		}

		public override void SetWindowSize(int width, int height, bool UpdateWindow = true)
		{
			_mWidth = width;
			_mHeight = height;
			EnsureRenderTexture();
		}

		public override string GetTitle()
		{
			return _mTitle;
		}

		public override void SetTitle(string title)
		{
			_mTitle = title;
		}

		public override void SetWindowOpacity(float opacity)
		{
			_windowOpacity = opacity;
		}

		public override void BeginDraw()
		{
			unsafe
			{
				if (RenderTexture == null) return;

				SDL3.SDL_SetRenderTarget(_sdl3Renderer, RenderTexture);
				SDL3.SDL_SetRenderClipRect(_sdl3Renderer, null);
				SDL3.SDL_SetRenderDrawBlendMode(_sdl3Renderer, SDL_BlendMode.SDL_BLENDMODE_NONE);
				SDL3.SDL_SetRenderDrawColor(_sdl3Renderer, 0, 0, 0, 0);
				SDL3.SDL_RenderClear(_sdl3Renderer);
				SDL3.SDL_SetRenderDrawBlendMode(_sdl3Renderer, SDL_BlendMode.SDL_BLENDMODE_BLEND);
			}
		}

		public override void EndDraw()
		{
			unsafe
			{
				if (RenderTexture == null) return;

				SDL3.SDL_SetRenderScale(_sdl3Renderer, 1.0f, 1.0f);
				SDL3.SDL_SetRenderTarget(_sdl3Renderer, null);

				GetWindowPosition(out int x, out int y);
				SDL_FRect dest = new() { x = x, y = y, w = _mWidth, h = _mHeight };

				byte alpha = (byte)(Window.windowOpacity * 255);
				if (alpha >= 255)
				{
					SDL3.SDL_SetTextureBlendMode(RenderTexture, SDL_BlendMode.SDL_BLENDMODE_NONE);
					SDL3.SDL_SetTextureAlphaMod(RenderTexture, 255);
				}
				else
				{
					SDL3.SDL_SetTextureBlendMode(RenderTexture, SDL_BlendMode.SDL_BLENDMODE_BLEND);
					SDL3.SDL_SetTextureAlphaMod(RenderTexture, alpha);
				}

				SDL3.SDL_RenderTexture(_sdl3Renderer, RenderTexture, null, &dest);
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