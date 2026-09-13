using AutoMapper;
using NewsService.Application.DTOs;
using NewsService.Domain.Entities;

namespace NewsService.Application.Mappings;

public class TinTucMappingProfile : Profile
{
    public TinTucMappingProfile()
    {
        CreateMap<TinTuc, TinTucDto>()
            .ForMember(d => d.NoiDung, opt => opt.MapFrom(s => s.ChiTiet != null ? s.ChiTiet.NoiDung : null));

        CreateMap<TinTuc, TinTucSummaryDto>();
    }
}
