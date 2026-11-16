using AutoMapper;
using Domain.Models.TableModels.Demo;
using Infrastructure.Data.Entities;

namespace Infrastructure.Profiles;

// Entity -> TblModel only. Repositories never use the mapper to build or fill entities.
// One #region per module.
public class EntityModelMapperProfile : Profile
{
    public EntityModelMapperProfile()
    {
        #region Demo

        CreateMap<Notes, NotesTblModel>().ReverseMap();

        #endregion
    }
}
