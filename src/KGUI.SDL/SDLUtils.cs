using SDL;

namespace KGUI.SDL
{
	public static class SDLUtils
	{
		// Refresh rate of the display the window is on (primary display for null); 0 when unknown.
		public static unsafe float GetRefreshRate(SDL_Window* window)
		{
			SDL_DisplayID display = window != null ? SDL3.SDL_GetDisplayForWindow(window) : SDL3.SDL_GetPrimaryDisplay();
			SDL_DisplayMode* mode = SDL3.SDL_GetDesktopDisplayMode(display);
			return mode == null ? 0 : mode->refresh_rate;
		}

		public static void Sleep(TimeSpan duration)
		{
			SDL3.SDL_DelayNS((ulong)duration.Ticks * 100);
		}

		public static unsafe string TextInputToString(SDL_TextInputEvent textEvent)
		{
			return System.Runtime.InteropServices.Marshal.PtrToStringUTF8((nint)textEvent.text) ?? "";
		}

		public static void InstallClipboard()
		{
			Clipboard.GetText = () => SDL3.SDL_HasClipboardText() ? SDL3.SDL_GetClipboardText() : null;
			Clipboard.SetText = text => SDL3.SDL_SetClipboardText(text);
		}

		static readonly Dictionary<SDL_Keycode, KGUI.KeyCode> KeyCodeMap = new()
		{
			{ SDL_Keycode.SDLK_UNKNOWN, KGUI.KeyCode.Unknown },
			{ SDL_Keycode.SDLK_RETURN, KGUI.KeyCode.Return },
			{ SDL_Keycode.SDLK_ESCAPE, KGUI.KeyCode.Escape },
			{ SDL_Keycode.SDLK_BACKSPACE, KGUI.KeyCode.Backspace },
			{ SDL_Keycode.SDLK_TAB, KGUI.KeyCode.Tab },
			{ SDL_Keycode.SDLK_SPACE, KGUI.KeyCode.Space },
			{ SDL_Keycode.SDLK_EXCLAIM, KGUI.KeyCode.ExclaimationMark },
			{ SDL_Keycode.SDLK_DBLAPOSTROPHE, KGUI.KeyCode.DoubleQuote },
			{ SDL_Keycode.SDLK_HASH, KGUI.KeyCode.Hash },
			{ SDL_Keycode.SDLK_DOLLAR, KGUI.KeyCode.Dollar },
			{ SDL_Keycode.SDLK_PERCENT, KGUI.KeyCode.Percent },
			{ SDL_Keycode.SDLK_AMPERSAND, KGUI.KeyCode.Ampersand },
			{ SDL_Keycode.SDLK_APOSTROPHE, KGUI.KeyCode.Quote },
			{ SDL_Keycode.SDLK_LEFTPAREN, KGUI.KeyCode.LeftParenthesis },
			{ SDL_Keycode.SDLK_RIGHTPAREN, KGUI.KeyCode.RightParenthesis },
			{ SDL_Keycode.SDLK_ASTERISK, KGUI.KeyCode.Asterisk },
			{ SDL_Keycode.SDLK_PLUS, KGUI.KeyCode.Plus },
			{ SDL_Keycode.SDLK_COMMA, KGUI.KeyCode.Comma },
			{ SDL_Keycode.SDLK_MINUS, KGUI.KeyCode.Minus },
			{ SDL_Keycode.SDLK_PERIOD, KGUI.KeyCode.Period },
			{ SDL_Keycode.SDLK_SLASH, KGUI.KeyCode.Slash },
			{ SDL_Keycode.SDLK_0, KGUI.KeyCode.Zero },
			{ SDL_Keycode.SDLK_1, KGUI.KeyCode.One },
			{ SDL_Keycode.SDLK_2, KGUI.KeyCode.Two },
			{ SDL_Keycode.SDLK_3, KGUI.KeyCode.Three },
			{ SDL_Keycode.SDLK_4, KGUI.KeyCode.Four },
			{ SDL_Keycode.SDLK_5, KGUI.KeyCode.Five },
			{ SDL_Keycode.SDLK_6, KGUI.KeyCode.Six },
			{ SDL_Keycode.SDLK_7, KGUI.KeyCode.Seven },
			{ SDL_Keycode.SDLK_8, KGUI.KeyCode.Eight },
			{ SDL_Keycode.SDLK_9, KGUI.KeyCode.Nine },
			{ SDL_Keycode.SDLK_COLON, KGUI.KeyCode.Colon },
			{ SDL_Keycode.SDLK_SEMICOLON, KGUI.KeyCode.Semicolon },
			{ SDL_Keycode.SDLK_LESS, KGUI.KeyCode.LessThan },
			{ SDL_Keycode.SDLK_EQUALS, KGUI.KeyCode.Equals },
			{ SDL_Keycode.SDLK_GREATER, KGUI.KeyCode.GreaterThan },
			{ SDL_Keycode.SDLK_QUESTION, KGUI.KeyCode.QuestionMark },
			{ SDL_Keycode.SDLK_AT, KGUI.KeyCode.At },
			{ SDL_Keycode.SDLK_LEFTBRACKET, KGUI.KeyCode.LeftBracket },
			{ SDL_Keycode.SDLK_BACKSLASH, KGUI.KeyCode.Backslash },
			{ SDL_Keycode.SDLK_RIGHTBRACKET, KGUI.KeyCode.RightBracket },
			{ SDL_Keycode.SDLK_GRAVE, KGUI.KeyCode.Backquote },
			{ SDL_Keycode.SDLK_A, KGUI.KeyCode.A },
			{ SDL_Keycode.SDLK_B, KGUI.KeyCode.B },
			{ SDL_Keycode.SDLK_C, KGUI.KeyCode.C },
			{ SDL_Keycode.SDLK_D, KGUI.KeyCode.D },
			{ SDL_Keycode.SDLK_E, KGUI.KeyCode.E },
			{ SDL_Keycode.SDLK_F, KGUI.KeyCode.F },
			{ SDL_Keycode.SDLK_G, KGUI.KeyCode.G },
			{ SDL_Keycode.SDLK_H, KGUI.KeyCode.H },
			{ SDL_Keycode.SDLK_I, KGUI.KeyCode.I },
			{ SDL_Keycode.SDLK_J, KGUI.KeyCode.J },
			{ SDL_Keycode.SDLK_K, KGUI.KeyCode.K },
			{ SDL_Keycode.SDLK_L, KGUI.KeyCode.L },
			{ SDL_Keycode.SDLK_M, KGUI.KeyCode.M },
			{ SDL_Keycode.SDLK_N, KGUI.KeyCode.N },
			{ SDL_Keycode.SDLK_O, KGUI.KeyCode.O },
			{ SDL_Keycode.SDLK_P, KGUI.KeyCode.P },
			{ SDL_Keycode.SDLK_Q, KGUI.KeyCode.Q },
			{ SDL_Keycode.SDLK_R, KGUI.KeyCode.R },
			{ SDL_Keycode.SDLK_S, KGUI.KeyCode.S },
			{ SDL_Keycode.SDLK_T, KGUI.KeyCode.T },
			{ SDL_Keycode.SDLK_U, KGUI.KeyCode.U },
			{ SDL_Keycode.SDLK_V, KGUI.KeyCode.V },
			{ SDL_Keycode.SDLK_W, KGUI.KeyCode.W },
			{ SDL_Keycode.SDLK_X, KGUI.KeyCode.X },
			{ SDL_Keycode.SDLK_Y, KGUI.KeyCode.Y },
			{ SDL_Keycode.SDLK_Z, KGUI.KeyCode.Z },
			{ SDL_Keycode.SDLK_LEFT, KGUI.KeyCode.LeftArrow },
			{ SDL_Keycode.SDLK_RIGHT, KGUI.KeyCode.RightArrow },
			{ SDL_Keycode.SDLK_UP, KGUI.KeyCode.UpArrow },
			{ SDL_Keycode.SDLK_DOWN, KGUI.KeyCode.DownArrow },
			{ SDL_Keycode.SDLK_PAGEUP, KGUI.KeyCode.PageUp },
			{ SDL_Keycode.SDLK_PAGEDOWN, KGUI.KeyCode.PageDown },
			{ SDL_Keycode.SDLK_HOME, KGUI.KeyCode.Home },
			{ SDL_Keycode.SDLK_END, KGUI.KeyCode.End },
			{ SDL_Keycode.SDLK_INSERT, KGUI.KeyCode.Insert },
			{ SDL_Keycode.SDLK_DELETE, KGUI.KeyCode.Delete },
			{ SDL_Keycode.SDLK_F1, KGUI.KeyCode.F1 },
			{ SDL_Keycode.SDLK_F2, KGUI.KeyCode.F2 },
			{ SDL_Keycode.SDLK_F3, KGUI.KeyCode.F3 },
			{ SDL_Keycode.SDLK_F4, KGUI.KeyCode.F4 },
			{ SDL_Keycode.SDLK_F5, KGUI.KeyCode.F5 },
			{ SDL_Keycode.SDLK_F6, KGUI.KeyCode.F6 },
			{ SDL_Keycode.SDLK_F7, KGUI.KeyCode.F7 },
			{ SDL_Keycode.SDLK_F8, KGUI.KeyCode.F8 },
			{ SDL_Keycode.SDLK_F9, KGUI.KeyCode.F9 },
			{ SDL_Keycode.SDLK_F10, KGUI.KeyCode.F10 },
			{ SDL_Keycode.SDLK_F11, KGUI.KeyCode.F11 },
			{ SDL_Keycode.SDLK_F12, KGUI.KeyCode.F12 },
			{ SDL_Keycode.SDLK_F13, KGUI.KeyCode.F13 },
			{ SDL_Keycode.SDLK_F14, KGUI.KeyCode.F14 },
			{ SDL_Keycode.SDLK_F15, KGUI.KeyCode.F15 },
			{ SDL_Keycode.SDLK_F16, KGUI.KeyCode.F16 },
			{ SDL_Keycode.SDLK_F17, KGUI.KeyCode.F17 },
			{ SDL_Keycode.SDLK_F18, KGUI.KeyCode.F18 },
			{ SDL_Keycode.SDLK_F19, KGUI.KeyCode.F19 },
			{ SDL_Keycode.SDLK_F20, KGUI.KeyCode.F20 },
			{ SDL_Keycode.SDLK_F21, KGUI.KeyCode.F21 },
			{ SDL_Keycode.SDLK_F22, KGUI.KeyCode.F22 },
			{ SDL_Keycode.SDLK_F23, KGUI.KeyCode.F23 },
			{ SDL_Keycode.SDLK_F24, KGUI.KeyCode.F24 },
			{ SDL_Keycode.SDLK_LSHIFT, KGUI.KeyCode.LeftShift },
			{ SDL_Keycode.SDLK_RSHIFT, KGUI.KeyCode.RightShift },
			{ SDL_Keycode.SDLK_LCTRL, KGUI.KeyCode.LeftControl },
			{ SDL_Keycode.SDLK_RCTRL, KGUI.KeyCode.RightControl },
			{ SDL_Keycode.SDLK_LALT, KGUI.KeyCode.LeftAlt },
			{ SDL_Keycode.SDLK_RALT, KGUI.KeyCode.RightAlt },
		};

		public static KGUI.KeyCode KeyCodeToKGUIKeyCode(SDL_Keycode keycode)
		{
			return KeyCodeMap.GetValueOrDefault(keycode, KGUI.KeyCode.Unknown);
		}

		public static KGUI.KeyModifier KeyModifierToKGUIKeyModifier(SDL_Keymod keymod)
		{
			KGUI.KeyModifier modifier = KGUI.KeyModifier.Unknown;

			if ((keymod & SDL_Keymod.SDL_KMOD_SHIFT) != 0) modifier |= KGUI.KeyModifier.Shift;
			if ((keymod & SDL_Keymod.SDL_KMOD_LSHIFT) != 0) modifier |= KGUI.KeyModifier.LeftShift;
			if ((keymod & SDL_Keymod.SDL_KMOD_RSHIFT) != 0) modifier |= KGUI.KeyModifier.RightShift;
			if ((keymod & SDL_Keymod.SDL_KMOD_CAPS) != 0) modifier |= KGUI.KeyModifier.CapsLock;
			if ((keymod & SDL_Keymod.SDL_KMOD_CTRL) != 0) modifier |= KGUI.KeyModifier.Control;
			if ((keymod & SDL_Keymod.SDL_KMOD_LCTRL) != 0) modifier |= KGUI.KeyModifier.LeftControl;
			if ((keymod & SDL_Keymod.SDL_KMOD_RCTRL) != 0) modifier |= KGUI.KeyModifier.RightControl;
			if ((keymod & SDL_Keymod.SDL_KMOD_ALT) != 0) modifier |= KGUI.KeyModifier.Alt;
			if ((keymod & SDL_Keymod.SDL_KMOD_LALT) != 0) modifier |= KGUI.KeyModifier.LeftAlt;
			if ((keymod & SDL_Keymod.SDL_KMOD_RALT) != 0) modifier |= KGUI.KeyModifier.RightAlt;

			return modifier;
		}
	}
}