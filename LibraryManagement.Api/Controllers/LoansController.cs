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
public class LoansController : ControllerBase
{
    private readonly AppDbContext _context;

    public LoansController(AppDbContext context)
    {
        _context = context;
    }
    private static readonly Expression<Func<Loan, LoanDto>> ToDto = l => new LoanDto
    {
        Id = l.Id,
        BookCopyId = l.BookCopyId,
        BookTitle = l.BookCopy.Book.Title,
        InventoryNumber = l.BookCopy.InventoryNumber,
        ReaderId = l.ReaderId,
        ReaderName = l.Reader.FullName,
        LoanDate = l.LoanDate,
        DueDate = l.DueDate,
        ReturnDate = l.ReturnDate
    };
    [HttpGet]
    public async Task<ActionResult<List<LoanDto>>> GetAll()
    {
        var loans = await _context.Loans.OrderByDescending(l => l.DueDate).Select(ToDto).ToListAsync();
        return Ok(loans);
    }
    [HttpGet("active")]
    public async Task<ActionResult<List<LoanDto>>> GetAllActive()
    {
        var loans = await _context.Loans.Where(l => l.ReturnDate == null).OrderByDescending(l => l.DueDate).Select(ToDto).ToListAsync();
        return Ok(loans);
    }
    [HttpGet("overdue")]
    public async Task<ActionResult<List<LoanDto>>> GetAllOverdue()
    {
        var loans = await _context.Loans.Where(l => l.ReturnDate == null && l.DueDate < DateTime.Today).OrderByDescending(l => l.LoanDate).Select(ToDto).ToListAsync();
        return Ok(loans);
    }
    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> GetById(int id)
    {
        var loan = await _context.Loans.Where(l => l.Id == id).Select(ToDto).FirstOrDefaultAsync();
        if(loan == null)
        {
            return NotFound();
        }
        return Ok(loan);
    }
    [HttpPost]
    public async Task<ActionResult<LoanDto>> Create(LoanCreateDto dto)
    {
        var copy = await _context.BookCopies.FindAsync(dto.BookCopyId);
        if(copy == null)
        {
            return BadRequest("This book copy doesn't exist");
        }
        if(!await _context.Readers.AnyAsync(r => r.Id == dto.ReaderId))
        {
            return BadRequest("This reader doesn't exist");
        }
        if(copy.Status != "Available")
        {
            return Conflict("This copy is unavailable");
        }
        if(dto.DueDate.Date <= DateTime.Today)
        {
            return BadRequest("Due date must be later than today");
        }
        var loan = new Loan
        {
            BookCopyId = dto.BookCopyId,
            ReaderId = dto.ReaderId,
            DueDate = dto.DueDate.Date,
            LoanDate = DateTime.Today
        };
        copy.Status = "Borrowed";
        _context.Loans.Add(loan);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("This copy has just been borrowed by someone else.");
        }
        return CreatedAtAction(nameof(GetById), new { id = loan.Id }, await _context.Loans
            .Where(c => c.Id == loan.Id)
            .Select(ToDto)
            .FirstAsync());
    }
    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanDto>> Return(int id)
    {
        var loan = await _context.Loans.Include(l => l.BookCopy).FirstOrDefaultAsync(l => l.Id == id);
        if(loan == null)
        {
            return NotFound();
        }
        if(loan.ReturnDate != null)
        {
            return Conflict("This loan is already returned");
        }
        loan.ReturnDate = DateTime.Today;
        if(loan.BookCopy.Status == "Borrowed")
        {
            loan.BookCopy.Status = "Available";   
        }
        await _context.SaveChangesAsync();
        return Ok(await _context.Loans
            .Where(l => l.Id == id)
            .Select(ToDto)
            .FirstAsync());
    }  

}