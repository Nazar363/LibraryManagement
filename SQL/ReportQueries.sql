USE LibraryReportsDb;
GO
SELECT Book.Title, STRING_AGG(Author.FullName, N', ') AS Authors, Publisher.Name AS Publisher
FROM Book
JOIN BookAuthor ON BookAuthor.BookId = Book.Id
JOIN Author ON Author.Id = BookAuthor.AuthorId
JOIN Publisher ON Publisher.Id = Book.PublisherId
GROUP BY Book.Id, Book.Title, Publisher.Name
ORDER BY Book.Title;
GO
SELECT X.Name, STRING_AGG(X.FullName, N', ') AS Authors
FROM (
    SELECT DISTINCT Publisher.Id, Publisher.Name, Author.FullName
    FROM Publisher
    JOIN Book ON Publisher.Id = Book.PublisherId
    JOIN BookAuthor ON Book.Id = BookAuthor.BookId
    JOIN Author ON BookAuthor.AuthorId = Author.Id) as X
GROUP BY X.Id, X.Name
ORDER BY X.Name;
GO
SELECT Book.Title, COUNT(BookCopy.Id) AS CopiesAmount
FROM Book
LEFT JOIN BookCopy ON BookCopy.BookId = Book.Id
GROUP BY Book.Title , Book.Id
ORDER BY CopiesAmount DESC;
GO