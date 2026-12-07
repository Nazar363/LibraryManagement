using LibraryManagement.Api.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Tests;

public class PublishersControllerTests
{
    [Fact]
    public async Task Delete_PublisherWithBooks_ReturnsConflict()
    {
        using var db = TestDb.Create();
        var book = TestDb.AddBook(db);
        var controller = new PublishersController(db);

        var result = await controller.Delete(book.PublisherId);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(db.Publishers);
    }

    [Fact]
    public async Task Delete_UnknownPublisher_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var controller = new PublishersController(db);

        var result = await controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_PublisherWithoutBooks_ReturnsNoContent()
    {
        using var db = TestDb.Create();
        var publisher = TestDb.AddPublisher(db);
        var controller = new PublishersController(db);

        var result = await controller.Delete(publisher.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(db.Publishers);
    }
}
