using AutoMapper;
using Entities1.DTO;
using Entities1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Repositories.Contracts;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services
{
    public class ServiceManager : IServiceManager
    {   
        private readonly Lazy<IBookService> _bookService;
        private readonly Lazy<IAuthanticationService> _authanticationService;
        private readonly Lazy<ICategoryService> _categoryService;

        public ServiceManager(IRepositoryManager repositoryManager,IConfiguration config,UserManager<User> userManager,RoleManager<IdentityRole> roleManager,ILoggerService logger,IMapper mapper,IBookLinks bookLinks) 
        {
            _bookService = new Lazy<IBookService>(() => new BookManager(repositoryManager,logger,mapper,bookLinks));

            _authanticationService = new Lazy<IAuthanticationService>(() => new AuthenticationManager(logger, mapper, userManager, roleManager, config));

            _categoryService = new Lazy<ICategoryService>(() => new CategoryManager(repositoryManager));
        }
        public IBookService BookService => _bookService.Value;

        public IAuthanticationService AuthanticationService => _authanticationService.Value;

        public ICategoryService CategoryService => _categoryService.Value;
    }
}
