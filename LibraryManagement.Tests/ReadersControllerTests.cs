using LibraryManagement.Api.Controllers;
using LibraryManagement.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Tests;

public class ReadersControllerTests
{
    [Fact]
    public async Task Create_ValidReader_ReturnsCreated()
    {
        using var db = TestDb.Create();
        var controller = new ReadersController(db);

        var result = await controller.Create(new ReaderCreateDto
        {
            FullName = "Іван Петренко",
            Email = "petrenko@example.com",
            Phone = "+380501234567"
        });

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Single(db.Readers);
    }

    [Fact]
    public async Task Create_DuplicateEmail_ReturnsConflict()
    {
        using var db = TestDb.Create();
        TestDb.AddReader(db, "same@example.com");
        var controller = new ReadersController(db);

        var result = await controller.Create(new ReaderCreateDto
        {
            FullName = "Інший Читач",
            Email = "same@example.com"
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(db.Readers);
    }

    [Fact]
    public async Task Create_EmptyPhone_IsStoredAsNull()
    {
        using var db = TestDb.Create();
        var controller = new ReadersController(db);

        await controller.Create(new ReaderCreateDto
        {
            FullName = "Іван Петренко",
            Email = "petrenko@example.com",
            Phone = "   "
        });

        Assert.Null(db.Readers.Single().Phone);
    }

    [Fact]
    public async Task Update_EmailUsedByAnotherReader_ReturnsConflict()
    {
        using var db = TestDb.Create();
        TestDb.AddReader(db, "first@example.com");
        var second = TestDb.AddReader(db, "second@example.com");
        var controller = new ReadersController(db);

        var result = await controller.Update(second.Id, new ReaderCreateDto
        {
            FullName = "Другий Читач",
            Email = "first@example.com"
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task Delete_ReaderWithLoans_ReturnsConflict()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db, "Borrowed");
        var reader = TestDb.AddReader(db);
        TestDb.AddLoan(db, copy, reader, DateTime.Today.AddDays(7));
        var controller = new ReadersController(db);

        var result = await controller.Delete(reader.Id);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(db.Readers);
    }

    [Fact]
    public async Task Delete_ReaderWithoutLoans_ReturnsNoContent()
    {
        using var db = TestDb.Create();
        var reader = TestDb.AddReader(db);
        var controller = new ReadersController(db);

        var result = await controller.Delete(reader.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(db.Readers);
    }
}
