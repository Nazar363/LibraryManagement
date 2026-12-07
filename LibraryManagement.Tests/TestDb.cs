using LibraryManagement.Data.Data;
using LibraryManagement.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Tests;

public static class TestDb
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    public static Publisher AddPublisher(AppDbContext db, string name = "Ранок")
    {
        var publisher = new Publisher { Name = name };
        db.Publishers.Add(publisher);
        db.SaveChanges();
        return publisher;
    }

    public static Book AddBook(AppDbContext db, string isbn = "ISBN-T001")
    {
        var publisher = db.Publishers.FirstOrDefault() ?? AddPublisher(db);
        var book = new Book
        {
            Title = "Кобзар",
            PublishYear = 1840,
            Pages = 480,
            Isbn = isbn,
            PublisherId = publisher.Id
        };
        db.Books.Add(book);
        db.SaveChanges();
        return book;
    }

    public static BookCopy AddCopy(AppDbContext db, string status = "Available", string inventory = "INV-T001")
    {
        var book = db.Books.FirstOrDefault() ?? AddBook(db);
        var copy = new BookCopy { BookId = book.Id, InventoryNumber = inventory, Status = status };
        db.BookCopies.Add(copy);
        db.SaveChanges();
        return copy;
    }

    public static Reader AddReader(AppDbContext db, string email = "reader@example.com")
    {
        var reader = new Reader { FullName = "Марія Коваленко", Email = email };
        db.Readers.Add(reader);
        db.SaveChanges();
        return reader;
    }

    public static Loan AddLoan(AppDbContext db, BookCopy copy, Reader reader, DateTime dueDate, DateTime? returnDate = null)
    {
        var loan = new Loan
        {
            BookCopyId = copy.Id,
            ReaderId = reader.Id,
            LoanDate = dueDate.AddDays(-14),
            DueDate = dueDate,
            ReturnDate = returnDate
        };
        db.Loans.Add(loan);
        db.SaveChanges();
        return loan;
    }
}
