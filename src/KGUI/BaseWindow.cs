using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace KGUI
{
	public class BaseWindow
	{
		public WindowEnvironment windowEnvironment;
		public BackendWindow backendWindow;

		public string UUID = ""; //used to determine if the window is the same as another window

		private bool _initialized = false;

		public UIPanel panel;

		[XmlAttribute("title", typeof(string))]
		public string titleDefinition = "";

		[XmlAttribute("width", typeof(int))]
		public int widthDefinition;

		[XmlAttribute("height", typeof(int))]
		public int heightDefinition;

		[XmlAttribute("resizable", typeof(bool))]
		public bool resizableDefinition;

		[XmlAttribute("minimumWidth", typeof(int))]
		public int minimumWidthDefinition;

		[XmlAttribute("minimumHeight", typeof(int))]
		public int minimumHeightDefinition;

		public bool MouseFocus = true;
		public bool KeyboardFocus = true;

		public virtual bool isPopupWindow { get { return false; } }

		private bool accountForWindowDecorations = true;

		public bool useCustomWindowDecorations = StylesManager.Instance.GetSetting("custom_window_decorations");

		private bool fadeWindow = StylesManager.Instance.GetSetting("fade_window");
		public bool isFadingIn = true;
		public bool isFadingOut = false;
		public float windowOpacity = 0.0f;
		int updateCount = 0;

		//DEBUG
#if DEBUG
		double updateFrameTime = 0;
		double drawFrameTime = 0;
		bool debugFrameTime = false;
#endif

		public WindowChrome Chrome { get { return StylesManager.Instance.chrome; } }

		WindowChrome.Insets ContentInsets { get { return isPopupWindow ? Chrome.PopupContent : Chrome.Content; } }

		public BaseWindow(string uuid)
		{
			this.UUID = uuid;
		}

		public void Initialize(WindowEnvironment windowEnv, BackendWindow backendWindow)
		{
			this.windowEnvironment = windowEnv;
			this.backendWindow = backendWindow;


			panel = new UIPanel(this);
			XmlNode rootNode = LoadLayout(Assets.GetAssetPath("resource/windows/" + GetType().Name + ".xml"));

			int initialWidth = widthDefinition;
			int initialHeight = heightDefinition;
			if (accountForWindowDecorations && useCustomWindowDecorations)
			{
				initialWidth += ContentInsets.Left + ContentInsets.Right;
				initialHeight += ContentInsets.Top + ContentInsets.Bottom;
			}

			backendWindow.CreateWindow(this, titleDefinition, initialWidth, initialHeight, resizableDefinition, minimumWidthDefinition, minimumHeightDefinition, useCustomWindowDecorations, isPopupWindow);

			backendWindow.SetWindowPositionCentered();

			if (fadeWindow)
			{
				backendWindow.SetWindowOpacity(0.0f);
			}
			else
			{
				windowOpacity = 1.0f;
			}

			backendWindow.SetWindowResizable(resizableDefinition, minimumWidthDefinition, minimumHeightDefinition);

			panel.LoadLayout(rootNode);

			_initialized = true;

			PostInitialize();
		}

		public virtual void PostInitialize()
		{
		}

		public XmlNode LoadLayout(string layoutPath)
		{
			if (!File.Exists(layoutPath))
			{
				throw new Exception("Failed to load layout: " + layoutPath + " does not exist");
			}

			XmlDocument xmlDocument = new LineInfoXmlDocument();
			using (XmlReader reader = XmlReader.Create(layoutPath))
			{
				xmlDocument.Load(reader);
			}
			if (xmlDocument.DocumentElement == null) throw new LayoutException("Failed to load layout: " + layoutPath + " has no root element");
			XmlNode rootNode = xmlDocument.DocumentElement;
			if (rootNode.Name != GetType().Name) throw LayoutException.At(rootNode, "Root element is '" + rootNode.Name + "' but the window class is '" + GetType().Name + "'");

			//apply attributes to this window
			if (rootNode.Attributes != null)
			{
				foreach (XmlAttribute attribute in rootNode.Attributes)
				{
					XmlAttributeBinder.Bind(this, attribute);
				}
			}

			return rootNode;
		}

		public virtual void Update(float deltaTime)
		{
			UpdateFade(deltaTime);

#if DEBUG
			System.Diagnostics.Stopwatch? watch = null;
			if (debugFrameTime)
				watch = System.Diagnostics.Stopwatch.StartNew();
#endif

			panel.Update(deltaTime);

#if DEBUG
			if (debugFrameTime)
			{
				watch?.Stop();
				updateFrameTime = watch?.Elapsed.TotalMilliseconds ?? 0;
			}
#endif
		}

		void UpdateFade(float deltaTime)
		{
			const float FADE_SPEED = 8.0f;
			if (updateCount < 3 && fadeWindow) { updateCount++; return; }
			if (isFadingIn)
			{
				windowOpacity += deltaTime * FADE_SPEED;
				if (windowOpacity >= 1.0f || isPopupWindow || !fadeWindow)
				{
					isFadingIn = false;
					windowOpacity = 1.0f;
					backendWindow.FocusWindow();
				}
			}
			else if (isFadingOut)
			{
				windowOpacity -= deltaTime * FADE_SPEED;
				if (windowOpacity <= 0.0f || isPopupWindow || !fadeWindow)
				{
					isFadingOut = false;
					windowOpacity = 0.0f;
				}
			}

			if (fadeWindow) backendWindow?.SetWindowOpacity(windowOpacity);
		}

		public virtual void PreDraw()
		{
			if (!_initialized) return;

			backendWindow.BeginDraw();

			backendWindow.Renderer.SetClipRect(null);

			//background
			backendWindow.Renderer.RenderBox(0, 0, backendWindow.GetWindowWidth(), backendWindow.GetWindowHeight(), StylesManager.Instance.GetColor("WindowBG"));

			if (useCustomWindowDecorations)
			{
				DrawWindowDecorations();
			}

#if DEBUG
			System.Diagnostics.Stopwatch? watch = null;
			if (debugFrameTime)
				watch = System.Diagnostics.Stopwatch.StartNew();
#endif

			panel.Draw();
#if DEBUG
			if (debugFrameTime)
			{
				watch?.Stop();
				drawFrameTime = watch?.Elapsed.TotalMilliseconds ?? 0;
			}
#endif
		}

		void DrawWindowDecorations()
		{
			backendWindow.Renderer.SetClipRect(null);

			int windowWidth = backendWindow.GetWindowWidth();
			int windowHeight = backendWindow.GetWindowHeight();

			new WindowChromeTarget(backendWindow.Renderer, 0, 0, windowWidth, windowHeight).Execute(Chrome.Frame);

			string titleToDraw = backendWindow.GetTitle();
#if DEBUG
			if (debugFrameTime)
				titleToDraw += $" - {updateFrameTime.ToString("F2")} ms , {drawFrameTime.ToString("F2")} ms";
#endif

			Rect titleRect = Chrome.ResolveTitleRect(windowWidth, windowHeight, resizableDefinition);
			if (!string.IsNullOrEmpty(titleToDraw) && titleRect.W > 0)
			{
				int textHeight = backendWindow.Renderer.MeasureTextHeight(Chrome.Title.Font, titleToDraw);
				int titleY = titleRect.Y + Math.Max(0, (titleRect.H - textHeight) / 2);

				backendWindow.Renderer.SetClipRect(titleRect);
				backendWindow.Renderer.DrawText(Chrome.Title.Font, titleToDraw, titleRect.X, titleY, StylesManager.Instance.GetColor(Chrome.Title.Color));
				backendWindow.Renderer.SetClipRect(null);
			}
		}

		public virtual void Draw()
		{
		}

		public void PostDraw()
		{
			if (!_initialized) return;
			if (useCustomWindowDecorations && !isPopupWindow)
			{
				backendWindow.Renderer.SetClipRect(null);

				foreach (var (_, rect, style) in Chrome.ResolveButtons(backendWindow.GetWindowWidth(), backendWindow.GetWindowHeight(), resizableDefinition))
				{
					bool hovered = WindowChrome.Contains(rect, panel.MouseX, panel.MouseY);
					List<string> steps = hovered && style.Hover.Count > 0 ? style.Hover : style.Normal;
					new WindowChromeTarget(backendWindow.Renderer, rect.X, rect.Y, rect.W, rect.H).Execute(steps);
				}
			}

			backendWindow.Renderer.EndFrame();
			backendWindow.EndDraw();
		}

		public void ForceUpdateDrawLoop()
		{
			Update(0.016f);
			PreDraw();
			Draw();
			PostDraw();
		}

		bool InsetForDecorations { get { return isPopupWindow || (useCustomWindowDecorations && accountForWindowDecorations); } }

		public int GetInternalX()
		{
			return InsetForDecorations ? ContentInsets.Left : 0;
		}

		public int GetInternalY()
		{
			return InsetForDecorations ? ContentInsets.Top : 0;
		}

		public int GetInternalWidth()
		{
			if (!InsetForDecorations) return backendWindow.GetWindowWidth();
			return backendWindow.GetWindowWidth() - ContentInsets.Left - ContentInsets.Right;
		}

		public int GetInternalHeight()
		{
			if (!InsetForDecorations) return backendWindow.GetWindowHeight();
			return backendWindow.GetWindowHeight() - ContentInsets.Top - ContentInsets.Bottom;
		}

		public WindowHitZone HitTest(int x, int y)
		{
			if (!useCustomWindowDecorations || isPopupWindow) return WindowHitZone.Client;
			return Chrome.HitTest(x, y, backendWindow.GetWindowWidth(), backendWindow.GetWindowHeight(), resizableDefinition);
		}

		public virtual void OnMouseMotion(int x, int y)
		{
			panel.HandleMouseMotionEvent(x, y);
		}

		public virtual void OnMouseButtonStateChanged(int button, bool isDown)
		{
			panel.HandleMouseButtonDownEvent(button, isDown);
		}

		public virtual void OnMouseScroll(int scrollX, int scrollY)
		{
			panel.HandleMouseWheelEvent(scrollY);
		}

		public virtual void OnMouseUp(int x, int y, int button)
		{
			switch (HitTest(x, y))
			{
				case WindowHitZone.Minimize:
					backendWindow.MinimizeWindow();
					break;
				case WindowHitZone.Maximize:
					backendWindow.MaximizeWindow();
					break;
				case WindowHitZone.Close:
					windowEnvironment.RemoveWindow(this);
					break;
			}
		}

		public virtual void OnKeyDown(KeyCode key, KeyModifier modifier)
		{
			panel.HandleKeyDownEvent(key, modifier);
		}

		public virtual void OnKeyUp(KeyCode key, KeyModifier modifier)
		{
			panel.HandleKeyUpEvent(key, modifier);
		}

		public virtual void OnTextInput(string text)
		{
			panel.HandleTextInputEvent(text);
		}
	}
}