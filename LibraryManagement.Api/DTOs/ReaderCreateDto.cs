using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Api.DTOs;

public class ReaderCreateDto
{
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = "";
    
    [Required]
    [StringLength(100)]
    [EmailAddress]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string? Phone { get; set; } 
}