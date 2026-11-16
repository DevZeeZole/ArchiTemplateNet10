using Application.Core;
using AutoMapper;
using Domain.Dto.Demo;
using Domain.IRepository.Demo;
using Domain.Models.TableModels.Demo;

namespace Application.UOW.Demo;

public class NotesCreateUow : BaseUOW
{
    public readonly IMapper _mapper;
    private NotesPatchDto _notesPatchDto = new NotesPatchDto();
    private readonly INotesRepository _notesRepository;

    public NotesCreateUow(INotesRepository notesRepository, IMapper mapper, IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
        _mapper = mapper;
        _notesRepository = notesRepository;
    }

    protected override async Task Execute()
    {
        NotesTblModel notesTblModel = _mapper.Map<NotesTblModel>(_notesPatchDto);
        var storeResult = await _notesRepository.CreateNotesAsync(notesTblModel);

        Result.Data = storeResult;
        Result.IsSuccessful = true;
        Result.ErrorCode = 200;
        Result.ErrorMessage = "Success, Note created successfully!";
    }

    public void SetInput(NotesPatchDto notesPatchDto)
    {
        _notesPatchDto = notesPatchDto;
        this.Validation();
    }

    private void Validation()
    {
        if (string.IsNullOrEmpty(_notesPatchDto.NoteDetails))
        {
            throw new Exception("Invalid Note details to proceed!");
        }
    }
}
