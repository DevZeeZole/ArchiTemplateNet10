using ApiServer.Common;
using AutoMapper;
using Domain.Dto.Common;

namespace ApiServer.Profiles;

public class DefaultMapperProfile : Profile
{
    public DefaultMapperProfile()
    {
        // UOW ResultDto<T> <-> controller ApiResponseDto<T>
        CreateMap(typeof(ApiResponseDto<>), typeof(ResultDto<>)).ReverseMap();
    }
}
