using Domain.Models.TableModels.Demo;

namespace Domain.IRepository.Demo;

public interface INotesRepository
{
    Task<NotesTblModel> CreateNotesAsync(NotesTblModel model);
    Task<NotesTblModel> GetNotesByIdAsync(int noteId);
    Task<List<NotesTblModel>> GetAllNotesAsync();
    Task<NotesTblModel> UpdateNotesAsync(NotesTblModel model);
    Task<bool> DeleteNotesAsync(int noteId);
}
