using System.Text;
using Domain.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Data.Entities;

// Hand-written half of DbFirstDbContext. Kept separate so it survives re-scaffolding.
public partial class DbFirstDbContext
{
    private readonly IUserContextService? _userContextService;
    private readonly IDbTransactionLogger? _transactionLogger;

    public DbFirstDbContext(
        DbContextOptions<DbFirstDbContext> options,
        IUserContextService userContextService,
        IDbTransactionLogger transactionLogger)
        : base(options)
    {
        _userContextService = userContextService;
        _transactionLogger = transactionLogger;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = config.GetConnectionString("DefaultConnectionV2");
            optionsBuilder.UseSqlServer(connectionString);
        }
    }

    // Model tweaks that must survive re-scaffolding go here.
    // e.g. a non-nullable bool with a DB default of true: EF treats false as "not set" on insert and lets the
    // DB default win, so force it with: modelBuilder.Entity<X>(e => e.Property(p => p.IsActive).ValueGeneratedNever());
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
    }

    public int CurrentUserId => _userContextService?.GetCurrentUserId() ?? 0;

    private bool _isTransactionLogSuppressed;

    // Skips the per-row DB transaction log for bulk saves (audit fields are still stamped).
    // Usage: using (_context.SuppressTransactionLog()) { ... await _context.SaveChangesAsync(); }
    public IDisposable SuppressTransactionLog()
    {
        _isTransactionLogSuppressed = true;
        return new TransactionLogSuppression(this);
    }

    private sealed class TransactionLogSuppression : IDisposable
    {
        private readonly DbFirstDbContext _context;
        public TransactionLogSuppression(DbFirstDbContext context) => _context = context;
        public void Dispose() => _context._isTransactionLogSuppressed = false;
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            HandleEntity(entry);
        }

        if (!_isTransactionLogSuppressed && _transactionLogger != null)
        {
            var logs = new List<(string LogMessage, string EntityName)>();
            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Unchanged || entry.State == EntityState.Detached)
                    continue;

                logs.Add((BuildLog(entry), entry.Entity.GetType().Name));
            }

            foreach (var (logMessage, entityName) in logs)
            {
                await _transactionLogger.LogAsync(logMessage, entityName);
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    // Stamps Status / audit columns and turns Remove() into a soft delete (Status = 3).
    private void HandleEntity(EntityEntry entry)
    {
        var entity = entry.Entity;
        var statusProperty = entity.GetType().GetProperty("Status");
        var createDateProperty = entity.GetType().GetProperty("Sys_DateCreated");
        var modifyDateProperty = entity.GetType().GetProperty("Sys_DateLastModified");
        var createdByProperty = entity.GetType().GetProperty("CreatedBy");
        var lastModifiedByProperty = entity.GetType().GetProperty("LastModifiedBy");

        int currentUserId = CurrentUserId;

        if (statusProperty == null || createDateProperty == null || modifyDateProperty == null)
            return;

        if (entry.State == EntityState.Added)
        {
            if ((int?)statusProperty.GetValue(entity) == 0)
                statusProperty.SetValue(entity, 1);

            createDateProperty.SetValue(entity, DateTime.UtcNow);
            modifyDateProperty.SetValue(entity, DateTime.UtcNow);

            createdByProperty?.SetValue(entity, currentUserId);
            lastModifiedByProperty?.SetValue(entity, currentUserId);
        }
        else if (entry.State == EntityState.Modified)
        {
            modifyDateProperty.SetValue(entity, DateTime.UtcNow);
            lastModifiedByProperty?.SetValue(entity, currentUserId);
        }
        else if (entry.State == EntityState.Deleted)
        {
            statusProperty.SetValue(entity, 3);
            entry.State = EntityState.Modified;
            modifyDateProperty.SetValue(entity, DateTime.UtcNow);
            lastModifiedByProperty?.SetValue(entity, currentUserId);
        }
    }

    public async Task SoftDeleteRangeAsync<TEntity>(IEnumerable<TEntity> entities) where TEntity : class
    {
        foreach (var entity in entities)
        {
            var statusProperty = entity.GetType().GetProperty("Status");
            if (statusProperty != null)
            {
                statusProperty.SetValue(entity, 3);
                Entry(entity).State = EntityState.Modified;
            }
        }
        await SaveChangesAsync();
    }

    private string BuildLog(EntityEntry entry)
    {
        var logBuilder = new StringBuilder();
        logBuilder.AppendLine($"[{DateTime.UtcNow:O}] UserId={CurrentUserId}");
        logBuilder.AppendLine($"Entity: {entry.Entity.GetType().Name}");
        logBuilder.AppendLine($"Action: {entry.State}");
        logBuilder.AppendLine("Changes:");

        foreach (var prop in entry.Properties)
        {
            if (prop.IsModified || entry.State == EntityState.Added)
            {
                // Never write password values into the log.
                var isSecret = prop.Metadata.Name.Contains("Password", StringComparison.OrdinalIgnoreCase);
                var original = isSecret ? "***" : prop.OriginalValue;
                var current = isSecret ? "***" : prop.CurrentValue;
                logBuilder.AppendLine($"  - {prop.Metadata.Name}: '{original}' -> '{current}'");
            }
        }

        return logBuilder.ToString();
    }
}
