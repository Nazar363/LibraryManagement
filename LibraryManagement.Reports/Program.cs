using System.Diagnostics;
using System.Net;
using System.Text;
using Microsoft.Data.SqlClient;

const string ConnectionString =
    "Server=.\\SQLEXPRESS;Database=LibraryReportsDb;Trusted_Connection=True;TrustServerCertificate=True;";

var reports = new Dictionary<int, (string Title, string Sql)>
{
    [1] = ("Каталог бібліотеки", """
        SELECT Book.Title AS [Назва книги],
               STRING_AGG(Author.FullName, N', ') AS [Автори],
               Publisher.Name AS [Видавництво]
        FROM Book
        JOIN BookAuthor ON BookAuthor.BookId = Book.Id
        JOIN Author ON Author.Id = BookAuthor.AuthorId
        JOIN Publisher ON Publisher.Id = Book.PublisherId
        GROUP BY Book.Id, Book.Title, Publisher.Name
        ORDER BY Book.Title
        """),
    [2] = ("Видавництва та автори", """
        SELECT X.Name AS [Видавництво],
               STRING_AGG(X.FullName, N', ') AS [Автори]
        FROM (
            SELECT DISTINCT Publisher.Id, Publisher.Name, Author.FullName
            FROM Publisher
            JOIN Book ON Publisher.Id = Book.PublisherId
            JOIN BookAuthor ON Book.Id = BookAuthor.BookId
            JOIN Author ON BookAuthor.AuthorId = Author.Id
        ) AS X
        GROUP BY X.Id, X.Name
        ORDER BY X.Name
        """),
    [3] = ("Книги та кількість примірників", """
        SELECT Book.Title AS [Назва книги],
               COUNT(BookCopy.Id) AS [Кількість примірників]
        FROM Book
        LEFT JOIN BookCopy ON BookCopy.BookId = Book.Id
        GROUP BY Book.Id, Book.Title
        ORDER BY Book.Title
        """)
};

int[] selected;
if (args.Length == 0)
{
    selected = reports.Keys.ToArray();
}
else if (int.TryParse(args[0], out var number) && reports.ContainsKey(number))
{
    selected = new[] { number };
}
else
{
    Console.WriteLine("Використання: LibraryManagement.Reports [1|2|3]  (без параметра: усі звіти)");
    return 1;
}

var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "ReportsOutput");
Directory.CreateDirectory(outputDir);

try
{
    foreach (var n in selected)
    {
        var (title, sql) = reports[n];
        var (headers, rows) = await ReadReportAsync(sql);
        var path = Path.Combine(outputDir, $"report{n}.html");
        await File.WriteAllTextAsync(path, BuildHtml(title, headers, rows), Encoding.UTF8);
        Console.WriteLine($"Звіт {n} збережено: {path}");
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
catch (SqlException ex)
{
    Console.WriteLine($"Помилка бази даних: {ex.Message}");
    return 1;
}

return 0;

static async Task<(List<string> Headers, List<string[]> Rows)> ReadReportAsync(string sql)
{
    var headers = new List<string>();
    var rows = new List<string[]>();

    await using var connection = new SqlConnection(ConnectionString);
    await connection.OpenAsync();
    await using var command = new SqlCommand(sql, connection);
    await using var reader = await command.ExecuteReaderAsync();

    for (var i = 0; i < reader.FieldCount; i++)
    {
        headers.Add(reader.GetName(i));
    }
    while (await reader.ReadAsync())
    {
        var row = new string[reader.FieldCount];
        for (var i = 0; i < reader.FieldCount; i++)
        {
            row[i] = reader.IsDBNull(i) ? "" : reader.GetValue(i).ToString() ?? "";
        }
        rows.Add(row);
    }
    return (headers, rows);
}

static string BuildHtml(string title, List<string> headers, List<string[]> rows)
{
    var sb = new StringBuilder();
    sb.AppendLine("<!DOCTYPE html>");
    sb.AppendLine("<html lang=\"uk\"><head><meta charset=\"utf-8\">");
    sb.AppendLine($"<title>{WebUtility.HtmlEncode(title)}</title>");
    sb.AppendLine("""
        <style>
          body { font-family: 'Times New Roman', serif; margin: 30px; }
          h1 { font-size: 22px; }
          table { border-collapse: collapse; width: 100%; }
          th, td { border: 1px solid #444; padding: 6px 10px; text-align: left; }
          th { background: #e8e8e8; }
          .meta { color: #555; margin-bottom: 14px; }
          button { padding: 8px 16px; margin-bottom: 14px; }
          @media print { .noprint { display: none; } }
        </style>
        """);
    sb.AppendLine("</head><body>");
    sb.AppendLine("<button class=\"noprint\" onclick=\"window.print()\">Друк</button>");
    sb.AppendLine($"<h1>{WebUtility.HtmlEncode(title)}</h1>");
    sb.AppendLine($"<div class=\"meta\">Сформовано: {DateTime.Now:dd.MM.yyyy HH:mm} · Записів: {rows.Count}</div>");
    sb.AppendLine("<table><thead><tr>");
    foreach (var h in headers)
    {
        sb.AppendLine($"<th>{WebUtility.HtmlEncode(h)}</th>");
    }
    sb.AppendLine("</tr></thead><tbody>");
    foreach (var row in rows)
    {
        sb.AppendLine("<tr>");
        foreach (var cell in row)
        {
            sb.AppendLine($"<td>{WebUtility.HtmlEncode(cell)}</td>");
        }
        sb.AppendLine("</tr>");
    }
    sb.AppendLine("</tbody></table></body></html>");
    return sb.ToString();
}