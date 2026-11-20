using Mahyar.Application.Identity;
using Mahyar.Domain.Identity;
using Mahyar.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Mahyar.Persistence.Identity
{
    /// <summary>
    /// EF Core implementation of IUserRepository. Used by UC-01 (Register User) to check
    /// that an email is free and to add the new User aggregate, by the UC-01 compensation and by the
    /// orphan-account clean-up to remove a User (ADR-002 point 3, S3); saving is done by the unit of work.
    /// </summary>
    public sealed class UserRepository : IUserRepository
    {
        private readonly MahyarDbContext _context;

        public UserRepository(MahyarDbContext context)
        {
            _context = context;
        }

        public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
        {
            return _context.Users
                .Include(user => user.Profile)
                .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
        }

        public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken)
        {
            return _context.Users.AnyAsync(user => user.Email == email, cancellationToken);
        }

        public void Add(User user)
        {
            _context.Users.Add(user);
        }

        public void Remove(User user)
        {
            _context.Users.Remove(user);
        }
    }
}
