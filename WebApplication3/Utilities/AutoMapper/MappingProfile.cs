using AutoMapper;
using Entities1.DTO;
using Entities1.Models;

namespace WebApplication3.Utilities.AutoMapper
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<BookDtoForUpdate, Book>();
            CreateMap<Book, BookDto>();
            CreateMap<Book, BookDtoWithDetails>()
                .ForMember(d => d.CategoryName, opt => opt.MapFrom(s => s.Category.CategoryName));
            CreateMap<BookDtoForInsertion, Book>();
            CreateMap<UserForRegistrationDto, User>();
        }
    }
}
