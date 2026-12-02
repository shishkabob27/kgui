using SDL;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;

namespace KGUI.SDL
{
	public class SDL3WindowRenderer : WindowRenderer
	{
		public unsafe SDL_Renderer* renderer;
		public unsafe SDL_Texture* renderTexture;

		private Dictionary<string, nint> _textures = [];

		private Dictionary<string, nint> _fonts = [];
		private Dictionary<string, float> _fontScales = [];
		private HashSet<string> _pixelFonts = [];

		private Dictionary<string, GCHandle> _fontDataHandles = [];

		private readonly TextTextureCache _textCache;

		private float _renderScale;

		public unsafe SDL3WindowRenderer(SDL_Renderer* renderer, float renderScale)
		{
			this.renderer = renderer;
			_textCache = new TextTextureCache(texture => SDL3.SDL_DestroyTexture((SDL_Texture*)texture));

			_renderScale = renderScale;
			ResetRenderScale();
		}

		void ClearRenderScale()
		{
			unsafe
			{
				SDL3.SDL_SetRenderScale(renderer, 1.0f, 1.0f);
			}
		}

		void ResetRenderScale()
		{
			unsafe
			{
				SDL3.SDL_SetRenderScale(renderer, _renderScale, _renderScale);
			}
		}

		public override void RenderPoint(int x, int y, Color color)
		{
			ResetRenderScale();
			unsafe
			{
				SDL3.SDL_SetRenderDrawColor(renderer, color.R, color.G, color.B, color.A);
				SDL3.SDL_RenderPoint(renderer, x, y);
			}
		}

		public override void RenderLine(int x1, int y1, int x2, int y2, Color color)
		{
			ResetRenderScale();
			unsafe
			{
				SDL3.SDL_SetRenderDrawColor(renderer, color.R, color.G, color.B, 255);
				SDL3.SDL_RenderLine(renderer, x1, y1, x2, y2);
			}
		}
		public override void RenderBox(int x, int y, int width, int height, Color color)
		{
			ResetRenderScale();
			unsafe
			{
				SDL3.SDL_SetRenderDrawColor(renderer, color.R, color.G, color.B, 255);
				SDL_FRect rect = new SDL_FRect { x = x, y = y, w = width, h = height };
				SDL3.SDL_RenderFillRect(renderer, &rect);
			}
		}
		public override void RenderBoxBorder(int x, int y, int width, int height, Color color)
		{
			ResetRenderScale();
			unsafe
			{
				SDL3.SDL_SetRenderDrawColor(renderer, color.R, color.G, color.B, 255);
				SDL3.SDL_RenderLine(renderer, x, y, x + width - 1, y); // top
				SDL3.SDL_RenderLine(renderer, x, y + 1, x, y + height - 1); // left
				SDL3.SDL_RenderLine(renderer, x + width - 1, y + 1, x + width - 1, y + height - 1); // right
				SDL3.SDL_RenderLine(renderer, x + 1, y + height - 1, x + width - 1, y + height - 1); // bottom
			}
		}

		private static unsafe SDL_Surface* LoadSurface(string texturePath)
		{
			if (!texturePath.StartsWith("assembly:"))
			{
				return SDL3_image.IMG_Load(Assets.GetAssetPath(texturePath));
			}

			using Stream? stream = Assets.GetAssetStream(texturePath);
			if (stream == null) return null;

			using var ms = new MemoryStream();
			stream.CopyTo(ms);
			byte[] data = ms.ToArray();

			string type = Path.GetExtension(texturePath).TrimStart('.').ToUpperInvariant();
			fixed (byte* ptr = data)
			{
				SDL_IOStream* io = SDL3.SDL_IOFromConstMem((nint)ptr, (nuint)data.Length);
				return SDL3_image.IMG_LoadTyped_IO(io, true, type);
			}
		}

		private unsafe SDL_Texture* GetOrLoadTexture(string texturePath)
		{
			if (!_textures.TryGetValue(texturePath, out nint texturePtr))
			{
				SDL_Surface* surface = LoadSurface(texturePath);
				if (surface == null)
				{
					Console.WriteLine($"SDL3WindowRenderer: failed to load texture {texturePath}");
					_textures[texturePath] = 0; // cache the failure so we don't retry every frame
					return null;
				}
				SDL_Texture* newTexture = SDL3.SDL_CreateTextureFromSurface(renderer, surface);
				SDL3.SDL_DestroySurface(surface);
				texturePtr = (nint)newTexture;
				_textures[texturePath] = texturePtr;
			}
			return (SDL_Texture*)texturePtr;
		}

		public override void DrawTexture(string texturePath, int x, int y)
		{
			ResetRenderScale();
			unsafe
			{
				SDL_Texture* texture = GetOrLoadTexture(texturePath);
				float width, height;
				SDL3.SDL_GetTextureSize(texture, &width, &height);
				SDL_FRect destRect = new SDL_FRect { x = x, y = y, w = width, h = height };
				SDL3.SDL_RenderTexture(renderer, texture, null, &destRect);
			}
		}

		public override void DrawTextureRect(string texturePath, int x, int y, int width, int height)
		{
			ResetRenderScale();
			SDL_FRect destRect = new SDL_FRect { x = x, y = y, w = width, h = height };
			unsafe
			{
				SDL3.SDL_RenderTexture(renderer, GetOrLoadTexture(texturePath), null, &destRect);
			}
		}

		public override void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom, float scale)
		{
			ResetRenderScale();
			SDL_FRect destRect = new SDL_FRect { x = x, y = y, w = width, h = height };

			unsafe
			{
				SDL3.SDL_RenderTexture9Grid(renderer, GetOrLoadTexture(texturePath), null, left, right, top, bottom, scale, &destRect);
			}
		}

		public override void DrawTextureSheet(string texturePath, int x, int y, int indexX, int indexY, int cellWidth, int cellHeight)
		{
			ResetRenderScale();
			unsafe
			{
				SDL_Texture* texture = GetOrLoadTexture(texturePath);
				float width, height;
				SDL3.SDL_GetTextureSize(texture, &width, &height);

				SDL_FRect sourceRect = new SDL_FRect { x = indexX * cellWidth, y = indexY * cellHeight, w = cellWidth, h = cellHeight };
				SDL_FRect destRect = new SDL_FRect { x = x, y = y, w = cellWidth, h = cellHeight };

				SDL3.SDL_RenderTexture(renderer, texture, &sourceRect, &destRect);
			}
		}

		public override Vector2 GetTextureSize(string texturePath)
		{
			unsafe
			{
				SDL_Texture* texture = GetOrLoadTexture(texturePath);
				float width, height;
				SDL3.SDL_GetTextureSize(texture, &width, &height);
				return new Vector2(width, height);
			}
		}

		public override Rect GetClipRect()
		{
			return TryGetClipRect() ?? new Rect(0, 0, 0, 0);
		}

		public override void SetClipRect(Rect? rect)
		{
			unsafe
			{
				if (rect == null)
				{
					SDL3.SDL_SetRenderClipRect(renderer, null);
					return;
				}

				SDL_Rect clipRect = new SDL_Rect { x = rect.Value.X, y = rect.Value.Y, w = rect.Value.W, h = rect.Value.H };
				SDL3.SDL_SetRenderClipRect(renderer, &clipRect);
			}
		}

		private unsafe nint GetOrLoadFontDataPtr(string assetPath, out nuint dataLength)
		{
			if (!_fontDataHandles.TryGetValue(assetPath, out GCHandle handle))
			{
				Stream? stream = Assets.GetAssetStream(assetPath);
				if (stream == null)
				{
					dataLength = 0;
					return 0;
				}

				using (stream)
				{
					byte[] buffer = new byte[(int)stream.Length];
					stream.ReadExactly(buffer);
					handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
					_fontDataHandles[assetPath] = handle;
				}
			}

			var pinnedBuffer = (byte[])handle.Target!;
			dataLength = (nuint)pinnedBuffer.Length;
			return handle.AddrOfPinnedObject();
		}

		private unsafe TTF_Font* GetOrLoadFont(string fontName)
		{
			//get font from styles manager
			StylesManager.FontFace? font = StylesManager.Instance.GetFontFace(fontName);
			if (font == null)
			{
				return null;
			}

			//load font if not already loaded
			if (!_fonts.TryGetValue(fontName, out nint fontPtr))
			{
				nint fontDataPtr = GetOrLoadFontDataPtr(font.Value.Path, out nuint dataLength);
				if (fontDataPtr == 0)
				{
					Console.WriteLine($"Failed to load font {fontName}, unable to get font file");
					return null;
				}

				SDL_IOStream* ioStream = SDL3.SDL_IOFromConstMem(fontDataPtr, dataLength);
				float fontScale = font.Value.Antialias ? _renderScale : 1f;
				TTF_Font* newFont = SDL3_ttf.TTF_OpenFontIO(ioStream, true, font.Value.Size * fontScale);
				if (newFont == null)
				{
					Console.WriteLine($"Failed to load font {fontName}, unable to open font");
					return null;
				}

				TTF_FontStyleFlags style = TTF_FontStyleFlags.TTF_STYLE_NORMAL;
				if (font.Value.SyntheticStyle.HasFlag(TextStyle.Bold)) style |= TTF_FontStyleFlags.TTF_STYLE_BOLD;
				if (font.Value.SyntheticStyle.HasFlag(TextStyle.Italic)) style |= TTF_FontStyleFlags.TTF_STYLE_ITALIC;
				if (style != TTF_FontStyleFlags.TTF_STYLE_NORMAL) SDL3_ttf.TTF_SetFontStyle(newFont, style);

				if (!font.Value.Antialias)
				{
					SDL3_ttf.TTF_SetFontHinting(newFont, TTF_HintingFlags.TTF_HINTING_MONO);
					_pixelFonts.Add(fontName);
				}

				fontPtr = (nint)newFont;
				_fonts[fontName] = fontPtr;
				_fontScales[fontName] = fontScale;
			}
			
			return (TTF_Font*)fontPtr;
		}

		public override void DrawText(string fontName, string text, int x, int y, Color color)
		{
			if (text.Length == 0) return;

			TextTextureCache.Key key = new(fontName, text, color.ToArgb());
			if (!_textCache.TryGet(key, out TextTextureCache.Entry entry))
			{
				entry = RenderTextTexture(fontName, text, color);
				if (entry.Texture == 0) return; // not cached, so a font loaded later still shows up
				_textCache.Add(key, entry);
			}

			ClearRenderScale();
			Rect? savedClipRect = TryGetClipRect();
			try
			{
				if (savedClipRect != null)
				{
					Rect extendedClipRect = new Rect((int)(savedClipRect.Value.X * _renderScale), (int)(savedClipRect.Value.Y * _renderScale), (int)(savedClipRect.Value.W * _renderScale), (int)(savedClipRect.Value.H * _renderScale));
					SetClipRect(extendedClipRect);
				}
				unsafe
				{
					SDL_FRect destRect = new SDL_FRect { x = x * _renderScale, y = y * _renderScale, w = entry.Width, h = entry.Height };
					SDL3.SDL_RenderTexture(renderer, (SDL_Texture*)entry.Texture, null, &destRect);
				}
			}
			finally
			{
				RestoreClipRect(savedClipRect);
				ResetRenderScale();
			}
		}

		unsafe TextTextureCache.Entry RenderTextTexture(string fontName, string text, Color color)
		{
			TTF_Font* font = GetOrLoadFont(fontName);
			if (font == null) return default;

			bool pixelFont = _pixelFonts.Contains(fontName);
			SDL_Color fgColor = new SDL_Color { r = color.R, g = color.G, b = color.B, a = color.A };
			SDL_Surface* surface = pixelFont
				? SDL3_ttf.TTF_RenderText_Solid(font, (Utf8String)text, 0, fgColor)
				: SDL3_ttf.TTF_RenderText_Blended(font, (Utf8String)text, 0, fgColor);
			if (surface == null) return default;

			SDL_Texture* texture = SDL3.SDL_CreateTextureFromSurface(renderer, surface);
			// Entries are in device pixels; pixel fonts were rasterised at 1x.
			float upscale = _renderScale / _fontScales[fontName];
			if (pixelFont) SDL3.SDL_SetTextureScaleMode(texture, SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
			TextTextureCache.Entry entry = new((nint)texture, (int)MathF.Round(surface->w * upscale), (int)MathF.Round(surface->h * upscale));
			SDL3.SDL_DestroySurface(surface);
			return entry;
		}

		public override void EndFrame()
		{
			_textCache.EndFrame();
		}

		public override void Dispose()
		{
			unsafe
			{
				_textCache.Clear();
				foreach (nint texture in _textures.Values) SDL3.SDL_DestroyTexture((SDL_Texture*)texture);
				// close fonts before unpinning: each font reads straight from its pinned buffer
				foreach (nint font in _fonts.Values) SDL3_ttf.TTF_CloseFont((TTF_Font*)font);
				foreach (GCHandle handle in _fontDataHandles.Values) handle.Free();
			}
			_textures.Clear();
			_fonts.Clear();
			_fontScales.Clear();
			_pixelFonts.Clear();
			_fontDataHandles.Clear();
		}

		unsafe Rect? TryGetClipRect()
		{
			if (!SDL3.SDL_RenderClipEnabled(renderer))
			{
				return null;
			}

			SDL_Rect clipRect;
			if (!SDL3.SDL_GetRenderClipRect(renderer, &clipRect))
			{
				return null;
			}

			return new Rect(clipRect.x, clipRect.y, clipRect.w, clipRect.h);
		}

		void RestoreClipRect(Rect? clipRect)
		{
			SetClipRect(clipRect);
		}

		public override int MeasureTextHeight(string fontName, string text)
		{
			unsafe
			{
				TTF_Font* font = GetOrLoadFont(fontName);
				if (font == null) return 0;
				int height;
				SDL3_ttf.TTF_GetStringSize(font, (Utf8String)text, 0, null, &height);
				return (int)(height / _fontScales[fontName]);
			}
		}

		public override int MeasureTextWidth(string fontName, string text)
		{
			unsafe
			{
				TTF_Font* font = GetOrLoadFont(fontName);
				if (font == null) return 0;
				int width;
				SDL3_ttf.TTF_GetStringSize(font, (Utf8String)text, 0, &width, null);
				return (int)(width / _fontScales[fontName]);
			}
		}
	}
}