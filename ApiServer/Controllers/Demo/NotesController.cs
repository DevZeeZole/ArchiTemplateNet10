using ApiServer.Common;
using Application.Factory.FactoryInterface.Demo;
using AutoMapper;
using Domain.Dto.Common;
using Domain.Dto.Demo;
using Microsoft.AspNetCore.Mvc;

namespace ApiServer.Controllers.Demo;

// Reference module (Demo / Notes): the full Controller -> Factory -> UOW -> Repository pattern.
// Bodies are plain DTOs; payload encryption is done by NetworkSecurityMiddleware (Documentation/NetworkSecurity.md).

[Route(ApplicationRoute.NotesRoutes.NotesRouteRoot)]
[ApiController]
public class NotesController : Controller
{
    private readonly INotesFactory _notesFactory;
    private readonly IMapper _mapper;

    public NotesController(INotesFactory notesFactory, IMapper mapper)
    {
        _notesFactory = notesFactory;
        _mapper = mapper;
    }

    [HttpPost]
    [Route(ApplicationRoute.NotesRoutes.SaveNotes)]
    public async Task<ApiResponseDto<object>> CreateNotes([FromBody] NotesPatchDto notesPatchDto)
    {
        ApiResponseDto<object> apiResponseDto = new ApiResponseDto<object>();

        try
        {
            var notesCreateUow = _notesFactory.notesCreateUowFactory();
            notesCreateUow.SetInput(notesPatchDto);
            ResultDto<object> resultDto = await notesCreateUow.RunAsync();
            apiResponseDto = _mapper.Map<ApiResponseDto<object>>(resultDto);
        }
        catch (Exception ex)
        {
            apiResponseDto.Data = null;
            apiResponseDto.IsSuccessful = false;
            apiResponseDto.ErrorMessage = ex.Message;
            apiResponseDto.ErrorCode = 500;
        }

        return apiResponseDto;
    }

    [HttpGet]
    [Route(ApplicationRoute.NotesRoutes.GetAllNotes)]
    public async Task<ApiResponseDto<object>> GetAllNotes()
    {
        ApiResponseDto<object> apiResponseDto = new ApiResponseDto<object>();

        try
        {
            var notesRetrieveUow = _notesFactory.notesRetrieveUowFactory();
            notesRetrieveUow.SetInput();
            ResultDto<object> resultDto = await notesRetrieveUow.RunAsync();
            apiResponseDto = _mapper.Map<ApiResponseDto<object>>(resultDto);
        }
        catch (Exception ex)
        {
            apiResponseDto.Data = null;
            apiResponseDto.IsSuccessful = false;
            apiResponseDto.ErrorMessage = ex.Message;
            apiResponseDto.ErrorCode = 500;
        }

        return apiResponseDto;
    }

    [HttpGet]
    [Route(ApplicationRoute.NotesRoutes.GetNotesById)]
    public async Task<ApiResponseDto<object>> GetNotesById(int noteId)
    {
        ApiResponseDto<object> apiResponseDto = new ApiResponseDto<object>();

        try
        {
            var notesRetrieveByIdUow = _notesFactory.notesRetrieveByIdUowFactory();
            notesRetrieveByIdUow.SetInput(noteId);
            ResultDto<object> resultDto = await notesRetrieveByIdUow.RunAsync();
            apiResponseDto = _mapper.Map<ApiResponseDto<object>>(resultDto);
        }
        catch (Exception ex)
        {
            apiResponseDto.Data = null;
            apiResponseDto.IsSuccessful = false;
            apiResponseDto.ErrorMessage = ex.Message;
            apiResponseDto.ErrorCode = 500;
        }

        return apiResponseDto;
    }

    [HttpPut]
    [Route(ApplicationRoute.NotesRoutes.UpdateNotes)]
    public async Task<ApiResponseDto<object>> UpdateNotes([FromBody] NotesPatchDto notesPatchDto)
    {
        ApiResponseDto<object> apiResponseDto = new ApiResponseDto<object>();

        try
        {
            var notesUpdateUow = _notesFactory.notesUpdateUowFactory();
            notesUpdateUow.SetInput(notesPatchDto);
            ResultDto<object> resultDto = await notesUpdateUow.RunAsync();
            apiResponseDto = _mapper.Map<ApiResponseDto<object>>(resultDto);
        }
        catch (Exception ex)
        {
            apiResponseDto.Data = null;
            apiResponseDto.IsSuccessful = false;
            apiResponseDto.ErrorMessage = ex.Message;
            apiResponseDto.ErrorCode = 500;
        }

        return apiResponseDto;
    }

    [HttpDelete]
    [Route(ApplicationRoute.NotesRoutes.DeleteNotesById)]
    public async Task<ApiResponseDto<object>> DeleteNotes([FromBody] NotesPatchDto notesPatchDto)
    {
        ApiResponseDto<object> apiResponseDto = new ApiResponseDto<object>();

        try
        {
            var notesDeleteUow = _notesFactory.notesDeleteUowFactory();
            notesDeleteUow.SetInput(notesPatchDto.NoteId ?? 0);
            ResultDto<object> resultDto = await notesDeleteUow.RunAsync();
            apiResponseDto = _mapper.Map<ApiResponseDto<object>>(resultDto);
        }
        catch (Exception ex)
        {
            apiResponseDto.Data = null;
            apiResponseDto.IsSuccessful = false;
            apiResponseDto.ErrorMessage = ex.Message;
            apiResponseDto.ErrorCode = 500;
        }

        return apiResponseDto;
    }
}
