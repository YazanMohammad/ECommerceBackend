using System.Collections.Concurrent;
using ECommerceBackend.Domain.Common;
using ECommerceBackend.Domain.Interfaces;
using ECommerceBackend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();
    private bool _disposed;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<T> Repository<T>() where T : BaseEntity
    {
        return (IGenericRepository<T>)_repositories.GetOrAdd(typeof(T),
            _ => new GenericRepository<T>(_context));
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    // Callbacks must contain database work only: serialization retries re-run the callback.
    public async Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
            try
            {
                // InMemory is for offline fixtures; production DI selects Npgsql exclusively.
                if (_context.Database.IsRelational())
                    transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
                var result = await work();
                if (transaction != null) await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception error) when (attempt < 2 && error.GetBaseException() is Npgsql.PostgresException
                { SqlState: Npgsql.PostgresErrorCodes.SerializationFailure or Npgsql.PostgresErrorCodes.DeadlockDetected })
            {
                _context.ChangeTracker.Clear();
            }
            finally
            {
                if (transaction != null) await transaction.DisposeAsync();
            }
            await Task.Delay(25 * (attempt + 1), cancellationToken);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _context.Dispose();
            _disposed = true;
        }
    }
}
