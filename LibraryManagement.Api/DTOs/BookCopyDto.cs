
namespace LibraryManagement.Api.DTOs;
public class BookCopyDto
{
    public int Id {get;set;}
    public int BookId {get;set;}
    public string BookTitle {get;set;} = "";
    public string InventoryNumber {get;set;} = "";
    public string Status {get;set;} = "";
}