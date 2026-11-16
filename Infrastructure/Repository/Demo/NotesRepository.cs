using Application.Handlers;
using AutoMapper;
using Domain.IRepository.Demo;
using Domain.Models.TableModels.Demo;
using Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository.Demo;

public class NotesRepository : INotesRepository
{
    private readonly IMapper _mapper;
    private readonly DbFirstDbContext _context;

    public NotesRepository(IMapper mapper, DbFirstDbContext context)
    {
        _mapper = mapper;
        _context = context;
    }

    public async Task<NotesTblModel> CreateNotesAsync(NotesTblModel model)
    {
        try
        {
            Notes entity = new Notes
            {
                NoteDetails = model.NoteDetails,
                NoteDescription = model.NoteDescription ?? string.Empty,
                Status = model.Status
            };

            _context.Notes.Add(entity);
            await _context.SaveChangesAsync();

            return _mapper.Map<NotesTblModel>(entity);
        }
        catch (DbUpdateException ex)
        {
            string errorMessage = ex.InnerException?.Message ?? ex.Message;
            throw new RepositoryExceptionHandler($"Database error: {errorMessage}", ex);
        }
        catch (Exception e)
        {
            throw new RepositoryExceptionHandler("Unexpected error occurred while creating note", e);
        }
    }

    public async Task<NotesTblModel> GetNotesByIdAsync(int noteId)
    {
        try
        {
            var entity = await _context.Notes
                .FirstOrDefaultAsync(x => x.NoteId == noteId && x.Status != 3);

            if (entity == null)
            {
                throw new Exception("Note not found or is deleted.");
            }

            return _mapper.Map<NotesTblModel>(entity);
        }
        catch (DbUpdateException ex)
        {
            string errorMessage = ex.InnerException?.Message ?? ex.Message;
            throw new RepositoryExceptionHandler($"Database error: {errorMessage}", ex);
        }
        catch (Exception e)
        {
            throw new RepositoryExceptionHandler("Note not found or is deleted!", e);
        }
    }

    public async Task<List<NotesTblModel>> GetAllNotesAsync()
    {
        try
        {
            var entities = await _context.Notes
                .Where(x => x.Status != 3)
                .ToListAsync();

            return _mapper.Map<List<NotesTblModel>>(entities);
        }
        catch (DbUpdateException ex)
        {
            string errorMessage = ex.InnerException?.Message ?? ex.Message;
            throw new RepositoryExceptionHandler($"Database error: {errorMessage}", ex);
        }
        catch (Exception e)
        {
            throw new RepositoryExceptionHandler("Unexpected error occurred while retrieving notes", e);
        }
    }

    public async Task<NotesTblModel> UpdateNotesAsync(NotesTblModel model)
    {
        try
        {
            var entity = await _context.Notes
                .FirstOrDefaultAsync(x => x.NoteId == model.NoteId && x.Status != 3);

            if (entity == null)
            {
                throw new Exception("Note not found or is deleted.");
            }

            entity.NoteDetails = model.NoteDetails;
            entity.NoteDescription = model.NoteDescription ?? string.Empty;

            await _context.SaveChangesAsync();

            return _mapper.Map<NotesTblModel>(entity);
        }
        catch (DbUpdateException ex)
        {
            string errorMessage = ex.InnerException?.Message ?? ex.Message;
            throw new RepositoryExceptionHandler($"Database error: {errorMessage}", ex);
        }
        catch (Exception e)
        {
            throw new RepositoryExceptionHandler("Note not found or is deleted!", e);
        }
    }

    public async Task<bool> DeleteNotesAsync(int noteId)
    {
        try
        {
            var entity = await _context.Notes
                .FirstOrDefaultAsync(x => x.NoteId == noteId && x.Status != 3);

            if (entity == null)
            {
                throw new Exception($"Note {noteId} not found.");
            }

            // Converted to a soft delete (Status = 3) by DbFirstDbContext.SaveChangesAsync
            _context.Notes.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            string errorMessage = ex.InnerException?.Message ?? ex.Message;
            throw new RepositoryExceptionHandler($"Database error: {errorMessage}", ex);
        }
        catch (Exception e)
        {
            throw new RepositoryExceptionHandler("Note not found or already deleted", e);
        }
    }
}
