using BeautySalon.Api.Models;
using BeautySalon.Api.Settings;
using MongoDB.Driver;

namespace BeautySalon.Api.Repositories;

public class StylistRepository(IMongoDatabase db)
    : MongoRepository<Stylist>(db, CollectionNames.Stylists), IStylistRepository;

public class SalonServiceRepository(IMongoDatabase db)
    : MongoRepository<SalonService>(db, CollectionNames.SalonServices), ISalonServiceRepository;

public class MaterialRepository(IMongoDatabase db)
    : MongoRepository<Material>(db, CollectionNames.Materials), IMaterialRepository;

public class ClientRepository(IMongoDatabase db)
    : MongoRepository<Client>(db, CollectionNames.Clients), IClientRepository
{
    public async Task<Client?> GetByPhoneAsync(string phone) =>
        await Collection.Find(c => c.Phone == phone).FirstOrDefaultAsync();
}

public class AppointmentRepository(IMongoDatabase db)
    : MongoRepository<AppointmentVisit>(db, CollectionNames.Appointments), IAppointmentRepository
{
    private static readonly VisitStatus[] InactiveStatuses = { VisitStatus.Cancelled, VisitStatus.NoShow };

    public async Task<List<AppointmentVisit>> GetActiveByStylistAsync(string stylistId, DateTime from, DateTime to) =>
        await Collection.Find(v =>
                v.StylistId == stylistId
                && !InactiveStatuses.Contains(v.Status)
                && v.StartTime < to
                && v.EndTime > from)
            .ToListAsync();

    public async Task<List<AppointmentVisit>> GetByClientAsync(string clientId) =>
        await Collection.Find(v => v.ClientId == clientId).ToListAsync();
}

public class UserRepository(IMongoDatabase db)
    : MongoRepository<AppUser>(db, CollectionNames.Users), IUserRepository
{
    public async Task<AppUser?> GetByEmailAsync(string email) =>
        await Collection.Find(u => u.Email == email.ToLowerInvariant()).FirstOrDefaultAsync();

    public async Task<AppUser?> GetByRefreshTokenAsync(string refreshToken) =>
        await Collection.Find(u => u.RefreshToken == refreshToken).FirstOrDefaultAsync();

    public async Task<bool> AnyAdminAsync() =>
        await Collection.Find(u => u.Role == Roles.Admin).AnyAsync();
}
