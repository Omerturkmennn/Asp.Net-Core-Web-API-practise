using Entities1.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repositories.EFcore.Config
{
    public class CategoryConfig : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.HasKey(c => c.CategoryId); // primary key
            builder.Property(c => c.CategoryName).IsRequired();

            builder.HasData(
                
                new Category() { CategoryId = 1,CategoryName = "Computer Science"},
                 
                new Category() { CategoryId = 2, CategoryName = "Computer Networks"},
                
                new Category() { CategoryId = 3, CategoryName= "Cyber Security"}
                );
        }
    }
}
