using BeautySalon.Api.Models;

namespace BeautySalon.Api.Repositories;

/// <summary>Узагальнений контракт асинхронного CRUD-доступу до колекції MongoDB.</summary>
public interface IRepository<T> where T : class, IEntity
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(string id);
    Task<List<T>> GetByIdsAsync(IEnumerable<string> ids);
    Task CreateAsync(T entity);
    Task<bool> UpdateAsync(T entity);
    Task<bool> DeleteAsync(string id);
}

public interface IStylistRepository : IRepository<Stylist> { }

public interface ISalonServiceRepository : IRepository<SalonService> { }

public interface IMaterialRepository : IRepository<Material> { }

public interface IClientRepository : IRepository<Client>
{
    Task<Client?> GetByPhoneAsync(string phone);
}

public interface IAppointmentRepository : IRepository<AppointmentVisit>
{
    /// <summary>Активні (не скасовані й не закриті No-Show) записи майстра, що перетинають інтервал.</summary>
    Task<List<AppointmentVisit>> GetActiveByStylistAsync(string stylistId, DateTime from, DateTime to);
    Task<List<AppointmentVisit>> GetByClientAsync(string clientId);
}

public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByEmailAsync(string email);
    Task<AppUser?> GetByRefreshTokenAsync(string refreshToken);
    Task<bool> AnyAdminAsync();
}
