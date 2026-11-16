using Application.Core;

namespace Application.UOW.SystemDefaults;

// Startup defaults (seed data), run once per API start by InitializationService when
// appsettings StartupSettings:RunSystemDefaults is true. Runs in one transaction like every UOW.
// Every step must be idempotent: check first, insert only what is missing, so restarts never duplicate data.
// Add each module's defaults as a step in Execute() and inject its repository (e.g. the admin user in Stage 2).
public class SystemDefaultUow : BaseUOW
{
    private readonly List<string> _applied = new();

    public SystemDefaultUow(IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
    }

    protected override Task Execute()
    {
        // No system defaults are defined yet.

        Result.Data = _applied;
        Result.IsSuccessful = true;
        Result.ErrorCode = 200;
        Result.ErrorMessage = _applied.Count == 0
            ? "System defaults: nothing to apply."
            : $"System defaults applied: {string.Join(", ", _applied)}.";
        return Task.CompletedTask;
    }

    public void SetInput()
    {
    }
}
