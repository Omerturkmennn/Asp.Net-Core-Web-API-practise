using AutoMapper;
using Entities1.DTO;
using Entities1.Exceptions1;
using Entities1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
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

        private User? _user;

        public AuthenticationManager(ILoggerService loggerService, IMapper mapper, UserManager<User> userManager, RoleManager<IdentityRole> roleManager, IConfiguration config)
        {
            _loggerService = loggerService;
            _mapper = mapper;
            _userManager = userManager;
            _roleManager = roleManager;
            _config = config;
        }

        //Token Çiftini Üretip Kaydetme
        public async Task<TokenDto> CreateToken(bool populateExp) 
        {
            //Signature kısmını oluşturmak için gereken "gizli anahtar + şifreleme algoritması" paketini hazırlar
            var signingCredentials = GetSigningCredentials();

            //Payload (Claims) kısmını hazırlar; yani token'ın içine kullanıcının adını ve sahip olduğu rolleri yerleştirir.
            var claims = await GetClaims();

            //Bu metot,hazırlanan imza (signingCredentials) ile kullanıcı bilgilerini (claims) alıp
            //appsettings.json'daki ayarlarla birleştirerek JWT nesnesini (JwtSecurityToken) inşa eder
            var tokenOptions = GenerateTokenOptions(signingCredentials,claims);


            //
            var refreshToken = GenerateRefreshToken(); 
            _user.RefreshToken = refreshToken;

            if (populateExp)
                _user.RefreshTokenExpireTime = DateTime.Now.AddDays(7);

            await _userManager.UpdateAsync(_user);

            // Hazırlanan JWT taslağını imzalayıp istemciye gönderilecek nihai string (eyJhbG...) formatına dönüştürür
            var accesToken= new JwtSecurityTokenHandler().WriteToken(tokenOptions);

            return new TokenDto()
            {
                AccesToken = accesToken,
                RefreshToken = refreshToken,
            };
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

        public async Task<bool> ValdidateUser(UserForAuthenticationDto userForAuthenticationDto)
        {
            _user= await _userManager.FindByNameAsync(userForAuthenticationDto.UserName);
            var result = (_user != null && await _userManager.CheckPasswordAsync(_user, userForAuthenticationDto.Password));

            if (!result)
            {
                _loggerService.LogWarning($"{nameof(ValdidateUser)} : Authentication failed. Username or password is wrong.");
            }
            return result;
        }

        // "SigningCredentials", imzalama için gereken anahtarı ve algoritmayı tek nesnede tutan sınıftır.
        private SigningCredentials GetSigningCredentials() 
        {
            var jwtSettings = _config.GetSection("JwtSettings");
            var key = Encoding.UTF8.GetBytes(jwtSettings["secretKey"]);

            //Elde edilen byte dizisini, JWT kütüphanesinin tanıyacağı bir Simetrik Güvenlik Anahtarı nesnesine sarar
            //Simetrik olması şu demektir: Token'ı burada imzalarken kullandığın anahtar ile,
            // yazılan ConfigureJWT metodunda doğrularken kullanılan anahtar birebir aynıdır
            var secret = new SymmetricSecurityKey(key);

            //Gizli anahtar ve imzalama algoritmasını birleştirip SigningCredentials nesnesi olarak döndürür
            return new SigningCredentials(secret,SecurityAlgorithms.HmacSha256);
        }

        private async Task<List<Claim>> GetClaims()
        {
            var claims = new List<Claim>()
           {
               new Claim(ClaimTypes.Name, _user.UserName)
           };

            var roles= await _userManager.GetRolesAsync(_user);

            foreach (var role in roles) 
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
            return claims;
        }


        //Önceki iki metottan dönen signingCredentials ve claims verilerini parametre olarak alır;
        //geriye henüz stringe çevrilmemiş bir JwtSecurityToken nesnesi döndürür
        private JwtSecurityToken GenerateTokenOptions(SigningCredentials signingCredentials, List<Claim> claims)
        {
            var jwtSettings = _config.GetSection("JwtSettings");

            var tokenOptions = new JwtSecurityToken(

                issuer: jwtSettings["validIssuer"], //ConfigureJWT'deki ValidIssuer ayarıyla birebir eşleşmek zorundadır.
                audience: jwtSettings["validAudience"], //ConfigureJWT'deki ValidAudience ayarıyla eşleşmelidir.
                claims: claims,
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(jwtSettings["expires"])),
                signingCredentials: signingCredentials);
          
            return tokenOptions;
        }

        
        private string GenerateRefreshToken() //Güvenli Rastgele Anahtar Üretimi
        {
            var randomNumber=new byte[32]; //32byte uzunluğunda boş bir byte dizisi açar

            //using bloğu ise iş bitince nesneyi bellekten temizler
            using (var rng =  RandomNumberGenerator.Create()) //Kriptografik olarak güvenli rastgele sayı üreteci oluşturur
            {
                rng.GetBytes(randomNumber);
               
                return Convert.ToBase64String(randomNumber);    
            }
        }

       
        //Süresi Dolmuş Acces Token'dan Kimlik Okuma
        private ClaimsPrincipal  GetPrincipalFromExpiredToken(string token)
        {
            var jwtSettings = _config.GetSection("JwtSettings");
            var secretKey = jwtSettings["secretKey"];


            ///: Gelen eski tokenın sahte olmadığını doğrulamak için kurallar
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, //Bu token gerçekten bizim API'miz tarafından mı üretilmiş diye kkontrol
                ValidateAudience = true,//token gerçekten bizim izin verdiğimiz istemci/uygulama için mi üretilmiş?

                // false OLMALI: Bu metodun amacı süresi DOLMUŞ access token'dan kullanıcıyı okumak.
                // true olursa süresi dolmuş token'da SecurityTokenExpiredException fırlar ve refresh hiç çalışmaz.
                // (İmza, issuer ve audience yine kontrol edildiği için sahte token kabul edilmez.)
                ValidateLifetime = false,

                //Token'ın Signature  kısmını bizim secretKey ile yeniden hesaplayıp karşılaştırır.
                //Biri Payload'daki rolünü "Admin" yapıp göndermeye çalışırsa imza tutmaz ve burada yakalanır.
                ValidateIssuerSigningKey = true,


                ValidIssuer = jwtSettings["validIssuer"],
                ValidAudience = jwtSettings["validAudience"],

                //Kriptografik algoritmalar string değil, byte dizisi ile çalışır;
                //Encoding.UTF8.GetBytes bu dönüşümü yapar.
                //SymmetricSecurityKey ise token'ı hem imzalarken hem de doğrularken aynı gizli anahtarın
                //(simetrik şifreleme) kullanıldığını belirtir.
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
            };

            // Token boş, bozuk, imzası sahte ya da issuer/audience yanlışsa ValidateToken hata fırlatır.
            // Bu hataları 500 yerine 400 (RefreshTokenBadRequestException) olarak döndürüyoruz.
            if (string.IsNullOrWhiteSpace(token))
                throw new RefreshTokenBadRequestException();

            var tokenHandler = new JwtSecurityTokenHandler();
            SecurityToken securityToken;
            ClaimsPrincipal principal;

            try
            {
                principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out securityToken);
            }
            catch (Exception ex) when (ex is SecurityTokenException || ex is ArgumentException)
            {
                throw new RefreshTokenBadRequestException();
            }

            var jwtSecurityToken=securityToken as JwtSecurityToken;
            if (jwtSecurityToken == null || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256,
                StringComparison.InvariantCultureIgnoreCase))
            {
                throw new RefreshTokenBadRequestException();
            }

            return principal; //Token dan çıkarılan kullanıcı kimliğini döndürür
        }


        //Bu metot, süresi dolmuş bir Access Token'ı kullanarak kullanıcıya şifre sordurmadan
        //yeni bir token çifti üreten ana yenileme akışıdır.
        public async Task<TokenDto> RefreshToken(TokenDto tokenDto) //tokenDto hem acces hem refresh içeriyo unutma

        {

            var principal = GetPrincipalFromExpiredToken(tokenDto.AccesToken);//Eski Access Token'dan kimliği çıkarır

            var user = await _userManager.FindByNameAsync(principal.Identity.Name);//Kullanıcıyı veritabanından bulur



            if (user == null || user.RefreshToken != tokenDto.RefreshToken ||

            user.RefreshTokenExpireTime <= DateTime.Now)

                throw new RefreshTokenBadRequestException();



            _user = user;

            return await CreateToken(populateExp: false); //Yeni token çiftini üretip döner

        }
    }
}
