using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Entities;

// Scaffolded file. Regenerated from ZeeZoleAiDb (see CLAUDE.md, Commands).
public partial class DbFirstDbContext : DbContext
{
    public DbFirstDbContext()
    {
    }

    public DbFirstDbContext(DbContextOptions<DbFirstDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Notes> Notes { get; set; }

//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//        => optionsBuilder.UseSqlServer("Name=ConnectionStrings:DefaultConnectionV2");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notes>(entity =>
        {
            entity.HasKey(e => e.NoteId);

            entity.ToTable("Notes", "Demo");

            entity.Property(e => e.NoteDescription).HasMaxLength(50);
            entity.Property(e => e.NoteDetails).HasMaxLength(50);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
