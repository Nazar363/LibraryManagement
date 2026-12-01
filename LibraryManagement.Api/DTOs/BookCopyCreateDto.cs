using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Api.DTOs;

public class BookCopyCreateDto
{
    [Range(1,int.MaxValue)]
    public int BookId {get;set;}
    [Required]
    [StringLength(30)]
    public string InventoryNumber {get;set;} = "";
    [Required]
    [StringLength(20)]
    public string Status {get;set;} = "Available";

}