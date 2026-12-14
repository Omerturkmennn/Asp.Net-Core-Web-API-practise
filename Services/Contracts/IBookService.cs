using Entities1.DTO;
using Entities1.LinkModels;
using Entities1.Models;
using Entities1.RequestFeatures;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Contracts
{
    public interface IBookService
    {
        Task <(LinkResponse linkResponse , MetaData metaData)> GetAllBooksAsync(LinkParameters linkParameters,bool trackChanges);
        Task<BookDto> GetOneBookByIdAsync(int id,bool trackChanges);
        Task<BookDto> CreateOneBookAsync(BookDtoForInsertion book);
        Task UpdateOneBookAsync(int id,BookDtoForUpdate bookDto,bool trackChanges);
        Task DeleteOneBookAsync(int id,bool trackChanges);
        Task<List<Book>> GetAllBooksAsync(bool trackChanges);
        Task<IEnumerable<BookDtoWithDetails>> GetAllBooksWithDetails(bool  trackChanges);
    }
}
