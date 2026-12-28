using KGUI.Controls;
using System.Drawing;
using System.Numerics;
using System.Reflection;
using System.Xml;

namespace KGUI
{
	public class UIPanel
	{
		public BaseWindow window;

		public RootControl RootControl;

		public Dictionary<string, UIControl> IDControls = new Dictionary<string, UIControl>();

		//track double clicks
		float timeSinceLastClick = 0;
		UIControl? currentlyHoveredControl = null;
		UIControl? lastClickedControl = null;
		UIControl? lastDoubleClickedControl = null;
		const float DOUBLE_CLICK_TIME = 0.3f;
		const int DOUBLE_CLICK_DISTANCE = 4; // pixels the second click may be from the first
		int lastClickX;
		int lastClickY;

		readonly Queue<bool> leftMouseChanges = new();
		readonly Queue<bool> rightMouseChanges = new();
		bool leftMouseDown = false;
		bool rightMouseDown = false;
		bool prevLeftMouseDown = false;
		bool prevRightMouseDown = false;

		int mouseX;
		int mouseY;
		public int MouseX { get { return mouseX; } }
		public int MouseY { get { return mouseY; } }
		public bool IsLeftMouseDown => leftMouseDown;

		public UIPanel(BaseWindow window)
		{
			this.window = window;

			RootControl = new(this)
			{
				Width = window.widthDefinition,
				Height = window.heightDefinition,
				X = 0,
				Y = 0
			};
		}

		public void LoadLayout(XmlNode rootNode)
		{
			foreach (XmlNode node in rootNode.ChildNodes)
			{
				InitControlFromLayout(node, RootControl);
			}
		}

		void InitControlFromLayout(XmlNode node, UIControl parentControl)
		{
			if (node is XmlComment) return;

			if (node is not XmlElement)
				throw LayoutException.At(node, $"Unexpected {node.NodeType} content; only control elements are allowed here");

			Type? type;
			try
			{
				if (!ControlRegistry.TryGetType(node.Name, out type) || type == null)
					throw LayoutException.At(node, $"Unknown control '{node.Name}'. Known controls: {string.Join(", ", ControlRegistry.Names)}. A control must be a public UIControl subclass with a public parameterless constructor");
			}
			catch (InvalidOperationException ex)
			{
				throw LayoutException.At(node, ex.Message, ex);
			}

			UIControl control = (UIControl)Activator.CreateInstance(type)!;

			if (node.Attributes != null)
			{
				foreach (XmlAttribute attribute in node.Attributes)
				{
					if (attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase))
					{
						AssignEventHandlerFromAttribute(attribute, control);
					}
					else
					{
						XmlAttributeBinder.Bind(control, attribute);
					}
				}
			}

			parentControl.AddChild(control);

			control.OnAttributesDeserialized();

			if (control.ID != "")
			{
				if (IDControls.ContainsKey(control.ID))
				{
					throw LayoutException.At(node, $"Control with ID '{control.ID}' already exists");
				}

				IDControls[control.ID] = control;
			}

			foreach (XmlNode childNode in node.ChildNodes)
			{
				InitControlFromLayout(childNode, control);
			}
			control.OnChildrenLayoutComplete();
		}

		void AssignEventHandlerFromAttribute(XmlAttribute attribute, UIControl control)
		{
			string controlName = control.GetType().Name;
			string eventFieldName = "On" + char.ToUpper(attribute.Name[2]) + attribute.Name.Substring(3);
			var evtField = control.GetType().GetField(eventFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

			if (evtField == null || !typeof(Delegate).IsAssignableFrom(evtField.FieldType))
				throw LayoutException.At(attribute, $"'{controlName}' has no event '{eventFieldName}' (from attribute '{attribute.Name}')");

			var handlerName = attribute.Value.Trim();

			// Try to find a method on 'window' with that name, any signature
			var allMethods = window.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
			MethodInfo? foundMethod = null;
			foreach (var method in allMethods)
			{
				if (string.Equals(method.Name, handlerName, StringComparison.Ordinal))
				{
					foundMethod = method;
					break;
				}
			}
			if (foundMethod == null)
				throw LayoutException.At(attribute, $"Handler method '{handlerName}' not found on window '{window.GetType().Name}' for event '{eventFieldName}'");

			var fieldType = evtField.FieldType;
			Delegate del;
			try
			{
				if (fieldType == typeof(Action<UIControl>) && foundMethod.GetParameters().Length == 0)
				{
					Action<UIControl> wrapper = _ => foundMethod.Invoke(window, null);
					del = wrapper;
				}
				else
				{
					del = Delegate.CreateDelegate(fieldType, window, foundMethod);
				}
			}
			catch (ArgumentException ex)
			{
				throw LayoutException.At(attribute, $"Cannot bind event '{eventFieldName}' to '{handlerName}': incompatible signature (event is {fieldType.Name})", ex);
			}

			// Combine with any existing
			var existing = evtField.GetValue(control) as Delegate;
			if (existing != null)
			{
				del = Delegate.Combine(existing, del);
			}

			evtField.SetValue(control, del);
		}

		public Vector2 GetTextureSize(string texturePath)
		{
			return window.backendWindow.Renderer.GetTextureSize(texturePath);
		}

		public void DrawText(string fontName, string text, int x, int y, Color color)
		{
			window.backendWindow.Renderer.DrawText(fontName, text, x, y, color);
		}

		public int MeasureTextHeight(string fontName, string text)
		{
			return window.backendWindow.Renderer.MeasureTextHeight(fontName, text);
		}

		public int MeasureTextWidth(string fontName, string text)
		{
			return window.backendWindow.Renderer.MeasureTextWidth(fontName, text);
		}

		public void SetFocus(UIControl control)
		{
			if (lastClickedControl != null)
			{
				lastClickedControl.Focused = false;
				lastClickedControl.OnUnfocused?.Invoke(lastClickedControl);
			}
			lastClickedControl = control;
			control.Focused = true;
			control.OnFocused?.Invoke(control);
		}

		public virtual void Update(float deltaTime)
		{
			timeSinceLastClick += deltaTime;

			RootControl.Reposition(window.GetInternalX(), window.GetInternalY(), window.GetInternalWidth(), window.GetInternalHeight());

			prevLeftMouseDown = leftMouseDown;
			prevRightMouseDown = rightMouseDown;
			leftMouseDown = NextButtonState(leftMouseChanges, leftMouseDown);
			rightMouseDown = NextButtonState(rightMouseChanges, rightMouseDown);

			UIControl? topmostControl = GetTopmostControlAt(mouseX, mouseY);

			// If the control under the mouse has changed since the last frame
			if (topmostControl != currentlyHoveredControl)
			{
				if (currentlyHoveredControl != null)
				{
					currentlyHoveredControl.MouseOver = false;
				}

				if (topmostControl != null)
				{
					topmostControl.MouseOver = true;
				}

				currentlyHoveredControl = topmostControl;
			}

			if (leftMouseDown && !prevLeftMouseDown)
			{
				if (lastClickedControl != null && lastClickedControl != topmostControl)
				{
					lastClickedControl.Focused = false;
					lastClickedControl.OnUnfocused?.Invoke(lastClickedControl);
				}

				// Stay captured until release, including after the cursor leaves the control.
				lastClickedControl = topmostControl;
				if (lastClickedControl != null)
				{
					lastClickedControl.mouseDown = true;
					lastClickedControl.OnMouseDown?.Invoke(1);

					bool isDoubleClick = lastDoubleClickedControl == lastClickedControl
						&& timeSinceLastClick <= DOUBLE_CLICK_TIME
						&& Math.Abs(mouseX - lastClickX) <= DOUBLE_CLICK_DISTANCE
						&& Math.Abs(mouseY - lastClickY) <= DOUBLE_CLICK_DISTANCE;
					if (isDoubleClick)
						lastClickedControl.OnDoubleClick?.Invoke();
					else if (lastClickedControl is not Button)
						lastClickedControl.OnClick?.Invoke();

					// a third quick click starts a new pair instead of firing a second double click
					lastDoubleClickedControl = isDoubleClick ? null : lastClickedControl;
					lastClickX = mouseX;
					lastClickY = mouseY;
					timeSinceLastClick = 0;

					if (!lastClickedControl.Focused)
					{
						lastClickedControl.OnFocused?.Invoke(lastClickedControl);
						lastClickedControl.Focused = true;
					}
				}
			}
			else if (leftMouseDown)
			{
				if (lastClickedControl != null)
					lastClickedControl.mouseDown = topmostControl == lastClickedControl;
			}

			if (rightMouseDown)
			{
				if (!prevRightMouseDown) // we just right-clicked this frame
				{
					if (topmostControl != null)
					{
						topmostControl.OnRightClick?.Invoke();
						topmostControl.OnMouseDown?.Invoke(2);
					}
				}
			}

			if (!leftMouseDown && prevLeftMouseDown)
			{
				if (lastClickedControl != null)
				{
					bool releasedOver = topmostControl == lastClickedControl;
					lastClickedControl.mouseDown = false;
					lastClickedControl.OnMouseUp?.Invoke(1);
					if (releasedOver && lastClickedControl is Button)
						lastClickedControl.OnClick?.Invoke();
				}
			}

			if (!rightMouseDown && prevRightMouseDown)
			{
				if (topmostControl != null)
				{
					topmostControl.OnMouseUp?.Invoke(2);
				}
			}

			foreach (var child in RootControl.GetChildren(false))
			{
				child.Update();
				child.UpdateChildren();
			}
		}

		public void Draw()
		{
			ClipDrawToWindow();
			DrawControlAndChildren(RootControl, RootControl.GetAbsoluteX(), RootControl.GetAbsoluteY());
			ClearClip();
		}

		void DrawControlAndChildren(UIControl control, int absX, int absY)
		{
			if (control.ManualDraw || !control.Visible) return;
			if (control.parent != null)
			{
				if (control.X + control.Width < 0 || control.X > control.parent.Width || control.Y + control.Height < 0 || control.Y > control.parent.Height) return;
			}

			Rect previousClip = window.backendWindow.Renderer.GetClipRect();

			if (ClipDrawToRect(absX, absY, control.Width, control.Height, previousClip))
			{
				control.Draw();
				foreach (var child in control.GetDrawOrder())
				{
					DrawControlAndChildren(child, absX + child.X, absY + child.Y);
				}
			}

			window.backendWindow.Renderer.SetClipRect(previousClip);
		}

		public void ClipDrawToWindow()
		{
			window.backendWindow.Renderer.SetClipRect(new Rect(window.GetInternalX(), window.GetInternalY(), window.GetInternalWidth(), window.GetInternalHeight()));
		}

		public bool ClipDrawToControl(UIControl control, Rect previousClip, bool border = false)
		{
			Rect requestedClip = new Rect(control.GetAbsoluteX(), control.GetAbsoluteY(), control.Width, control.Height);

			if (border)
			{
				requestedClip.X -= 1;
				requestedClip.Y -= 1;
				requestedClip.W += 2;
				requestedClip.H += 2;
			}

			return ClipDrawToRect(requestedClip.X, requestedClip.Y, requestedClip.W, requestedClip.H, previousClip);
		}

		bool ClipDrawToRect(int x, int y, int width, int height, Rect previousClip)
		{
			Rect requestedClip = new Rect(x, y, width, height);

			int x1 = Math.Max(requestedClip.X, previousClip.X);
			int y1 = Math.Max(requestedClip.Y, previousClip.Y);
			int x2 = Math.Min(requestedClip.X + requestedClip.W, previousClip.X + previousClip.W);
			int y2 = Math.Min(requestedClip.Y + requestedClip.H, previousClip.Y + previousClip.H);

			Rect finalClip = new Rect(x1, y1, Math.Max(0, x2 - x1), Math.Max(0, y2 - y1));

			window.backendWindow.Renderer.SetClipRect(finalClip);

			return finalClip.W > 0 && finalClip.H > 0;
		}

		public void ClearClip()
		{
			window.backendWindow.Renderer.SetClipRect(null);
		}

		public UIControl? GetTopmostControlAt(int mx, int my)
		{
			return GetTopmostControlAt(mx, my, includeNonMouseControls: false);
		}

		// get higher ZIndex wins or the first control the walk reaches
		public UIControl? GetTopmostControlAt(int mx, int my, bool includeNonMouseControls)
		{
			List<(UIControl control, int depth)> hits = HitsAt(mx, my, includeNonMouseControls);
			return hits.Count == 0 ? null : hits.MaxBy(hit => hit.control.ZIndex).control;
		}

		public List<UIControl> GetControlsAt(int mx, int my, bool includeNonMouseControls)
		{
			return HitsAt(mx, my, includeNonMouseControls)
				.OrderByDescending(hit => hit.control.ZIndex)
				.ThenByDescending(hit => hit.depth)
				.Select(hit => hit.control)
				.ToList();
		}

		List<(UIControl control, int depth)> HitsAt(int mx, int my, bool includeNonMouseControls)
		{
			List<(UIControl control, int depth)> hits = [];
			void Walk(UIControl control, int parentX, int parentY, int depth)
			{
				if (!control.Visible || !control.Enabled)
					return;

				int ax = parentX + control.X;
				int ay = parentY + control.Y;
				bool inside = mx >= ax && mx < ax + control.Width &&
							  my >= ay && my < ay + control.Height;

				if (!inside)
					return;

				foreach (var child in control.GetChildren(false))
					Walk(child, ax, ay, depth + 1);

				if (!includeNonMouseControls && !control.AcceptMouseEvents)
					return;

				hits.Add((control, depth));
			}

			foreach (var rootChild in RootControl.GetChildren(false))
				Walk(rootChild, RootControl.X, RootControl.Y, 0);

			return hits;
		}

		public UIControl? GetScrollTargetAt(int mx, int my)
		{
			HashSet<UIControl> checkedControls = new HashSet<UIControl>();
			List<UIControl> hoveredControls = GetControlsAt(mx, my, includeNonMouseControls: true);

			foreach (var hoveredControl in hoveredControls)
			{
				UIControl? currentControl = hoveredControl;
				while (currentControl != null)
				{
					if (checkedControls.Contains(currentControl))
					{
						currentControl = currentControl.parent;
						continue;
					}

					checkedControls.Add(currentControl);
					if (currentControl.Enabled && currentControl.Visible && currentControl.OnScroll != null)
					{
						return currentControl;
					}
					currentControl = currentControl.parent;
				}
			}
			return null;
		}

		public UIControl? GetControlByID(string id)
		{
			if (!IDControls.TryGetValue(id, out UIControl? value)) return null;
			return value;
		}

		public T? GetControlByID<T>(string id) where T : UIControl
		{
			if (!IDControls.TryGetValue(id, out UIControl? value)) return null;
			if (value == null) return null;
			return value as T;
		}

		public void HandleMouseMotionEvent(int newMouseX, int newMouseY)
		{
			mouseX = newMouseX;
			mouseY = newMouseY;
		}

		public void HandleMouseButtonDownEvent(int button, bool isDown)
		{
			if (button == 1) leftMouseChanges.Enqueue(isDown);
			else if (button == 3) rightMouseChanges.Enqueue(isDown);
		}

		static bool NextButtonState(Queue<bool> changes, bool current)
		{
			while (changes.TryDequeue(out bool state))
			{
				if (state != current) return state;
			}
			return current;
		}

		public void HandleKeyDownEvent(KeyCode key, KeyModifier mod)
		{
			lastClickedControl?.OnKeyDown?.Invoke(lastClickedControl, key, mod);
		}

		public void HandleKeyUpEvent(KeyCode key, KeyModifier mod)
		{
			lastClickedControl?.OnKeyUp?.Invoke(lastClickedControl, key, mod);
		}

		public void HandleTextInputEvent(string text)
		{
			lastClickedControl?.OnTextInput?.Invoke(lastClickedControl, text);
		}

		public void HandleMouseWheelEvent(int scrollY)
		{
			if (scrollY == 0) return;
			UIControl? scrollTarget = GetScrollTargetAt(mouseX, mouseY);
			scrollTarget?.OnScroll?.Invoke(scrollTarget, scrollY);
		}
	}
}