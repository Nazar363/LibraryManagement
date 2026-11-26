using System.ComponentModel.DataAnnotations;
namespace LibraryManagement.Api.DTOs;
public class AuthorCreateDto
{
    [Required]
    [StringLength(100)]
    public string FullName{get;set;} = "";
}