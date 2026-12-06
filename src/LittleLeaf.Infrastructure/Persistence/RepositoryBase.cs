using System.Data;
using LittleLeaf.Application.Common;

namespace LittleLeaf.Infrastructure.Persistence;

public abstract class RepositoryBase
{
    private readonly IUnitOfWork _unitOfWork;

    protected RepositoryBase(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    protected async Task<(IDbConnection Connection, IDbTransaction? Transaction)> GetConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.EnsureOpenAsync(cancellationToken);
        return (_unitOfWork.Connection, _unitOfWork.Transaction);
    }
}
