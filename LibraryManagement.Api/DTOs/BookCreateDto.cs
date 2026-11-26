using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Api.DTOs;

public class BookCreateDto
{
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = "";

    [Range(1400, 2100)]
    public int PublishYear { get; set; }

    [Range(1, 10000)]
    public int Pages { get; set; }

    [Required]
    [StringLength(20)]
    public string Isbn { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int PublisherId { get; set; }

    public List<int> AuthorIds { get; set; } = new();
    public List<int> GenreIds { get; set; } = new();
}