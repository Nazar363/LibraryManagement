using System.ComponentModel.DataAnnotations;
namespace LibraryManagement.Api.DTOs;
public class GenreCreateDto
{
    [Required]
    [StringLength(50)]
    public string Name{get;set;} = "";
}