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
public class PublishersController : ControllerBase
{
    private readonly AppDbContext _context;

    public PublishersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<PublisherDto>>> GetAll()
    {
        var items = await _context.Publishers
            .OrderBy(p => p.Name)
            .Select(p => new PublisherDto { Id = p.Id, Name = p.Name })
            .ToListAsync();
        return Ok(items);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<PublisherDto>> GetById(int id)
    {
        var publisher = await _context.Publishers.FindAsync(id);
        if(publisher == null)
        {
            return NotFound();
        }
        return Ok(new PublisherDto { Id = publisher.Id, Name = publisher.Name }); 
    }
    [HttpPost]
    public async Task<ActionResult<PublisherDto>> Create(PublisherCreateDto dto)
    {
        var publisher = new Publisher { Name = dto.Name };
        if(await _context.Publishers.AnyAsync(p => p.Name == dto.Name))
        {
            return Conflict("Author already exists");
        }
        _context.Publishers.Add(publisher);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = publisher.Id },new PublisherDto { Id = publisher.Id, Name = publisher.Name });
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<PublisherDto>> Update(int id, PublisherCreateDto dto)
    {
        var publisher = await _context.Publishers.FindAsync(id);
        if(publisher == null)
        {
            return NotFound();
        }
                if(await _context.Publishers.AnyAsync(p => p.Name == dto.Name && p.Id != id))
        {
            return Conflict("Author already exists");
        }
        publisher.Name = dto.Name; 
        await _context.SaveChangesAsync();
        return Ok(new PublisherDto { Id = publisher.Id, Name = publisher.Name });
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var publisher = await _context.Publishers.FindAsync(id);
        if(publisher == null)
        {
            return NotFound();
        }
        if(await _context.Books.AnyAsync(b => b.PublisherId == id))
        {
            return Conflict("Can't delete publisher that has books");
        }
        _context.Publishers.Remove(publisher);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}