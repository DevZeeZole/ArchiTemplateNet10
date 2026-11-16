using Domain.Models.TableModels.Demo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.DBContextConfigurations.Demo;

public class NotesConfiguration : IEntityTypeConfiguration<NotesTblModel>
{
    public void Configure(EntityTypeBuilder<NotesTblModel> builder)
    {
        builder.ToTable("Notes", "Demo");

        builder.HasKey(x => x.NoteId);

        builder.Property(x => x.NoteId)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.NoteDetails)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.NoteDescription)
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasDefaultValue(0);

        builder.Property(x => x.LastModifiedBy)
            .HasDefaultValue(0);

        builder.Property(x => x.Sys_DateCreated)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(x => x.Sys_DateLastModified)
            .IsRequired()
            .HasColumnType("datetime2");
    }
}
