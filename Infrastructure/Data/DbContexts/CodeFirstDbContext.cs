using Domain.Models.TableModels.Demo;
using Infrastructure.Data.DBContextConfigurations.Demo;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.DbContexts;

// Schema source of truth: TblModels + configurations -> migrations.
// Runtime reads/writes go through DbFirstDbContext (scaffolded from the migrated DB).
// DbSets and ApplyConfiguration calls are added per module (#region <Module>).
public class CodeFirstDbContext : DbContext
{
    public CodeFirstDbContext(DbContextOptions<CodeFirstDbContext> options)
        : base(options)
    {
    }

    public CodeFirstDbContext() { }

    #region Demo

    public DbSet<NotesTblModel> Notes { get; set; }

    #endregion

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        #region Demo

        modelBuilder.ApplyConfiguration(new NotesConfiguration());

        #endregion
    }
}
