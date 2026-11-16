using Application.Core;
using AutoMapper;
using Domain.IRepository.Demo;

namespace Application.UOW.Demo;

public class NotesRetrieveByIdUow : BaseUOW
{
    public readonly IMapper _mapper;
    private readonly INotesRepository _notesRepository;
    private int _noteId = 0;

    public NotesRetrieveByIdUow(INotesRepository notesRepository, IMapper mapper, IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
        _mapper = mapper;
        _notesRepository = notesRepository;
    }

    protected override async Task Execute()
    {
        var storeResult = await _notesRepository.GetNotesByIdAsync(_noteId);

        Result.Data = storeResult;
        Result.IsSuccessful = true;
        Result.ErrorCode = 200;
        Result.ErrorMessage = "Success, Note retrieved successfully!";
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
            throw new Exception("Invalid noteId!");
        }
    }
}
