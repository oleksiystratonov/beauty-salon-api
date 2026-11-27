using BeautySalon.Api.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BeautySalon.Api.Repositories;

/// <summary>Базова реалізація репозиторію через IMongoCollection&lt;T&gt;.</summary>
public class MongoRepository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly IMongoCollection<T> Collection;

    public MongoRepository(IMongoDatabase database, string collectionName)
    {
        Collection = database.GetCollection<T>(collectionName);
    }

    protected static FilterDefinition<T> ById(string id) =>
        Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));

    public virtual async Task<List<T>> GetAllAsync() =>
        await Collection.Find(FilterDefinition<T>.Empty).ToListAsync();

    public virtual async Task<T?> GetByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return null;
        return await Collection.Find(ById(id)).FirstOrDefaultAsync();
    }

    public virtual async Task<List<T>> GetByIdsAsync(IEnumerable<string> ids)
    {
        var objectIds = ids
            .Where(i => ObjectId.TryParse(i, out _))
            .Distinct()
            .Select(ObjectId.Parse)
            .ToList();
        if (objectIds.Count == 0) return new List<T>();
        return await Collection.Find(Builders<T>.Filter.In("_id", objectIds)).ToListAsync();
    }

    public virtual async Task CreateAsync(T entity) =>
        await Collection.InsertOneAsync(entity);

    public virtual async Task<bool> UpdateAsync(T entity)
    {
        if (entity.Id is null || !ObjectId.TryParse(entity.Id, out _)) return false;
        var result = await Collection.ReplaceOneAsync(ById(entity.Id), entity);
        return result.MatchedCount > 0;
    }

    public virtual async Task<bool> DeleteAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return false;
        var result = await Collection.DeleteOneAsync(ById(id));
        return result.DeletedCount > 0;
    }
}
