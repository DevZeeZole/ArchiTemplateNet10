using Application.Core;
using AutoMapper;
using Domain.IRepository.Demo;

namespace Application.UOW.Demo;

public class NotesRetrieveUow : BaseUOW
{
    public readonly IMapper _mapper;
    private readonly INotesRepository _notesRepository;

    public NotesRetrieveUow(INotesRepository notesRepository, IMapper mapper, IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
        _mapper = mapper;
        _notesRepository = notesRepository;
    }

    protected override async Task Execute()
    {
        var storeResult = await _notesRepository.GetAllNotesAsync();

        Result.Data = storeResult;
        Result.IsSuccessful = true;
        Result.ErrorCode = 200;
        Result.ErrorMessage = "Success, Notes retrieved successfully!";
    }

    public void SetInput()
    {
        this.Validation();
    }

    private void Validation()
    {
    }
}
