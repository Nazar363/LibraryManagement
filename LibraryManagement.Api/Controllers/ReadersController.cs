using LibraryManagement.Data.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagement.Api.DTOs;
using LibraryManagement.Data.Models;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using LibraryManagement.Data.Data;
namespace LibraryManagement.Api.Controllers;
[ApiController]
[Route("api/[controller]")]
public class ReadersController : ControllerBase
{
    private readonly AppDbContext _context;

    public ReadersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReaderDto>>> GetAll()
    {
        var readers = await _context.Readers
            .OrderBy(r => r.FullName)
            .Select(r => new ReaderDto { Id = r.Id, FullName = r.FullName, Email = r.Email, Phone = r.Phone })
            .ToListAsync();
        return Ok(readers);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<ReaderDto>> GetById(int id)
    {
        var reader = await _context.Readers.FindAsync(id);
        if(reader == null)
        {
            return NotFound();
        }
        return Ok(new ReaderDto { Id = reader.Id, FullName = reader.FullName, Email = reader.Email, Phone = reader.Phone }); 
    }
    [HttpPost]
    public async Task<ActionResult<ReaderDto>> Create(ReaderCreateDto dto)
    {
        if(await _context.Readers.AnyAsync(r => r.Email == dto.Email))
        {
            return Conflict("Reader already exists");
        }
        var reader = new Reader { FullName = dto.FullName, Email = dto.Email, Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone };
        _context.Readers.Add(reader);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = reader.Id },new ReaderDto { Id = reader.Id, FullName = reader.FullName, Email = reader.Email, Phone = reader.Phone });
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<ReaderDto>> Update(int id, ReaderCreateDto dto)
    {
        var reader = await _context.Readers.FindAsync(id);
        if(reader == null)
        {
            return NotFound();
        }
        if(await _context.Readers.AnyAsync(r => r.Email == dto.Email && r.Id != id))
        {
            return Conflict("Reader with this email already exists");
        }
        reader.FullName = dto.FullName; 
        reader.Email = dto.Email;
        reader.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone;
        await _context.SaveChangesAsync();
        return Ok(new ReaderDto { Id = reader.Id, FullName = reader.FullName, Email = reader.Email, Phone = reader.Phone});
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var reader = await _context.Readers.FindAsync(id);
        if(reader == null)
        {
            return NotFound();
        }
        if (await _context.Loans.AnyAsync(l => l.ReaderId == id))
        {
            return Conflict("Can't delete reader that has loans");
        }
        _context.Readers.Remove(reader);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}