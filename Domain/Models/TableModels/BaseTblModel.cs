using Domain.Enum;

namespace Domain.Models.TableModels;

// Base columns shared by every table. Stamped automatically by DbFirstDbContext.SaveChangesAsync.
public class BaseTblModel
{
    public int Status { get; set; } = (int)EnumCommonStatus.Active;
    public int CreatedBy { get; set; } = 0;
    public int LastModifiedBy { get; set; } = 0;
    public DateTime Sys_DateCreated { get; set; } = DateTime.UtcNow;
    public DateTime Sys_DateLastModified { get; set; } = DateTime.UtcNow;
}
