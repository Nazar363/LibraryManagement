namespace LibraryManagement.Api.DTOs;

public class BookDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int PublishYear { get; set; }
    public int Pages { get; set; }
    public string Isbn { get; set; } = "";
    public int PublisherId { get; set; }
    public string PublisherName { get; set; } = "";
    public List<string> Authors { get; set; } = new();
    public List<string> Genres { get; set; } = new();
    public int CopiesCount { get; set; }
}