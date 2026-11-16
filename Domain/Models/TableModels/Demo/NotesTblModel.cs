namespace Domain.Models.TableModels.Demo;

public class NotesTblModel : BaseTblModel
{
    public int NoteId { get; set; }

    public string NoteDetails { get; set; } = string.Empty;

    public string NoteDescription { get; set; } = string.Empty;
}
