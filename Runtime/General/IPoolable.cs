namespace hoZer
{
	public interface IPoolable
	{
		void OnTaken();

		void OnReturned();
	};
};
