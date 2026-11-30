namespace KGUI
{
	[Flags]
	public enum KeyModifier
	{
		Unknown = 0,
		Shift = 1 << 0,
		LeftShift = 1 << 1,
		RightShift = 1 << 2,
		CapsLock = 1 << 3,
		Control = 1 << 4,
		LeftControl = 1 << 5,
		RightControl = 1 << 6,
		Alt = 1 << 7,
		LeftAlt = 1 << 8,
		RightAlt = 1 << 9,
	}
}