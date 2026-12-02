using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Api.DTOs;

public class LoanCreateDto
{
    [Range(1,int.MaxValue)]
    public int BookCopyId {get;set;}
    [Range(1,int.MaxValue)]
    public int ReaderId {get;set;}
    public DateTime DueDate {get;set;}
}