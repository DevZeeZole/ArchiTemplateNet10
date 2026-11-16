using Application.Core;
using Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Core;

public class UnitOfWork : IUnitOfWork
{
    private readonly DbFirstDbContext _context;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(DbFirstDbContext context)
    {
        _context = context;
    }

    public void BeginTransaction()
    {
        _transaction = _context.Database.BeginTransaction();
    }

    public async Task CommitAsync()
    {
        await _context.SaveChangesAsync();
        await _transaction!.CommitAsync();
    }

    public async Task RollbackAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
