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
public class GenresController : ControllerBase
{
    private readonly AppDbContext _context;

    public GenresController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<GenreDto>>> GetAll()
    {
        var items = await _context.Genres
            .OrderBy(p => p.Name)
            .Select(p => new GenreDto { Id = p.Id, Name = p.Name })
            .ToListAsync();
        return Ok(items);
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<GenreDto>> GetById(int id)
    {
        var genre = await _context.Genres.FindAsync(id);
        if(genre == null)
        {
            return NotFound();
        }
        return Ok(new GenreDto { Id = genre.Id, Name = genre.Name }); 
    }
    [HttpPost]
    public async Task<ActionResult<GenreDto>> Create(GenreCreateDto dto)
    {
        if(await _context.Genres.AnyAsync(g => g.Name == dto.Name))
        {
            return Conflict("Genre already exists");
        }
        var genre = new Genre { Name = dto.Name };
        _context.Genres.Add(genre);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = genre.Id },new GenreDto { Id = genre.Id, Name = genre.Name });
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<GenreDto>> Update(int id, GenreCreateDto dto)
    {
        var genre = await _context.Genres.FindAsync(id);
        if(genre == null)
        {
            return NotFound();
        }
        if(await _context.Genres.AnyAsync(g => g.Name == dto.Name && g.Id != id))
        {
            return Conflict("A genre with this name already exists.");
        }
        genre.Name = dto.Name; 
        await _context.SaveChangesAsync();
        return Ok(new GenreDto { Id = genre.Id, Name = genre.Name });
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var genre = await _context.Genres.Include(g => g.Books).FirstOrDefaultAsync(g => g.Id == id);
        if(genre == null)
        {
            return NotFound();
        }
        if (genre.Books.Any())
        {
            return Conflict("Can't delete genre that contains books");
        }
        _context.Genres.Remove(genre);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}