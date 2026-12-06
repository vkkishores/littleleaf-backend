using System.Data;
using LittleLeaf.Application.Abstractions.Persistence;
using LittleLeaf.Application.Common;

namespace LittleLeaf.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly IDbConnectionFactory _connectionFactory;
    private IDbConnection? _connection;
    private IDbTransaction? _transaction;
    private bool _disposed;

    public UnitOfWork(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public IDbConnection Connection =>
        _connection ?? throw new InvalidOperationException("Database connection is not open. Call EnsureOpenAsync first.");

    public IDbTransaction? Transaction => _transaction;

    public bool HasActiveTransaction => _transaction is not null;

    public async Task EnsureOpenAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
            return;

        _connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
    }

    public async Task BeginAsync(CancellationToken cancellationToken = default)
    {
        await EnsureOpenAsync(cancellationToken);
        if (_transaction is not null)
            return;

        _transaction = Connection.BeginTransaction();
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            return Task.CompletedTask;

        _transaction.Commit();
        _transaction.Dispose();
        _transaction = null;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            return Task.CompletedTask;

        _transaction.Rollback();
        _transaction.Dispose();
        _transaction = null;
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        if (_transaction is not null)
        {
            _transaction.Dispose();
            _transaction = null;
        }

        if (_connection is not null)
        {
            if (_connection is IAsyncDisposable asyncDisposable)
                await asyncDisposable.DisposeAsync();
            else
                _connection.Dispose();
            _connection = null;
        }

        _disposed = true;
    }
}
