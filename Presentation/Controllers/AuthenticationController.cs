using Entities1.DTO;
using Microsoft.AspNetCore.Mvc;
using Presentation.ActionFilters;
using Services;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/authentication")]
    public class AuthenticationController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;

        public AuthenticationController(IServiceManager serviceManager)
        {
            _serviceManager = serviceManager;
        }

        [HttpPost]
        [ServiceFilter(typeof(ValidationFilterAttribute))] //Gövde(yollanan parametre) null geldiyse anında 400 Bad Request döner
        public async Task<IActionResult> RegisterUser([FromBody] UserForRegistrationDto userForRegistrationDto)
        {
            var result= await _serviceManager.AuthanticationService.RegisterUser(userForRegistrationDto);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) 
                {
                    ModelState.TryAddModelError(error.Code, error.Description);
                }
                return BadRequest(ModelState);
            }
            return StatusCode(201);
        }

        [HttpPost("login")]
        [ServiceFilter(typeof(ValidationFilterAttribute))]
        public async Task<IActionResult> Authenticate([FromBody]UserForAuthenticationDto user)
        {
            if (!await _serviceManager.AuthanticationService.ValdidateUser(user))
                return Unauthorized(); //401

            var tokenDto = await _serviceManager.AuthanticationService.CreateToken(true);

            return Ok(tokenDto);
                  
        }

        [HttpPost("refresh")]
        [ServiceFilter(typeof(ValidationFilterAttribute))]
       
        public async Task<IActionResult> Refresh([FromBody] TokenDto tokenDto)
        {
            var tokenDtoForReturn = await _serviceManager.AuthanticationService.RefreshToken(tokenDto);

            return Ok(tokenDtoForReturn);
        }

    }
}
