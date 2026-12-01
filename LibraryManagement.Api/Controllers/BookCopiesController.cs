using LibraryManagement.Data.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagement.Api.DTOs;
using LibraryManagement.Data.Models;
using System.Linq.Expressions;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using LibraryManagement.Data.Data;
namespace LibraryManagement.Api.Controllers;
[ApiController]
[Route("api/[controller]")]
public class BookCopiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public BookCopiesController(AppDbContext context)
    {
        _context = context;
    }
    private static readonly Expression<Func<BookCopy, BookCopyDto>> ToDto = c => new BookCopyDto
    {
        Id = c.Id,
        BookId = c.BookId,
        BookTitle = c.Book.Title,
        InventoryNumber = c.InventoryNumber,
        Status = c.Status
    };
    List<string> AllowedStatuses = ["Available","Borrowed","Lost","Damaged"];
    [HttpGet]
    public async Task<ActionResult<List<BookCopyDto>>> GetAll()
    {
        var copies = await _context.BookCopies.OrderBy(c => c.Book.Title).Select(ToDto).ToListAsync();
        return Ok(copies);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<BookCopyDto>> GetById(int id)
    {
        var copy = await _context.BookCopies.Select(ToDto).FirstOrDefaultAsync(c=>c.Id == id);
        if(copy == null)
        {
            return NotFound();
        }
        return Ok(copy);
    }
    [HttpPost]
    public async Task<ActionResult<BookCopyDto>> Create(BookCopyCreateDto dto)
    {
        if(!await _context.Books.AnyAsync(b => b.Id == dto.BookId))
        {
            return BadRequest("Book doesn't exist");
        }
        if(!AllowedStatuses.Contains(dto.Status))
        {
            return BadRequest("Wrong status");
        }
        if(await _context.BookCopies.AnyAsync(c => c.InventoryNumber == dto.InventoryNumber))
        {
            return Conflict("Copy with this inventory number already exists");
        }
        var copy = new BookCopy
        {
            BookId = dto.BookId,
            InventoryNumber = dto.InventoryNumber,
            Status = dto.Status
        };
        _context.BookCopies.Add(copy);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = copy.Id }, await _context.BookCopies
            .Where(c => c.Id == copy.Id)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<BookCopyDto>> Update(int id, BookCopyCreateDto dto)
    {   
        var copy = await _context.BookCopies.FindAsync(id);
        if(copy == null)
        {
            return NotFound();
        }
        if(!await _context.Books.AnyAsync(b => b.Id == dto.BookId))
        {
            return BadRequest("Book doesn't exist");
        }
        if(!AllowedStatuses.Contains(dto.Status))
        {
            return BadRequest("Wrong status");
        }
        if(await _context.BookCopies.AnyAsync(c => c.InventoryNumber == dto.InventoryNumber && c.Id != id))
        {
            return Conflict("Copy with this inventory number already exists");
        }
        copy.BookId = dto.BookId;
        copy.InventoryNumber = dto.InventoryNumber;
        copy.Status = dto.Status;
        await _context.SaveChangesAsync();
        return Ok(await _context.BookCopies
            .Where(c => c.Id == id)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var copy = await _context.BookCopies.FindAsync(id);
        if(copy == null)
        {
            return NotFound();
        }
        if (await _context.Loans.AnyAsync(l => l.BookCopyId == id))
        {
            return Conflict("Can't delete a copy that has loan records");
        }
        _context.BookCopies.Remove(copy);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}