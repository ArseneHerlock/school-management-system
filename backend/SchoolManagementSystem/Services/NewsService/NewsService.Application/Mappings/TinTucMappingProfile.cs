using AutoMapper;
using NewsService.Application.DTOs;
using NewsService.Domain.Entities;

namespace NewsService.Application.Mappings;

public class TinTucMappingProfile : Profile
{
    public TinTucMappingProfile()
    {
        CreateMap<TinTuc, TinTucDto>()
            .ForMember(d => d.NoiDung,
                opt => opt.MapFrom(s => s.ChiTiet != null ? s.ChiTiet.NoiDung : null))
            .ForMember(d => d.DanhSachMedia,
                opt => opt.MapFrom(s => s.DanhSachMedia));

        CreateMap<TinTuc, TinTucSummaryDto>()
            .ForMember(d => d.SoLuongMedia,
                opt => opt.MapFrom(s => s.DanhSachMedia.Count));

        CreateMap<Media, MediaDto>();
    }
}
