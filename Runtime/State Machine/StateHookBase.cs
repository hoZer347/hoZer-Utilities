using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;


namespace hoZer
{
	public abstract class StateHookBase : IEnumerable<Delegate>
	{
		Delegate[] _entries = Array.Empty<Delegate>();

		public bool IsEmpty => _entries.Length == 0;

		protected ReadOnlySpan<Delegate> Entries => _entries;

		public void Clear() => _entries = Array.Empty<Delegate>();

		public IEnumerator<Delegate> GetEnumerator() => ((IEnumerable<Delegate>)_entries).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		protected static _Hook Copy<_Hook>(_Hook source)
			where _Hook : StateHookBase, new()
		{
			_Hook copy = new();
			copy.CopyFrom(source);

			return copy;
		}

		protected void CopyFrom(StateHookBase source) => _entries = source?._entries ?? Array.Empty<Delegate>();

		protected void Append(Delegate callback)
		{
			if (callback != null)
				_entries = _entries.Concat(callback.GetInvocationList()).ToArray();
		}

		protected void Subtract(Delegate callback)
		{
			if (callback == null)
				return;

			Delegate[] removed = callback.GetInvocationList();

			for (int start = _entries.Length - removed.Length; start >= 0; --start)
				if (_entries.Skip(start).Take(removed.Length).SequenceEqual(removed))
				{
					_entries = _entries.Take(start).Concat(_entries.Skip(start + removed.Length)).ToArray();

					return;
				};
		}
	};
};
