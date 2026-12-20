using Mahyar.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Mahyar.Api.Background;

/// <summary>
/// Gives the ContentAdministrator role to the accounts whose emails are listed in the setting "Admin:Emails".
/// Runs once at start-up. The account must already exist (registered through the API) and be enabled, so no
/// password is ever kept in a setting. To add an administrator: register, list the email, restart the API.
/// Removing an email does not remove the role (do that in the database).
/// </summary>
public sealed class AdminBootstrapHostedService : IHostedService
{
    public const string RoleName = "ContentAdministrator";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminBootstrapHostedService> _logger;

    public AdminBootstrapHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<AdminBootstrapHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var emails = (_configuration.GetSection("Admin:Emails").Get<string[]>() ?? Array.Empty<string>())
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => email.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (emails.Count == 0)
        {
            return;
        }

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<MahyarAccount>>();

            if (!await roles.RoleExistsAsync(RoleName))
            {
                var created = await roles.CreateAsync(new IdentityRole<Guid>(RoleName));
                if (!created.Succeeded)
                {
                    _logger.LogError("The role {Role} could not be created.", RoleName);
                    return;
                }
            }

            foreach (var email in emails)
            {
                try
                {
                    var account = await users.FindByEmailAsync(email);
                    if (account is null || !account.IsEnabled)
                    {
                        _logger.LogWarning("Admin:Emails lists {Email}, but no enabled account has this email. Register it first.", email);
                        continue;
                    }

                    if (await users.IsInRoleAsync(account, RoleName))
                    {
                        continue;
                    }

                    var added = await users.AddToRoleAsync(account, RoleName);
                    if (added.Succeeded)
                    {
                        _logger.LogInformation("{Email} is now a {Role}.", email, RoleName);
                    }
                    else
                    {
                        _logger.LogError("{Email} could not be made a {Role}.", email, RoleName);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // one failing account must not stop the others
                    _logger.LogError(ex, "{Email} could not be made a {Role}.", email, RoleName);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // a database that is not ready must not stop the API from starting
            _logger.LogError(ex, "The administrator set-up failed.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
