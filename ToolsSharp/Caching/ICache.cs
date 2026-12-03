namespace ToolsSharp.Caching
{
	/// <summary>
	/// Simple interface for a cache system that has a "list" version and a "normal" version of a model
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <typeparam name="TList"></typeparam>
	public interface ICache<T, TList> where TList : IIdentifiable
	{
		/// <summary>
		/// Get a single "normal" item
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		public Task<T> Get(Guid id);
		/// <summary>
		/// Get all "list" items
		/// </summary>
		/// <returns></returns>
		public Task<List<TList>> GetAll();
	}
}
