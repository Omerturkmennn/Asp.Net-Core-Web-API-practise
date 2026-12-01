using AutoMapper;
using Entities1.DTO;
using Entities1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services
{
    public class AuthenticationManager : IAuthanticationService
    {
        private readonly ILoggerService _loggerService;
        private readonly IMapper _mapper;
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _config;

        public AuthenticationManager(ILoggerService loggerService, IMapper mapper, UserManager<User> userManager, RoleManager<IdentityRole> roleManager, IConfiguration config)
        {
            _loggerService = loggerService;
            _mapper = mapper;
            _userManager = userManager;
            _roleManager = roleManager;
            _config = config;
        }

        public async Task<IdentityResult> RegisterUser(UserForRegistrationDto userForRegistrationDto)
        {
            // Rol gönderilmediyse varsayılan olarak "User" rolü verilir.
            // (Önceden Roles null gelince AddToRolesAsync patlıyordu -> 500)
            var roles = userForRegistrationDto.Roles?
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .ToList() ?? new List<string>();

            if (!roles.Any())
                roles.Add("User");

            // Roller kullanıcı oluşturulmadan ÖNCE kontrol edilir.
            // Önceden kullanıcı veritabanına kaydedildikten sonra rol hatası oluşuyordu;
            // bu yüzden istek 500 dönüyor ama kullanıcı yarım şekilde kayıtlı kalıyordu
            // ve tekrar denendiğinde "Username is already taken" hatası alınıyordu.
            foreach (var role in roles)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    return IdentityResult.Failed(new IdentityError
                    {
                        Code = "InvalidRole",
                        Description = $"Role '{role}' does not exist."
                    });
                }
            }

            var user = _mapper.Map<User>(userForRegistrationDto);

            var result = await _userManager.CreateAsync(user, userForRegistrationDto.Password);

            if (!result.Succeeded)
                return result;

            var roleResult = await _userManager.AddToRolesAsync(user, roles);

            if (!roleResult.Succeeded)
            {
                // Rol atanamazsa kullanıcıyı geri sil; yarım kayıt kalmasın.
                await _userManager.DeleteAsync(user);
                return roleResult;
            }

            return result;
        }
    }
}
