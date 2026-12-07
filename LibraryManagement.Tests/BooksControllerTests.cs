using LibraryManagement.Api.Controllers;
using LibraryManagement.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Tests;

public class BooksControllerTests
{
    private static BookCreateDto NewBook(int publisherId, string isbn = "ISBN-NEW1")
    {
        return new BookCreateDto
        {
            Title = "Тіні забутих предків",
            PublishYear = 1911,
            Pages = 160,
            Isbn = isbn,
            PublisherId = publisherId
        };
    }

    [Fact]
    public async Task Create_ValidBook_ReturnsCreated()
    {
        using var db = TestDb.Create();
        var publisher = TestDb.AddPublisher(db);
        var controller = new BooksController(db);

        var result = await controller.Create(NewBook(publisher.Id));

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Single(db.Books);
    }

    [Fact]
    public async Task Create_UnknownPublisher_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var controller = new BooksController(db);

        var result = await controller.Create(NewBook(999));

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(db.Books);
    }

    [Fact]
    public async Task Create_DuplicateIsbn_ReturnsConflict()
    {
        using var db = TestDb.Create();
        var book = TestDb.AddBook(db, "ISBN-DUP1");
        var controller = new BooksController(db);

        var result = await controller.Create(NewBook(book.PublisherId, "ISBN-DUP1"));

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Single(db.Books);
    }

    [Fact]
    public async Task Create_UnknownAuthor_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var publisher = TestDb.AddPublisher(db);
        var dto = NewBook(publisher.Id);
        dto.AuthorIds.Add(999);
        var controller = new BooksController(db);

        var result = await controller.Create(dto);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(db.Books);
    }

    [Fact]
    public async Task GetById_UnknownBook_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var controller = new BooksController(db);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Delete_BookWithCopies_ReturnsConflict()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db);
        var controller = new BooksController(db);

        var result = await controller.Delete(copy.BookId);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(db.Books);
    }

    [Fact]
    public async Task Delete_BookWithoutCopies_ReturnsNoContent()
    {
        using var db = TestDb.Create();
        var book = TestDb.AddBook(db);
        var controller = new BooksController(db);

        var result = await controller.Delete(book.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(db.Books);
    }
}
