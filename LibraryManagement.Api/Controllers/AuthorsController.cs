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
public class AuthorsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AuthorsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<AuthorDto>>> GetAll()
    {
        var items = await _context.Authors
            .OrderBy(p => p.FullName)
            .Select(p => new AuthorDto { Id = p.Id, FullName = p.FullName })
            .ToListAsync();
        return Ok(items);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<AuthorDto>> GetById(int id)
    {
        var author = await _context.Authors.FindAsync(id);
        if(author == null)
        {
            return NotFound();
        }
        return Ok(new AuthorDto { Id = author.Id, FullName = author.FullName }); 
    }
    [HttpPost]
    public async Task<ActionResult<AuthorDto>> Create(AuthorCreateDto dto)
    {
        var author = new Author { FullName = dto.FullName };
        if(await _context.Authors.AnyAsync(p => p.FullName == dto.FullName))
        {
            return Conflict("Author already exists");
        }
        _context.Authors.Add(author);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = author.Id },new AuthorDto { Id = author.Id, FullName = author.FullName });
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<AuthorDto>> Update(int id, AuthorCreateDto dto)
    {
        var author = await _context.Authors.FindAsync(id);
        if(author == null)
        {
            return NotFound();
        }
        if(await _context.Authors.AnyAsync(p => p.FullName == dto.FullName && p.Id != id))
        {
            return Conflict("Author already exists");
        }
        author.FullName = dto.FullName; 
        await _context.SaveChangesAsync();
        return Ok(new AuthorDto { Id = author.Id, FullName = author.FullName });
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await _context.Authors.Include(g => g.Books).FirstOrDefaultAsync(g => g.Id == id);
        if(author == null)
        {
            return NotFound();
        }
        if (author.Books.Any())
        {
            return Conflict("Can't delete author that has books");
        }
        _context.Authors.Remove(author);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}