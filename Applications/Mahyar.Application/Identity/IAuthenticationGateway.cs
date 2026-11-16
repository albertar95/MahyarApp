using System.Threading;
using System.Threading.Tasks;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity
{
    /// <summary>
    /// Port that checks login credentials against the identity account (ADR-002 point 4). Implemented in Mahyar.Infrastructure.
    /// </summary>
    public interface IAuthenticationGateway
    {
        Task<AuthenticationResult> AuthenticateAsync(Email email, string password, CancellationToken cancellationToken);
    }
}
