using System;


namespace hoZer
{
	sealed public class StateHook : StateHookBase
	{
		public void Add(Action callback) => Append(callback);

		public void Add(Action<State> callback) => Append(callback);

		public void Remove(Action callback) => Subtract(callback);

		public void Remove(Action<State> callback) => Subtract(callback);

		public void Set(StateHook source) => CopyFrom(source);

		public void Invoke(State self)
		{
			foreach (Delegate entry in Entries)
				switch (entry)
				{
					case Action callback:
						callback();
						break;

					case Action<State> callback:
						callback(self);
						break;
				};
		}

		public static implicit operator StateHook(Action callback) => new() { callback };

		public static implicit operator StateHook(Action<State> callback) => new() { callback };

		public static implicit operator Action<State>(StateHook hook)
			=> hook == null || hook.IsEmpty ? null : Copy(hook).Invoke;

		public static StateHook operator +(
			StateHook hook,
			Action callback)
		{
			StateHook sum = Copy(hook);
			sum.Add(callback);

			return sum;
		}

		public static StateHook operator +(
			StateHook hook,
			Action<State> callback)
		{
			StateHook sum = Copy(hook);
			sum.Add(callback);

			return sum;
		}

		public static StateHook operator -(
			StateHook hook,
			Action callback)
		{
			StateHook difference = Copy(hook);
			difference.Remove(callback);

			return difference;
		}

		public static StateHook operator -(
			StateHook hook,
			Action<State> callback)
		{
			StateHook difference = Copy(hook);
			difference.Remove(callback);

			return difference;
		}
	};
};
