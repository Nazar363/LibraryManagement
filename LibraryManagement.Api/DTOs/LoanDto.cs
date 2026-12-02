
namespace LibraryManagement.Api.DTOs;
public class LoanDto
{
    public int Id {get;set;}
    public int BookCopyId {get;set;}
    public string BookTitle {get;set;} = "";
    public string InventoryNumber {get;set;} = "";
    public int ReaderId {get;set;}
    public string ReaderName {get;set;} = "";
    public DateTime LoanDate {get;set;}
    public DateTime DueDate {get;set;}
    public DateTime? ReturnDate {get;set;}
}