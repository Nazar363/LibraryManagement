using LibraryManagement.Api.Controllers;
using LibraryManagement.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Tests;

public class LoansControllerTests
{
    [Fact]
    public async Task Create_AvailableCopy_ReturnsCreatedAndMarksCopyBorrowed()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db);
        var reader = TestDb.AddReader(db);
        var controller = new LoansController(db);

        var result = await controller.Create(new LoanCreateDto
        {
            BookCopyId = copy.Id,
            ReaderId = reader.Id,
            DueDate = DateTime.Today.AddDays(14)
        });

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal("Borrowed", db.BookCopies.Single().Status);
        Assert.Single(db.Loans);
    }

    [Fact]
    public async Task Create_UnknownCopy_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var reader = TestDb.AddReader(db);
        var controller = new LoansController(db);

        var result = await controller.Create(new LoanCreateDto
        {
            BookCopyId = 999,
            ReaderId = reader.Id,
            DueDate = DateTime.Today.AddDays(14)
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(db.Loans);
    }

    [Fact]
    public async Task Create_UnknownReader_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db);
        var controller = new LoansController(db);

        var result = await controller.Create(new LoanCreateDto
        {
            BookCopyId = copy.Id,
            ReaderId = 999,
            DueDate = DateTime.Today.AddDays(14)
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Available", db.BookCopies.Single().Status);
    }

    [Theory]
    [InlineData("Borrowed")]
    [InlineData("Lost")]
    [InlineData("Damaged")]
    public async Task Create_UnavailableCopy_ReturnsConflict(string status)
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db, status);
        var reader = TestDb.AddReader(db);
        var controller = new LoansController(db);

        var result = await controller.Create(new LoanCreateDto
        {
            BookCopyId = copy.Id,
            ReaderId = reader.Id,
            DueDate = DateTime.Today.AddDays(14)
        });

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Empty(db.Loans);
    }

    [Fact]
    public async Task Create_DueDateNotInFuture_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db);
        var reader = TestDb.AddReader(db);
        var controller = new LoansController(db);

        var result = await controller.Create(new LoanCreateDto
        {
            BookCopyId = copy.Id,
            ReaderId = reader.Id,
            DueDate = DateTime.Today
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Available", db.BookCopies.Single().Status);
    }

    [Fact]
    public async Task Return_OpenLoan_SetsReturnDateAndFreesCopy()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db, "Borrowed");
        var reader = TestDb.AddReader(db);
        var loan = TestDb.AddLoan(db, copy, reader, DateTime.Today.AddDays(7));
        var controller = new LoansController(db);

        var result = await controller.Return(loan.Id);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(DateTime.Today, db.Loans.Single().ReturnDate!.Value);
        Assert.Equal("Available", db.BookCopies.Single().Status);
    }

    [Fact]
    public async Task Return_AlreadyReturnedLoan_ReturnsConflict()
    {
        using var db = TestDb.Create();
        var copy = TestDb.AddCopy(db);
        var reader = TestDb.AddReader(db);
        var loan = TestDb.AddLoan(db, copy, reader, DateTime.Today.AddDays(-3), DateTime.Today.AddDays(-1));
        var controller = new LoansController(db);

        var result = await controller.Return(loan.Id);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task Return_UnknownLoan_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var controller = new LoansController(db);

        var result = await controller.Return(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetById_UnknownLoan_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var controller = new LoansController(db);

        var result = await controller.GetById(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetAllOverdue_ReturnsOnlyOpenLoansPastDueDate()
    {
        using var db = TestDb.Create();
        var reader = TestDb.AddReader(db);
        var copy1 = TestDb.AddCopy(db, "Borrowed", "INV-T001");
        var copy2 = TestDb.AddCopy(db, "Borrowed", "INV-T002");
        var copy3 = TestDb.AddCopy(db, "Available", "INV-T003");
        TestDb.AddLoan(db, copy1, reader, DateTime.Today.AddDays(-5));
        TestDb.AddLoan(db, copy2, reader, DateTime.Today.AddDays(5));
        TestDb.AddLoan(db, copy3, reader, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-8));
        var controller = new LoansController(db);

        var result = await controller.GetAllOverdue();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var loans = Assert.IsAssignableFrom<List<LoanDto>>(ok.Value);
        Assert.Single(loans);
        Assert.Equal("INV-T001", loans[0].InventoryNumber);
    }
}
