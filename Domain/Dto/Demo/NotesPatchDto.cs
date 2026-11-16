namespace Domain.Dto.Demo;

public class NotesPatchDto
{
    public int? NoteId { get; set; }
    public string? NoteDetails { get; set; }
    public string? NoteDescription { get; set; } = string.Empty;
}
