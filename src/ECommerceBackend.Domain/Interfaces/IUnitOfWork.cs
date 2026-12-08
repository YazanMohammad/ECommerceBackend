using ECommerceBackend.Domain.Common;

namespace ECommerceBackend.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<T> Repository<T>() where T : BaseEntity;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default);
}
