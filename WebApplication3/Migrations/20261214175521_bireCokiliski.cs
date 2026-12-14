using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebApplication3.Migrations
{
    /// <inheritdoc />
    public partial class bireCokiliski : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "37ab74c7-70d5-49e2-99bf-edc56e5350c2");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "3850ea5f-597c-4f2c-af04-5b02dc703817");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "f9894051-2c86-4d06-9499-70541a7f201f");

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Books",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "3fb08fc6-1803-44df-aa17-9453f4d2288a", null, "Admin", "ADMIN" },
                    { "80a6e059-68aa-4d7a-aaeb-d4f605a06810", null, "User", "USER" },
                    { "c95e53ce-640f-45e5-9352-0143c5bb2eee", null, "Editor", "EDITOR" }
                });

            migrationBuilder.UpdateData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 1,
                column: "CategoryId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 2,
                column: "CategoryId",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 3,
                column: "CategoryId",
                value: 3);

            // Mevcut kitapların CategoryId değeri AddColumn ile 0 oldu; Categories tablosunda 0 diye bir kategori yok.
            // Foreign key eklenmeden önce kalan tüm kitaplar (Id 1-3 dışındakiler) varsayılan kategoriye (1) bağlanır.
            migrationBuilder.Sql("UPDATE [Books] SET [CategoryId] = 1 WHERE [CategoryId] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Books_CategoryId",
                table: "Books",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books");

            migrationBuilder.DropIndex(
                name: "IX_Books_CategoryId",
                table: "Books");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "3fb08fc6-1803-44df-aa17-9453f4d2288a");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "80a6e059-68aa-4d7a-aaeb-d4f605a06810");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "c95e53ce-640f-45e5-9352-0143c5bb2eee");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Books");

            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "37ab74c7-70d5-49e2-99bf-edc56e5350c2", null, "User", "USER" },
                    { "3850ea5f-597c-4f2c-af04-5b02dc703817", null, "Admin", "ADMIN" },
                    { "f9894051-2c86-4d06-9499-70541a7f201f", null, "Editor", "EDITOR" }
                });
        }
    }
}
