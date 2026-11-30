namespace KGUI
{
	public sealed class TextTextureCache(Action<nint> destroyTexture)
	{
		public readonly record struct Key(string Font, string Text, int Argb);
		public readonly record struct Entry(nint Texture, int Width, int Height);

		readonly Dictionary<Key, Entry> _entries = [];
		readonly HashSet<Key> _usedThisFrame = [];

		public bool TryGet(Key key, out Entry entry)
		{
			if (!_entries.TryGetValue(key, out entry)) return false;
			_usedThisFrame.Add(key);
			return true;
		}

		public void Add(Key key, Entry entry)
		{
			_entries[key] = entry;
			_usedThisFrame.Add(key);
		}

		public void EndFrame()
		{
			if (_usedThisFrame.Count < _entries.Count)
			{
				foreach (Key key in _entries.Keys.Where(key => !_usedThisFrame.Contains(key)).ToList())
				{
					destroyTexture(_entries[key].Texture);
					_entries.Remove(key);
				}
			}
			_usedThisFrame.Clear();
		}

		public void Clear()
		{
			foreach (Entry entry in _entries.Values) destroyTexture(entry.Texture);
			_entries.Clear();
			_usedThisFrame.Clear();
		}
	}
}
