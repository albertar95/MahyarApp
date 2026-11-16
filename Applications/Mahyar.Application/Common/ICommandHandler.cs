using System.Threading;
using System.Threading.Tasks;

namespace Mahyar.Application.Common
{
    /// <summary>Handles one command (a use case that changes state).</summary>
    public interface ICommandHandler<in TCommand, TResult>
    {
        Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
    }
}
