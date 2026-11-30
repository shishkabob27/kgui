using System.Drawing;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class ListView : UIControl
	{
		[XmlAttribute("verticalPadding")] public int VerticalPadding = 2; //top and bottom padding
		[XmlAttribute("horizontalPadding")] public int HorizontalPadding = 0; //left and right padding
		[XmlAttribute("gap")] public int Gap = 2; // gap between children
		[XmlAttribute("enableScrollbar")] public bool EnableScrollbar = true;
		[XmlAttribute("accountForChildrenOfItems")] public bool AccountForChildrenOfItems = false;

		public const int SCROLL_SPEED = 40;

		const int SCROLLBAR_WIDTH = 21;

		private int _currentScroll = 0;
		public int CurrentScroll { get { return _currentScroll; } }

		private UIControl? _SelectedItem = null;
		public UIControl? SelectedItem { get { return _SelectedItem; } }

		public ScrollbarButton scrollbarButtonUp;
		public ScrollbarButton scrollbarButtonDown;

		public Scrollbar scrollbarControl;

		private bool isDraggingScrollbar = false;
		public bool IsDraggingScrollbar { get { return isDraggingScrollbar; } }

		private int dragStartMouseY = 0;
		private int dragStartScroll = 0;

		private int _rowLayoutBatchDepth = 0;
		private bool _rowLayoutDirty = false;

		private bool _scrollbarVisible = false;

		public ListView()
		{
			AcceptMouseEvents = false;

			OnScroll = (control, delta) =>
			{
				_currentScroll += delta > 0 ? -SCROLL_SPEED : SCROLL_SPEED;
			};

			scrollbarButtonUp = new ScrollbarButton();
			scrollbarButtonUp.SetSize(15, 14);
			scrollbarButtonUp.Up = true;
			scrollbarButtonDown = new ScrollbarButton();
			scrollbarButtonDown.SetSize(15, 14);
			scrollbarButtonDown.Up = false;
			scrollbarControl = new Scrollbar();
			scrollbarControl.SetSize(15, Height);
			scrollbarButtonUp.ManualDraw = true;
			scrollbarButtonDown.ManualDraw = true;
			scrollbarControl.ManualDraw = true;
			AddChild(scrollbarButtonUp);
			AddChild(scrollbarButtonDown);
			AddChild(scrollbarControl);

			scrollbarButtonUp.OnClick += () =>
			{
				_currentScroll -= SCROLL_SPEED;
				ClampScroll();
			};
			scrollbarButtonDown.OnClick += () =>
			{
				_currentScroll += SCROLL_SPEED;
				ClampScroll();
			};

			scrollbarControl.OnMouseDown += (button) =>
			{
				isDraggingScrollbar = true;
				dragStartMouseY = GetRelativeMouseY();
				dragStartScroll = _currentScroll;
			};
			scrollbarControl.OnMouseUp += (button) =>
			{
				isDraggingScrollbar = false;
			};
		}

		List<UIControl> Rows() => [.. _children.Where(child => !child.ManualDraw)];

		void ClampScroll() => ClampScroll(CalculateContentHeight());

		void ClampScroll(int contentHeight)
		{
			_currentScroll = Math.Max(0, Math.Min(_currentScroll, contentHeight - Height));
		}

		void OnRowStructureChanged()
		{
			if (_rowLayoutBatchDepth > 0)
				_rowLayoutDirty = true;
			else
				ApplyRowWidthsAndNotifyChildren(Rows());
		}

		void ApplyRowWidthsAndNotifyChildren(List<UIControl> rows)
		{
			int prevInner = int.MinValue;
			for (int pass = 0; pass < 8; pass++)
			{
				bool narrow = EnableScrollbar && CalculateContentHeight(rows) > Height;
				int inner = Width - (narrow ? SCROLLBAR_WIDTH : 0);
				if (inner == prevInner) break;
				prevInner = inner;
				foreach (var child in rows)
				{
					if (child.Width != inner)
					{
						child.Width = inner;
						child.OnListViewRowWidthChanged();
					}
				}
			}
		}

		public void BeginBatchChildChanges()
		{
			_rowLayoutBatchDepth++;
		}

		public void EndBatchChildChanges()
		{
			if (_rowLayoutBatchDepth <= 0) return;
			_rowLayoutBatchDepth--;
			if (_rowLayoutBatchDepth != 0) return;
			if (_rowLayoutDirty)
			{
				_rowLayoutDirty = false;
				ApplyRowWidthsAndNotifyChildren(Rows());
			}
		}

		public override void Update()
		{
			base.Update();

			List<UIControl> rows = Rows();

			if (_rowLayoutBatchDepth == 0)
				ApplyRowWidthsAndNotifyChildren(rows);

			// measured after the width pass, since a narrower row may wrap and grow taller
			int contentHeight = CalculateContentHeight(rows);
			ClampScroll(contentHeight);

			int childY = VerticalPadding - _currentScroll;
			foreach (var child in rows)
			{
				child.X = 0;

				//only update y if the child is visible
				if (child.Visible)
				{
					child.Y = childY;
					childY += CalculateChildHeight(child) + Gap; // the gap after the last row is never used
				}
			}

			//Scrollbar update
			_scrollbarVisible = EnableScrollbar && contentHeight > Height;
			if (_scrollbarVisible)
			{
				scrollbarButtonUp.Enabled = true;
				scrollbarButtonDown.Enabled = true;
				scrollbarControl.Enabled = true;

				//buttons
				scrollbarButtonUp.X = Width - 18;
				scrollbarButtonUp.Y = 3;
				scrollbarButtonDown.X = Width - 18;
				scrollbarButtonDown.Y = Height - 18;

				scrollbarControl.X = Width - 17;

				//scrollbar things
				{
					scrollbarControl.X = Width - 18;

					int ystart = 21;
					int yend = Height - 22;
					int trackHeight = yend - ystart;

					int visibleHeight = this.Height;

					int thumbHeight = Math.Max(14, (int)(trackHeight * visibleHeight / contentHeight));

					int maxScroll = contentHeight - visibleHeight;
					int scrollbarPosition = ystart;
					if (maxScroll > 0)
					{
						scrollbarPosition = ystart + (_currentScroll * (trackHeight - thumbHeight)) / maxScroll;
					}

					scrollbarControl.Y = scrollbarPosition;
					scrollbarControl.Height = thumbHeight;

					if (isDraggingScrollbar)
					{
						int mouseDelta = GetRelativeMouseY() - dragStartMouseY;
						int maxScrollbarTravel = trackHeight - thumbHeight;
						if (maxScrollbarTravel > 0)
						{
							int scrollDelta = (mouseDelta * maxScroll) / maxScrollbarTravel;
							_currentScroll = dragStartScroll + scrollDelta;
						}
					}
				}
			}
			else
			{
				scrollbarButtonUp.Enabled = false;
				scrollbarButtonDown.Enabled = false;
				scrollbarControl.Enabled = false;
			}
		}

		public override void Draw()
		{
			base.Draw();

			DrawAppearance("normal");

			//draw scrollbar
			if (_scrollbarVisible)
			{
				//background
				DrawBox(Width - SCROLLBAR_WIDTH, 0, SCROLLBAR_WIDTH, Height, Color.FromArgb(70, 70, 70));

				//buttons
				scrollbarButtonUp.Draw();
				scrollbarButtonDown.Draw();

				//scrollbar
				scrollbarControl.Draw();
			}
		}

		public override List<UIControl> GetChildren(bool controlFilter = true)
		{
			if (!controlFilter) return base.GetChildren();
			return [.. base.GetChildren().Where(x => x != scrollbarButtonUp && x != scrollbarButtonDown && x != scrollbarControl)];
		}

		readonly Dictionary<UIControl, Action> _rowClickHandlers = [];

		public override void AddChild(UIControl child)
		{
			base.AddChild(child);

			if (child.ManualDraw) return;

			Action selectOnClick = () => SelectItem(child);
			_rowClickHandlers[child] = selectOnClick;
			child.OnClick += selectOnClick;
			OnRowStructureChanged();
		}

		public override void RemoveChild(UIControl child)
		{
			if (child.parent != this) return;
			bool wasRow = !child.ManualDraw;
			base.RemoveChild(child);

			if (_rowClickHandlers.Remove(child, out Action? selectOnClick)) child.OnClick -= selectOnClick;
			if (_SelectedItem == child) _SelectedItem = null;

			if (wasRow)
				OnRowStructureChanged();
		}

		public void SelectItem(UIControl child)
		{
			_SelectedItem = child;
		}

		public bool IsSelectedItem(UIControl child)
		{
			return _SelectedItem == child;
		}

		public void MoveItemToTop(UIControl child)
		{
			if (child.parent != this || child.ManualDraw) return;

			_children = [child, .. _children.Where(c => c != child)];
			InvalidateDrawOrder();
			OnRowStructureChanged();
		}

		public void Sort(Comparison<UIControl> comparison)
		{
			List<UIControl> rows = Rows();
			rows.Sort(comparison);
			_children = [.. rows, .. _children.Where(c => c.ManualDraw)]; // scrollbar parts stay, after the rows
			InvalidateDrawOrder();
			OnRowStructureChanged();
		}

		public T? GetFirstItem<T>(Func<T, bool> predicate) where T : UIControl
		{
			return GetChildren().FirstOrDefault(x => x is T && predicate((T)x)) as T;
		}

		public T? GetFirstItem<T>() where T : UIControl
		{
			return GetChildren().FirstOrDefault(x => x is T) as T;
		}

		public T? GetLastItem<T>(Func<T, bool> predicate) where T : UIControl
		{
			return GetChildren().LastOrDefault(x => x is T && predicate((T)x)) as T;
		}

		public T? GetLastItem<T>() where T : UIControl
		{
			return GetChildren().LastOrDefault(x => x is T) as T;
		}

		public int GetItemCount()
		{
			return _children.Count(x => !x.ManualDraw);
		}

		public bool IsScrollbarAvailable()
		{
			return EnableScrollbar && CalculateContentHeight() > Height;
		}

		public int CalculateContentHeight() => CalculateContentHeight(Rows());

		int CalculateContentHeight(List<UIControl> rows)
		{
			int height = VerticalPadding * 2;
			foreach (var child in rows)
			{
				if (child.Visible) height += CalculateChildHeight(child) + Gap;
			}
			return height - Gap;
		}

		public int CalculateChildHeight(UIControl child)
		{
			int childHeight = child.Height;
			if (AccountForChildrenOfItems)
			{
				foreach (var subchild in child.GetChildren().Where(x => !x.ManualDraw && x.Visible))
				{
					childHeight += CalculateChildHeight(subchild); //todo: account for gap
				}
			}
			return childHeight;
		}

		public bool IsAtTop()
		{
			return _currentScroll <= 0;
		}

		public bool IsAtBottom()
		{
			return _currentScroll + Height >= CalculateContentHeight();
		}

		public void ScrollToBottom()
		{
			_currentScroll = CalculateContentHeight() - Height;
		}

		public void ScrollTo(int amount)
		{
			_currentScroll = amount;
			ClampScroll();
		}

		public void Clear(bool resetScroll = true)
		{
			List<UIControl> childrenToClear = GetChildren().Where(x => !x.ManualDraw).ToList(); // don't clear scrollbar stuff
			foreach (var child in childrenToClear)
			{
				child.Destroy();
				RemoveChild(child);
			}

			if (resetScroll) _currentScroll = 0;
		}
	}
}