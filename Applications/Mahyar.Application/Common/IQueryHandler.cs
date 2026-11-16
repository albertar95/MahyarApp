using System.Threading;
using System.Threading.Tasks;

namespace Mahyar.Application.Common
{
    /// <summary>Handles one query (a read-only use case).</summary>
    public interface IQueryHandler<in TQuery, TResult>
    {
        Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
    }
}
