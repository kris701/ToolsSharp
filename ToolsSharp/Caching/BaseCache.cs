using System.Collections.Concurrent;

namespace ToolsSharp.Caching
{
	/// <summary>
	/// Base implementation
	/// </summary>
	/// <typeparam name="TList"></typeparam>
	public abstract class BaseCache<TList> : ICache<TList>
		where TList : IIdentifiable
	{
		private DateTime _lastListItemsUpdate = DateTime.MinValue;
		private List<TList> _listItems = new List<TList>();
		private readonly TimeSpan _listItemLifespan;
		private readonly SemaphoreSlim _listMut = new SemaphoreSlim(1);

		/// <summary>
		/// Main Constructor
		/// </summary>
		/// <param name="listItemLifetime"></param>
		public BaseCache(TimeSpan listItemLifetime)
		{
			_listItemLifespan = listItemLifetime;
		}

		/// <summary>
		/// Get all "list" items
		/// </summary>
		/// <returns></returns>
		public async Task<List<TList>> GetAll()
		{
			await CheckAndUpdateListCache();
			return new List<TList>(_listItems);
		}

		private async Task CheckAndUpdateListCache()
		{
			if (DateTime.UtcNow > _lastListItemsUpdate + _listItemLifespan)
			{
				await _listMut.WaitAsync();
				if (!(DateTime.UtcNow > _lastListItemsUpdate + _listItemLifespan))
				{
					_listMut.Release();
					return;
				}

				_listItems = await GetListItems();

				_lastListItemsUpdate = DateTime.UtcNow;
				_listMut.Release();
			}
		}

		/// <summary>
		/// Method to get all "list" items
		/// </summary>
		/// <returns></returns>
		protected abstract Task<List<TList>> GetListItems();
	}

	/// <summary>
	/// Base implementation
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <typeparam name="TList"></typeparam>
	public abstract class BaseCache<T, TList> : BaseCache<TList>, ICache<T,TList>
		where TList : IIdentifiable
	{
		private readonly ConcurrentDictionary<Guid, CacheItem> _items = new ConcurrentDictionary<Guid, CacheItem>();
		private readonly TimeSpan _itemLifespan;

		/// <summary>
		/// Main Constructor
		/// </summary>
		/// <param name="itemLifespan"></param>
		/// <param name="listItemLifetime"></param>
		public BaseCache(TimeSpan itemLifespan, TimeSpan listItemLifetime) : base(listItemLifetime)
		{
			_itemLifespan = itemLifespan;
		}

		/// <summary>
		/// Get a single "normal" item
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		public async Task<T> Get(Guid id)
		{
			CacheItem? item = null;
			if (_items.TryGetValue(id, out item))
			{
				if (DateTime.UtcNow > item.Timestamp + _itemLifespan)
				{
					await item.Mutex.WaitAsync();
					if (!(DateTime.UtcNow > item.Timestamp + _itemLifespan))
					{
						item.Mutex.Release();
						if (_items.TryGetValue(id, out item))
							return item.Value;
						throw new Exception("Could not fetch item!");
					}

					item.Value = await GetItem(id);
					item.Timestamp = DateTime.UtcNow;

					_items.AddOrUpdate(
						id,
						item,
						(i, n) => item);
					item.Mutex.Release();

					return item.Value;
				}
				else
					return item.Value;
			}
			else
			{
				var fetched = await GetItem(id);
				if (fetched == null)
					throw new Exception("Could not fetch item!");
				var newCacheItem = new CacheItem(fetched, DateTime.UtcNow);
				_items.AddOrUpdate(
					id,
					newCacheItem,
					(i, n) =>
					{
						n.Mutex.Release();
						n.Dispose();
						return newCacheItem;
					});
				return fetched;
			}
		}

		/// <summary>
		/// Method to get a single "normal" item
		/// </summary>
		/// <param name="id"></param>
		/// <returns></returns>
		protected abstract Task<T> GetItem(Guid id);

		private class CacheItem : IDisposable
		{
			public T Value { get; set; }
			public DateTime Timestamp { get; set; }
			public SemaphoreSlim Mutex { get; } = new SemaphoreSlim(1);

			public CacheItem(T item, DateTime timestamp)
			{
				Value = item;
				Timestamp = timestamp;
			}

			public void Dispose()
			{
				Mutex.Dispose();
			}
		}
	}
}
