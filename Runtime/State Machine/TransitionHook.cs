using System;


namespace hoZer
{
	sealed public class TransitionHook : StateHookBase
	{
		public void Add(Action callback) => Append(callback);

		public void Add(Action<State> callback) => Append(callback);

		public void Add(Action<State, State> callback) => Append(callback);

		public void Remove(Action callback) => Subtract(callback);

		public void Remove(Action<State> callback) => Subtract(callback);

		public void Remove(Action<State, State> callback) => Subtract(callback);

		public void Set(TransitionHook source) => CopyFrom(source);

		public void Invoke(
			State other,
			State self)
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

					case Action<State, State> callback:
						callback(other, self);
						break;
				};
		}

		public static implicit operator TransitionHook(Action callback) => new() { callback };

		public static implicit operator TransitionHook(Action<State> callback) => new() { callback };

		public static implicit operator TransitionHook(Action<State, State> callback) => new() { callback };

		public static implicit operator Action<State, State>(TransitionHook hook)
			=> hook == null || hook.IsEmpty ? null : Copy(hook).Invoke;

		public static TransitionHook operator +(
			TransitionHook hook,
			Action callback)
		{
			TransitionHook sum = Copy(hook);
			sum.Add(callback);

			return sum;
		}

		public static TransitionHook operator +(
			TransitionHook hook,
			Action<State> callback)
		{
			TransitionHook sum = Copy(hook);
			sum.Add(callback);

			return sum;
		}

		public static TransitionHook operator +(
			TransitionHook hook,
			Action<State, State> callback)
		{
			TransitionHook sum = Copy(hook);
			sum.Add(callback);

			return sum;
		}

		public static TransitionHook operator -(
			TransitionHook hook,
			Action callback)
		{
			TransitionHook difference = Copy(hook);
			difference.Remove(callback);

			return difference;
		}

		public static TransitionHook operator -(
			TransitionHook hook,
			Action<State> callback)
		{
			TransitionHook difference = Copy(hook);
			difference.Remove(callback);

			return difference;
		}

		public static TransitionHook operator -(
			TransitionHook hook,
			Action<State, State> callback)
		{
			TransitionHook difference = Copy(hook);
			difference.Remove(callback);

			return difference;
		}
	};
};
