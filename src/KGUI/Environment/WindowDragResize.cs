namespace KGUI
{
	public class WindowDragResize
	{
		const int FALLBACK_MINIMUM_SIZE = 64;

		BaseWindow? _window;
		WindowHitZone _zone;
		int _startMouseX, _startMouseY;
		int _startX, _startY, _startWidth, _startHeight;

		public BaseWindow? Window => _window;

		// Starts a drag or resize when (mouseX, mouseY) is on the window's title bar or edge. Returns true if it did.
		public bool Begin(BaseWindow window, int mouseX, int mouseY)
		{
			window.backendWindow.GetWindowPosition(out int x, out int y);
			int width = window.backendWindow.GetWindowWidth();
			int height = window.backendWindow.GetWindowHeight();

			int relX = mouseX - x;
			int relY = mouseY - y;
			// outside the window HitTest would report edges, so only test inside it
			if (relX < 0 || relY < 0 || relX >= width || relY >= height) return false;

			WindowHitZone zone = window.HitTest(relX, relY);
			if (zone != WindowHitZone.Drag && !IsResize(zone)) return false;

			_window = window;
			_zone = zone;
			_startMouseX = mouseX;
			_startMouseY = mouseY;
			_startX = x;
			_startY = y;
			_startWidth = width;
			_startHeight = height;
			return true;
		}

		public void Move(int mouseX, int mouseY)
		{
			if (_window == null) return;

			int dx = mouseX - _startMouseX;
			int dy = mouseY - _startMouseY;

			if (_zone == WindowHitZone.Drag)
			{
				_window.backendWindow.SetWindowPosition(_startX + dx, _startY + dy);
				return;
			}

			bool left = _zone is WindowHitZone.ResizeLeft or WindowHitZone.ResizeTopLeft or WindowHitZone.ResizeBottomLeft;
			bool right = _zone is WindowHitZone.ResizeRight or WindowHitZone.ResizeTopRight or WindowHitZone.ResizeBottomRight;
			bool top = _zone is WindowHitZone.ResizeTop or WindowHitZone.ResizeTopLeft or WindowHitZone.ResizeTopRight;
			bool bottom = _zone is WindowHitZone.ResizeBottom or WindowHitZone.ResizeBottomLeft or WindowHitZone.ResizeBottomRight;

			int minWidth = _window.minimumWidthDefinition > 0 ? _window.minimumWidthDefinition : FALLBACK_MINIMUM_SIZE;
			int minHeight = _window.minimumHeightDefinition > 0 ? _window.minimumHeightDefinition : FALLBACK_MINIMUM_SIZE;

			int width = _startWidth + (right ? dx : left ? -dx : 0);
			int height = _startHeight + (bottom ? dy : top ? -dy : 0);
			width = Math.Max(width, minWidth);
			height = Math.Max(height, minHeight);

			// left and top edges move the window so the opposite edge stays put
			int x = left ? _startX + _startWidth - width : _startX;
			int y = top ? _startY + _startHeight - height : _startY;

			_window.backendWindow.SetWindowPosition(x, y);
			if (width != _window.backendWindow.GetWindowWidth() || height != _window.backendWindow.GetWindowHeight())
				_window.backendWindow.SetWindowSize(width, height, false);
		}

		public void End() => _window = null;

		static bool IsResize(WindowHitZone zone) => zone >= WindowHitZone.ResizeLeft;
	}
}
