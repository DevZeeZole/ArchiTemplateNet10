using Application.UOW.Demo;

namespace Application.Factory.FactoryInterface.Demo;

public interface INotesFactory
{
    NotesCreateUow notesCreateUowFactory();
    NotesRetrieveUow notesRetrieveUowFactory();
    NotesRetrieveByIdUow notesRetrieveByIdUowFactory();
    NotesUpdateUow notesUpdateUowFactory();
    NotesDeleteUow notesDeleteUowFactory();
}
