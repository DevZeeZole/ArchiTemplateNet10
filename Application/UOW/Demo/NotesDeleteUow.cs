using Application.Core;
using AutoMapper;
using Domain.IRepository.Demo;

namespace Application.UOW.Demo;

public class NotesDeleteUow : BaseUOW
{
    public readonly IMapper _mapper;
    private int _noteId = 0;
    private readonly INotesRepository _notesRepository;

    public NotesDeleteUow(INotesRepository notesRepository, IMapper mapper, IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
        _mapper = mapper;
        _notesRepository = notesRepository;
    }

    protected override async Task Execute()
    {
        var storeResult = await _notesRepository.DeleteNotesAsync(_noteId);

        Result.Data = storeResult;
        Result.IsSuccessful = true;
        Result.ErrorCode = 200;
        Result.ErrorMessage = "Success, Note deleted successfully!";
    }

    public void SetInput(int noteId)
    {
        _noteId = noteId;
        this.Validation();
    }

    private void Validation()
    {
        if (!(_noteId > 0))
        {
            throw new Exception("Invalid Note to proceed!");
        }
    }
}
