using System.Drawing;
using System.Numerics;
using System.Xml;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class UIControl : IAppearanceTarget
	{
		// Set by AddChild/RemoveChild; null while the control is not in a tree.
		public UIControl parent = null!;
		protected List<UIControl> _children = [];

		[XmlAttribute("id")]
		public string ID { get; set; } = "";

		// Only Image draws this so far.
		[XmlAttribute("backgroundColor")]
		public string BackgroundColor { get; set; } = "";

		[XmlAttribute("x")]
		public int X { get; set; } // relative to parent
		[XmlAttribute("y")]
		public int Y { get; set; } // relative to parent
		int _zIndex;
		[XmlAttribute("z")]
		public int ZIndex
		{
			get => _zIndex;
			set
			{
				if (_zIndex == value) return;
				_zIndex = value;
				parent?.InvalidateDrawOrder();
			}
		}

		// Children sorted by ZIndex, rebuilt only when the child list or a child's ZIndex changes.
		// The list is replaced, never edited, so drawing can keep iterating an old copy safely.
		List<UIControl>? _drawOrder;
		protected void InvalidateDrawOrder() => _drawOrder = null;
		internal List<UIControl> GetDrawOrder() => _drawOrder ??= [.. _children.OrderBy(child => child.ZIndex)];
		[XmlAttribute("width")]
		public int Width { get; set; }
		[XmlAttribute("height")]
		public int Height { get; set; }

		[XmlAttribute("pinnedTop")]
		public int PinnedTop { get; set; } = -1;
		[XmlAttribute("pinnedBottom")]
		public int PinnedBottom { get; set; } = -1;
		[XmlAttribute("pinnedLeft")]
		public int PinnedLeft { get; set; } = -1;
		[XmlAttribute("pinnedRight")]
		public int PinnedRight { get; set; } = -1;

		//if false, mouse events will not be sent to this control, except for scroll events
		public bool AcceptMouseEvents = true;

		public bool ManualDraw { get; set; }

		public bool Visible { get; set; } = true;
		[XmlAttribute("enabled")] public bool Enabled { get; set; } = true;

		public bool Focused { get; set; }

		public bool MouseOver;
		public bool mouseDown;

		// Height 0 on the first pass means it was never set, so keep stretching from Y.
		bool _stretchUnsizedBottomPin;

		[XmlAttribute("text")]
		public string Text { get; set; } = "";

		// Draws with this control from the styles' "appearances" instead of the one named after the class.
		[XmlAttribute("appearance")]
		public string AppearanceName { get; set; } = "";

		public virtual void OnListViewRowWidthChanged() { }

		public virtual void OnChildrenLayoutComplete() { }

		public virtual void OnAttributesDeserialized() { }

		public virtual void Update()
		{
			if (PinnedTop != -1) Y = PinnedTop;
			if (PinnedBottom != -1)
			{
				if (PinnedTop != -1)
					Height = (parent.Height - PinnedBottom) - Y;
				else
				{
					if (Height == 0)
						_stretchUnsizedBottomPin = true;

					if (_stretchUnsizedBottomPin)
						Height = parent.Height - Y - PinnedBottom;
					else
						Y = parent.Height - PinnedBottom - Height;
				}
			}
			if (PinnedLeft != -1) X = PinnedLeft;
			if (PinnedRight != -1)
			{
				if (PinnedLeft != -1) Width = (parent.Width - PinnedRight) - X;
				else X = parent.Width - PinnedRight - Width;
			}
		}

		public void UpdateChildren()
		{
			foreach (var child in _children)
			{
				child.Update();
				child.UpdateChildren();
			}
		}

		public virtual void Draw()
		{
		}

		public virtual void Destroy()
		{
			foreach (var child in _children.ToList())
			{
				child.Destroy();
				RemoveChild(child);
			}
			_children.Clear();
			InvalidateDrawOrder();
		}

		public virtual List<UIControl> GetChildren(bool controlFilter = true)
		{
			return _children;
		}

		// The only way to parent a control. A control that already has another parent is moved.
		public virtual void AddChild(UIControl child)
		{
			if (child == this) throw new ArgumentException("A control cannot be its own child");
			if (_children.Contains(child)) throw new InvalidOperationException(child.GetType().Name + " is already a child of this control");
			child.parent?.RemoveChild(child);
			_children.Add(child);
			child.parent = this;
			InvalidateDrawOrder();
		}

		public virtual void RemoveChild(UIControl child)
		{
			if (!_children.Remove(child)) return;
			child.parent = null!;
			InvalidateDrawOrder();
		}

		public virtual void OrderChildren(Func<UIControl, int> orderFunc)
		{
			_children = _children.OrderBy(orderFunc).ToList();
			InvalidateDrawOrder();
		}

		public virtual void Reposition(int x, int y)
		{
			this.X = x;
			this.Y = y;
		}

		public int GetAbsoluteX()
		{
			//get the absolute x coordinate by moving up to the root control
			UIControl currentParent = parent;
			int absoluteX = X;
			while (currentParent != null && currentParent != currentParent.parent)
			{
				absoluteX += currentParent.X;
				currentParent = currentParent.parent;
			}
			return absoluteX;
		}

		public int GetAbsoluteY()
		{
			//get the absolute y coordinate by moving up to the root control
			UIControl currentParent = parent;
			int absoluteY = Y;
			while (currentParent != null && currentParent != currentParent.parent)
			{
				absoluteY += currentParent.Y;
				currentParent = currentParent.parent;
			}
			return absoluteY;
		}

		//Reposition with respect to the the parent's coordinates
		public void Reposition(int x, int y, int width, int height)
		{
			this.X = x;
			this.Y = y;
			this.Width = width;
			this.Height = height;
		}

		public void SetSize(int width, int height)
		{
			this.Width = width;
			this.Height = height;
		}

		// Any format StylesManager.GetColor accepts: "R G B", "R, G, B", "#RRGGBB", "RRGGBB" or a color name.
		public virtual Color GetColor(string color)
		{
			return StylesManager.Instance.GetColor(color);
		}

		public virtual void DrawAppearance(string appearanceName)
		{
			StylesManager.AppearanceRenderState? state = null;
			if (AppearanceName != "")
				state = StylesManager.Instance.GetAppearanceRenderState(AppearanceName, appearanceName);
			state ??= StylesManager.Instance.GetAppearanceRenderState(this.GetType().Name, appearanceName);
			if (state == null) return;

			foreach (var step in state.Value.steps ?? [])
			{
				ExecuteAppearanceStep(step);
			}
		}

		public virtual void ExecuteAppearanceStep(string step)
		{
			AppearanceSteps.Execute(this, step);
		}

		public virtual void DrawTexture(string texturePath, int x, int y)
		{
			parent.DrawTexture(texturePath, this.X + x, this.Y + y);
		}

		public virtual void DrawTextureRect(string texturePath, int x, int y, int width, int height)
		{
			parent.DrawTextureRect(texturePath, this.X + x, this.Y + y, width, height);
		}

		public virtual void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom, float scale)
		{
			parent.DrawTexture9Grid(texturePath, this.X + x, this.Y + y, width, height, left, right, top, bottom, scale);
		}

		public virtual void DrawTexture9Grid(string texturePath, int x, int y, int width, int height, int left, int right, int top, int bottom)
		{
			parent.DrawTexture9Grid(texturePath, this.X + x, this.Y + y, width, height, left, right, top, bottom, 1.0f);
		}

		public virtual void DrawTextureSheet(string texturePath, int x, int y, int indexX, int indexY, int cellWidth, int cellHeight)
		{
			parent.DrawTextureSheet(texturePath, this.X + x, this.Y + y, indexX, indexY, cellWidth, cellHeight);
		}

		public virtual Vector2 GetTextureSize(string texturePath)
		{
			return parent.GetTextureSize(texturePath);
		}

		public virtual void DrawPoint(int x, int y, Color color)
		{
			parent.DrawPoint(this.X + x, this.Y + y, color);
		}

		public virtual void DrawLine(int x1, int y1, int x2, int y2, Color color)
		{
			parent.DrawLine(this.X + x1, this.Y + y1, this.X + x2, this.Y + y2, color);
		}

		public virtual void DrawBox(int x, int y, int width, int height, Color color)
		{
			parent.DrawBox(this.X + x, this.Y + y, width, height, color);
		}

		public virtual void DrawBoxBorder(int x, int y, int width, int height, Color color)
		{
			parent.DrawBoxBorder(this.X + x, this.Y + y, width, height, color);
		}

		public virtual void DrawGradientVertical(int x, int y, int width, int height, Color color1, Color color2)
		{
			AppearanceSteps.FillGradientVertical(this, x, y, width, height, color1, color2);
		}

		public virtual void DrawText(string fontName, string text, int x, int y, Color color)
		{
			parent.DrawText(fontName, text, this.X + x, this.Y + y, color);
		}

		public void DrawText(string fontName, string text, int x, int y, Color color, FontAlignment alignment, int width = -1)
		{
			if (alignment != FontAlignment.Left)
			{
				int boxWidth = width >= 0 ? width : Width - x;
				int free = boxWidth - MeasureTextWidth(fontName, text);
				x += alignment == FontAlignment.Center ? free / 2 : free;
			}
			DrawText(fontName, text, x, y, color);
		}

		public virtual int MeasureTextHeight(string fontName, string text)
		{
			return parent.MeasureTextHeight(fontName, text);
		}

		public virtual int MeasureTextWidth(string fontName, string text)
		{
			return parent.MeasureTextWidth(fontName, text);
		}

		public virtual int GetRelativeMouseX()
		{
			return parent.GetRelativeMouseX() - X;
		}
		public virtual int GetRelativeMouseY()
		{
			return parent.GetRelativeMouseY() - Y;
		}

		public Action? OnClick;
		public Action? OnDoubleClick;
		public Action? OnRightClick;
		public Action<int>? OnMouseDown;
		public Action<int>? OnMouseUp;
		public Action<UIControl, int>? OnScroll;
		public Action<UIControl, KeyCode, KeyModifier>? OnKeyDown;
		public Action<UIControl, KeyCode, KeyModifier>? OnKeyUp;
		public Action<UIControl, string>? OnTextInput;
		public Action<UIControl>? OnFocused;
		public Action<UIControl>? OnUnfocused;
	}
}