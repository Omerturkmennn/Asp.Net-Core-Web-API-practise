using Entities1.DTO;
using Entities1.Exceptions1;
using Entities1.Models;
using Entities1.RequestFeatures;
using Marvin.Cache.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Presentation.ActionFilters;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Presentation.Controllers
{
    
    [ApiVersion("1.0")]
    [ApiExplorerSettings(GroupName = "v1")]
    [ServiceFilter(typeof(LogFilterAttributes))]
    [ApiController]
    [Route("api/books")]
    public class BooksController : ControllerBase
    {
        private readonly IServiceManager _manager;

        public BooksController(IServiceManager manager)
        {
            _manager = manager;
        }

        [Authorize]
        [HttpHead]
        [HttpGet]
        [ResponseCache(Duration =60)]
        // Marvin, Cache-Control header'ını kendisi yazdığı için [ResponseCache] değeri ezilir
        // Aynı değeri (public, 60 sn) Marvin'e de veriyoruz ki ResponseCaching middleware'i bu cevabı saklayabilsin
        [HttpCacheExpiration(CacheLocation = CacheLocation.Public, MaxAge = 60)]
        [ServiceFilter(typeof(ValidateMediatypeAttribute))]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK, "application/json", "application/vnd.omerturkmen.hateoas+json")]
        public async Task<IActionResult> GetAllBooksAsync( [FromQuery] BookParameters bookParameters)
        {
            var linkParameters = new LinkParameters
            {
                BookParameters = bookParameters,
                HttpContext = HttpContext
            };

            var result = await _manager.BookService.GetAllBooksAsync(linkParameters, false);

            Response.Headers["X-Pagination"] = JsonSerializer.Serialize(result.metaData);

            return result.linkResponse.HasLinks
                ? Ok(result.linkResponse.LinkedEntities)
                : Ok(result.linkResponse.ShapedEntities);
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOneBookAsync([FromRoute(Name = "id")] int id)
        {
            // Kitap bulunamazsa servis katmanı BookNotFound fırlatır (404).
            var book = await _manager.BookService.GetOneBookByIdAsync(id, false);

            return Ok(book);
        }


        [HttpGet("details")]
        public async Task<IActionResult> GetAllBooksWithDetails()
        {
            return Ok(await _manager.BookService.GetAllBooksWithDetails(false));
        }


        
        [ServiceFilter(typeof(ValidationFilterAttribute))]
        [ServiceFilter(typeof(InvalidateCacheAttribute))]
        [Authorize(Roles = "Admin, Editor")]
        [HttpPost]
        public async Task<IActionResult> CreateOneBookAsync([FromBody] BookDtoForInsertion bookDto)
        {
          
            var book= await _manager.BookService.CreateOneBookAsync(bookDto);

            return StatusCode(201, book);
        }


        [Authorize(Roles = "Admin, Editor")]
        [ServiceFilter(typeof(ValidationFilterAttribute))]
        [ServiceFilter(typeof(InvalidateCacheAttribute))]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateOneBookAsync([FromRoute(Name = "id")] int id, [FromBody] BookDtoForUpdate bookDto)
        {
           
            await _manager.BookService.UpdateOneBookAsync(id, bookDto, false);

            return Ok(bookDto);
        }

        [Authorize(Roles = "Admin")]
        [ServiceFilter(typeof(InvalidateCacheAttribute))]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteOneBookAsync([FromRoute(Name = "id")] int id)
        {
            // Silinen kitabı geri döndürmek için önce okunur (bulunamazsa 404).
            var book = await _manager.BookService.GetOneBookByIdAsync(id, false);

            await _manager.BookService.DeleteOneBookAsync(id, true);

            return Ok(book);
        }

        [HttpOptions]
        [Authorize]
        public IActionResult GetBooksOptions()
        {
            Response.Headers.Add("Allow", "GET, PUT, POST, DELETE, HEAD, OPTIONS");
            
            return Ok();
        }
    }
}
