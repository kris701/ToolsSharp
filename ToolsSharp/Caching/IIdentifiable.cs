namespace ToolsSharp.Caching
{
	/// <summary>
	/// Interface with a model that has a unique identifier
	/// </summary>
	public interface IIdentifiable
	{
		/// <summary>
		/// Unique identifier
		/// </summary>
		public Guid ID { get; set; }
	}
}
