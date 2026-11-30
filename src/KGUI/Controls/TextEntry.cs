using System.Drawing;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class TextEntry : UIControl
	{
		[XmlAttribute("maxChars")]
		public int maxChars = 64;

		[XmlAttribute("textHidden")]
		public bool textHidden = false;

		const int TEXT_PADDING = 10;

		int cursorPosition = 0;

		bool isSelecting = false;
		int selectionStart = 0;
		int selectionEnd = 0;

		int scrollOffset = 0;

		const long CURSOR_BLINK_MS = 530;
		long cursorBlinkStart = Environment.TickCount64;
		void RestartCursorBlink() => cursorBlinkStart = Environment.TickCount64;
		bool CursorBlinkOn => (Environment.TickCount64 - cursorBlinkStart) / CURSOR_BLINK_MS % 2 == 0;

		bool HasSelection => isSelecting && selectionStart != selectionEnd;
		int SelectionMin => Math.Min(selectionStart, selectionEnd);
		int SelectionMax => Math.Max(selectionStart, selectionEnd);

		public TextEntry()
		{
			OnDoubleClick += () =>
			{
				OnClick?.Invoke();
				dragging = false; // keep the word selection while the button is still held
				SelectWordAt(cursorPosition);
			};

			OnMouseDown += button =>
			{
				if (button != 1) return;
				MoveCursor(IndexAtMouse(), extend: false);
				dragging = true;
			};

			OnKeyDown += (control, key, modifier) => HandleKey(key, modifier);

			OnTextInput += (control, text) =>
			{
				string printable = new([.. text.Where(c => !char.IsControl(c))]);
				if (printable.Length > 0) InsertText(printable);
			};
		}

		bool dragging = false;

		public override void Update()
		{
			base.Update();

			// drag to select while the left button is held on the control
			if (!mouseDown) dragging = false;
			if (dragging) MoveCursor(IndexAtMouse(), extend: true);
		}

		void HandleKey(KeyCode key, KeyModifier modifier)
		{
			bool shift = modifier.HasFlag(KeyModifier.Shift);
			bool ctrl = modifier.HasFlag(KeyModifier.Control) && !modifier.HasFlag(KeyModifier.Alt);

			switch (key)
			{
				case KeyCode.Return:
					OnEnterPressed?.Invoke(this);
					return;
				case KeyCode.LeftArrow:
					if (HasSelection && !shift && !ctrl) MoveCursor(SelectionMin, extend: false);
					else MoveCursor(ctrl ? PreviousWordStart(cursorPosition) : PreviousCharIndex(cursorPosition), shift);
					return;
				case KeyCode.RightArrow:
					if (HasSelection && !shift && !ctrl) MoveCursor(SelectionMax, extend: false);
					else MoveCursor(ctrl ? NextWordStart(cursorPosition) : NextCharIndex(cursorPosition), shift);
					return;
				case KeyCode.Home:
					MoveCursor(0, shift);
					return;
				case KeyCode.End:
					MoveCursor(Text.Length, shift);
					return;
				case KeyCode.Backspace:
					if (!HasSelection) MoveCursor(ctrl ? PreviousWordStart(cursorPosition) : PreviousCharIndex(cursorPosition), extend: true);
					DeleteText();
					return;
				case KeyCode.Delete:
					if (!HasSelection && cursorPosition >= Text.Length) return; // nothing after the cursor
					if (!HasSelection) MoveCursor(ctrl ? NextWordStart(cursorPosition) : NextCharIndex(cursorPosition), extend: true);
					DeleteText();
					return;
			}

			if (ctrl) HandleShortcut(key);
		}

		// Positions the cursor may stop at: the edges of each user-visible character (grapheme), so it never
		// lands inside an emoji, a surrogate pair or a letter plus its combining accent.
		List<int> CharBoundaries()
		{
			List<int> boundaries = [0];
			for (int i = 0; i < Text.Length;)
			{
				i += System.Globalization.StringInfo.GetNextTextElementLength(Text, i);
				boundaries.Add(i);
			}
			return boundaries;
		}

		int PreviousCharIndex(int position)
		{
			return CharBoundaries().LastOrDefault(b => b < position);
		}

		int NextCharIndex(int position)
		{
			List<int> boundaries = CharBoundaries();
			return boundaries.FirstOrDefault(b => b > position, boundaries[^1]);
		}

		void HandleShortcut(KeyCode key)
		{
			switch (key)
			{
				case KeyCode.A:
					isSelecting = true;
					selectionStart = 0;
					selectionEnd = cursorPosition = Text.Length;
					break;
				case KeyCode.V:
					string? pasted = Clipboard.GetText?.Invoke();
					if (!string.IsNullOrEmpty(pasted)) InsertText(pasted.ReplaceLineEndings(" "));
					break;
				case KeyCode.C:
				case KeyCode.X:
					if (textHidden || Clipboard.SetText == null || !HasSelection) break;
					Clipboard.SetText(SelectedText());
					if (key == KeyCode.X) DeleteText();
					break;
			}
		}

		// combining accents belong to the word they sit on
		static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_'
			|| char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark;

		int PreviousWordStart(int position)
		{
			if (textHidden) return 0; // don't reveal word boundaries in hidden text
			int i = Math.Clamp(position, 0, Text.Length);
			while (i > 0 && !IsWordChar(Text[i - 1])) i--;
			while (i > 0 && IsWordChar(Text[i - 1])) i--;
			return i;
		}

		int NextWordStart(int position)
		{
			if (textHidden) return Text.Length;
			int i = Math.Clamp(position, 0, Text.Length);
			while (i < Text.Length && IsWordChar(Text[i])) i++;
			while (i < Text.Length && !IsWordChar(Text[i])) i++;
			return i;
		}

		void SelectWordAt(int position)
		{
			if (textHidden)
			{
				isSelecting = true;
				selectionStart = 0;
				selectionEnd = cursorPosition = Text.Length;
				return;
			}

			int start = Math.Clamp(position, 0, Text.Length);
			int end = start;
			while (start > 0 && IsWordChar(Text[start - 1])) start--;
			while (end < Text.Length && IsWordChar(Text[end])) end++;

			isSelecting = true;
			selectionStart = start;
			selectionEnd = cursorPosition = end;
		}

		void MoveCursor(int position, bool extend)
		{
			ClampPositions();
			position = Math.Clamp(position, 0, Text.Length);
			if (position != cursorPosition || isSelecting != extend) RestartCursorBlink();

			if (extend)
			{
				if (!isSelecting)
				{
					isSelecting = true;
					selectionStart = cursorPosition;
				}
				selectionEnd = position;
			}
			else
			{
				isSelecting = false;
			}

			cursorPosition = position;
		}

		void ClampPositions()
		{
			cursorPosition = Math.Clamp(cursorPosition, 0, Text.Length);
			selectionStart = Math.Clamp(selectionStart, 0, Text.Length);
			selectionEnd = Math.Clamp(selectionEnd, 0, Text.Length);
		}

		public string SelectedText()
		{
			ClampPositions();
			if (!HasSelection) return "";
			return Text.Substring(SelectionMin, SelectionMax - SelectionMin);
		}

		// deletes the selection or the character before the cursor when nothing is selected
		public void DeleteText()
		{
			ClampPositions();
			RestartCursorBlink();
			if (!HasSelection)
			{
				isSelecting = false;
				if (cursorPosition > 0)
				{
					Text = Text.Remove(cursorPosition - 1, 1);
					cursorPosition--;
				}
				return;
			}

			int start = SelectionMin;
			Text = Text.Remove(start, SelectionMax - start);
			cursorPosition = start;
			isSelecting = false;
		}

		public void InsertText(string text)
		{
			if (HasSelection) DeleteText();
			ClampPositions();
			RestartCursorBlink();
			isSelecting = false;

			int room = Math.Max(0, maxChars - Text.Length);
			if (text.Length > room)
			{
				// don't keep half of a surrogate pair at the cut
				if (room > 0 && char.IsHighSurrogate(text[room - 1])) room--;
				text = text.Substring(0, room);
			}

			Text = Text.Insert(cursorPosition, text);
			cursorPosition += text.Length;
		}

		string DisplayText => textHidden ? new string('*', Text.Length) : Text;

		int IndexAtMouse()
		{
			string display = DisplayText;
			int x = GetRelativeMouseX() - TEXT_PADDING + scrollOffset;

			// nearest character edge; only whole characters are measured, and every edge is checked because
			// kerning and missing glyphs keep the widths from growing strictly
			int best = 0;
			int bestDistance = int.MaxValue;
			foreach (int boundary in CharBoundaries())
			{
				int distance = Math.Abs(MeasureTextWidth("Default", display.Substring(0, boundary)) - x);
				if (distance >= bestDistance) continue;
				bestDistance = distance;
				best = boundary;
			}
			return best;
		}

		void UpdateScrollOffset(string display)
		{
			int visibleWidth = Math.Max(0, Width - TEXT_PADDING * 2);
			int cursorX = MeasureTextWidth("Default", display.Substring(0, Math.Min(cursorPosition, display.Length)));
			int textWidth = MeasureTextWidth("Default", display);

			if (cursorX - scrollOffset > visibleWidth) scrollOffset = cursorX - visibleWidth;
			if (cursorX < scrollOffset) scrollOffset = cursorX;
			scrollOffset = Math.Clamp(scrollOffset, 0, Math.Max(0, textWidth - visibleWidth));
		}

		public override void Draw()
		{
			base.Draw();

			DrawAppearance("normal");

			ClampPositions();
			string display = DisplayText;
			UpdateScrollOffset(display);
			int textX = TEXT_PADDING - scrollOffset;

			if (HasSelection)
			{
				// both edges come from prefixes of the drawn string, so kerning and accents can't shift the box
				int selectionLeft = MeasureTextWidth("Default", display.Substring(0, SelectionMin));
				int selectionRight = MeasureTextWidth("Default", display.Substring(0, SelectionMax));
				DrawBox(textX + selectionLeft, 4, selectionRight - selectionLeft, Height - 8, Color.FromArgb(196, 181, 80));
			}

			Color textColor = Enabled ? Color.White : Color.FromArgb(121, 126, 121);
			int textHeight = MeasureTextHeight("Default", display);
			int textY = (Height / 2) - (textHeight / 2);

			DrawText("Default", display, textX, textY, textColor);

			// hide cursor while text is highlighted
			if (Focused && Enabled && !HasSelection && CursorBlinkOn)
			{
				int cursorX = MeasureTextWidth("Default", display.Substring(0, cursorPosition));
				DrawLine(textX + cursorX, 6, textX + cursorX, Height - 7, textColor);
			}
		}

		public Action<UIControl>? OnEnterPressed;
	}
}
