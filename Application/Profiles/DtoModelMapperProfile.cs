using AutoMapper;
using Domain.Dto.Demo;
using Domain.Models.TableModels.Demo;

namespace Application.Profiles;

// PatchDto <-> TblModel maps, one #region per module.
public class DtoModelMapperProfile : Profile
{
    public DtoModelMapperProfile()
    {
        #region Demo

        CreateMap<NotesPatchDto, NotesTblModel>().ReverseMap();

        #endregion
    }
}
