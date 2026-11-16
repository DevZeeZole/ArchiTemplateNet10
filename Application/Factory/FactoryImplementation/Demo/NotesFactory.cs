using Application.Core;
using Application.Factory.FactoryInterface.Demo;
using Application.UOW.Demo;
using AutoMapper;
using Domain.IRepository.Demo;

namespace Application.Factory.FactoryImplementation.Demo;

public class NotesFactory : INotesFactory
{
    private readonly INotesRepository _notesRepository;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;

    public NotesFactory(INotesRepository notesRepository, IMapper mapper, IUnitOfWork unitOfWork)
    {
        _notesRepository = notesRepository;
        _mapper = mapper;
        _unitOfWork = unitOfWork;
    }

    public NotesCreateUow notesCreateUowFactory()
    {
        return new NotesCreateUow(_notesRepository, _mapper, _unitOfWork);
    }

    public NotesRetrieveUow notesRetrieveUowFactory()
    {
        return new NotesRetrieveUow(_notesRepository, _mapper, _unitOfWork);
    }

    public NotesRetrieveByIdUow notesRetrieveByIdUowFactory()
    {
        return new NotesRetrieveByIdUow(_notesRepository, _mapper, _unitOfWork);
    }

    public NotesUpdateUow notesUpdateUowFactory()
    {
        return new NotesUpdateUow(_notesRepository, _mapper, _unitOfWork);
    }

    public NotesDeleteUow notesDeleteUowFactory()
    {
        return new NotesDeleteUow(_notesRepository, _mapper, _unitOfWork);
    }
}
