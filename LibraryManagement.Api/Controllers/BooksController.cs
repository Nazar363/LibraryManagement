using LibraryManagement.Data.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagement.Api.DTOs;
using LibraryManagement.Data.Models;
using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using LibraryManagement.Data.Data;
namespace LibraryManagement.Api.Controllers;
[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly AppDbContext _context;

    public BooksController(AppDbContext context)
    {
        _context = context;
    }
    private static readonly Expression<Func<Book, BookDto>> ToDto = b => new BookDto
    {
        Id = b.Id,
        Title = b.Title,
        PublishYear = b.PublishYear,
        Pages = b.Pages,
        Isbn = b.Isbn,
        PublisherId = b.PublisherId,
        PublisherName = b.Publisher.Name,
        Authors = b.Authors.Select(a => a.FullName).ToList(),
        Genres = b.Genres.Select(g => g.Name).ToList(),
        CopiesCount = b.Copies.Count
    };
    [HttpGet]
    public async Task<ActionResult<List<BookDto>>> GetAll()
    {
        var books = await _context.Books.OrderBy(b => b.Title).Select(ToDto).ToListAsync();
        return Ok(books);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<BookDto>> GetById(int id)
    {
        var book = await _context.Books.Select(ToDto).FirstOrDefaultAsync(b=>b.Id == id);
        if(book == null)
        {
            return NotFound();
        }
        return Ok(book);
    }
    [HttpPost]
    public async Task<ActionResult<BookDto>> Create(BookCreateDto dto)
    {
        if(!await _context.Publishers.AnyAsync(p => p.Id == dto.PublisherId))
        {
            return BadRequest("Publisher doesn't exist");
        }
        if(await _context.Books.AnyAsync(b => b.Isbn == dto.Isbn))
        {
            return Conflict("Isbn already exists");
        }
        var authorIds = dto.AuthorIds.Distinct().ToList();
        var genreIds = dto.GenreIds.Distinct().ToList();
        var authors = await _context.Authors.Where(a => authorIds.Contains(a.Id)).ToListAsync();
        var genres = await _context.Genres.Where(g => genreIds.Contains(g.Id)).ToListAsync();
        if( authorIds.Count != authors.Count || genreIds.Count != genres.Count)
        {
            return BadRequest("Some authors/genres don't exist");
        }        

        var book = new Book
        {
            Title = dto.Title,
            PublishYear = dto.PublishYear,
            Pages = dto.Pages,
            Isbn = dto.Isbn,
            PublisherId = dto.PublisherId,
            Authors = authors,
            Genres = genres
        };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, await _context.Books
            .Where(b => b.Id == book.Id)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpPost("with-author")]
    public async Task<ActionResult<BookDto>> CreateWithProcedure(BookWithAuthorCreateDto dto)
    {
        List<int> ids;
        try
        {
            ids = await _context.Database
            .SqlQuery<int>($"EXEC usp_AddBookWithAuthor @Title = {dto.Title}, @PublishYear = {dto.PublishYear}, @Pages = {dto.Pages}, @Isbn = {dto.Isbn}, @PublisherId = {dto.PublisherId}, @AuthorId = {dto.AuthorId}")
            .ToListAsync(); 
        }
        catch(SqlException ex)
        {
            switch (ex.Number)
            {
                case 2627:
                    return Conflict("Violation of uniqueness");
                case 547:
                    return BadRequest("Violation of foreign key"); 
                default:
                    throw;
            }
        }
        var bookId = ids.First();
        return CreatedAtAction(nameof(GetById), new { id = bookId }, await _context.Books
            .Where(b => b.Id == bookId)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<BookDto>> Update(int id, BookCreateDto dto)
    {   
        var book = await _context.Books
            .Include(b => b.Authors)
            .Include(b => b.Genres)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null)
        {
            return NotFound();
        }
        if(!await _context.Publishers.AnyAsync(p => p.Id == dto.PublisherId))
        {
            return BadRequest("Publisher doesn't exist");
        }
        if(await _context.Books.AnyAsync(b => b.Isbn == dto.Isbn && b.Id != id))
        {
            return Conflict("Isbn already exists");
        }
        var authorIds = dto.AuthorIds.Distinct().ToList();
        var genreIds = dto.GenreIds.Distinct().ToList();
        var authors = await _context.Authors.Where(a => authorIds.Contains(a.Id)).ToListAsync();
        var genres = await _context.Genres.Where(g => genreIds.Contains(g.Id)).ToListAsync();
        if( authorIds.Count != authors.Count || genreIds.Count != genres.Count)
        {
            return BadRequest("Some authors/genres don't exist");
        }  
        book.Title = dto.Title;
        book.PublishYear = dto.PublishYear;
        book.Pages = dto.Pages;
        book.Isbn = dto.Isbn;
        book.PublisherId = dto.PublisherId;
        book.Authors = authors;
        book.Genres = genres;

        await _context.SaveChangesAsync();
        return Ok(await _context.Books
            .Where(b => b.Id == id)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _context.Books.Include(b => b.Authors).Include(b => b.Genres).FirstOrDefaultAsync(b => b.Id == id);
        if(book == null)
        {
            return NotFound();
        }
        if(await _context.BookCopies.AnyAsync(c => c.BookId == id))
        {
            return Conflict("Cannot delete a book that has copies");
        }
        _context.Books.Remove(book);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}