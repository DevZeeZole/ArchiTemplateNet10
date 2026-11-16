using System;
using System.Collections.Generic;

namespace Infrastructure.Data.Entities;

public partial class Notes
{
    public int NoteId { get; set; }

    public string NoteDetails { get; set; } = null!;

    public string NoteDescription { get; set; } = null!;

    public int Status { get; set; }

    public int CreatedBy { get; set; }

    public int LastModifiedBy { get; set; }

    public DateTime Sys_DateCreated { get; set; }

    public DateTime Sys_DateLastModified { get; set; }
}
