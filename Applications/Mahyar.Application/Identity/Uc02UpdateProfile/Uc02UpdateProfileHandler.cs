using System.Threading;
using System.Threading.Tasks;
using Mahyar.Application.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Application.Identity.Uc02UpdateProfile
{
    /// <summary>UC-02 Update User Profile. Orchestration only; business rules stay in the Domain.</summary>
    public sealed class Uc02UpdateProfileHandler : ICommandHandler<Uc02UpdateProfileCommand, Uc02UpdateProfileResult>
    {
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;

        public Uc02UpdateProfileHandler(IUserRepository users, IUnitOfWork unitOfWork)
        {
            _users = users;
            _unitOfWork = unitOfWork;
        }

        public async Task<Uc02UpdateProfileResult> HandleAsync(Uc02UpdateProfileCommand command, CancellationToken cancellationToken)
        {
            // (a) build the display name; the Domain value object rejects invalid input
            var displayName = DisplayName.Create(command.DisplayName);

            // (b) load the user; a missing user is not found
            var user = await _users.GetByIdAsync(UserId.From(command.UserId), cancellationToken);

            if (user is null)
                throw new NotFoundException("identity.user_not_found", "The user was not found.");

            // (c) replace the profile; a null bio or avatar clears the previous value
            user.UpdateProfile(displayName, command.Bio, command.AvatarUrl);

            // (d) save the changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // (e) return the profile as it now is
            return new Uc02UpdateProfileResult(
                user.Id.Value,
                user.Profile.DisplayName.Value,
                user.Profile.Bio,
                user.Profile.AvatarUrl);
        }
    }
}
