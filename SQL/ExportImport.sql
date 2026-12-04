DELETE FROM LibraryReportsDb.dbo.BookCopy; 
DELETE FROM LibraryReportsDb.dbo.BookAuthor;
DELETE FROM LibraryReportsDb.dbo.Book;
DELETE FROM LibraryReportsDb.dbo.Author;
DELETE FROM LibraryReportsDb.dbo.Publisher;

INSERT INTO LibraryReportsDb.dbo.Publisher (Id, Name)
SELECT Id, Name FROM LibraryDb.dbo.Publisher;

INSERT INTO LibraryReportsDb.dbo.Author (Id, FullName)
SELECT Id, FullName FROM LibraryDb.dbo.Author;

INSERT INTO LibraryReportsDb.dbo.Book (Id, Title, PublisherId)
SELECT Id, Title, PublisherId FROM LibraryDb.dbo.Book;

INSERT INTO LibraryReportsDb.dbo.BookAuthor (BookId, AuthorId)
SELECT BookId, AuthorId FROM LibraryDb.dbo.BookAuthor;

INSERT INTO LibraryReportsDb.dbo.BookCopy (Id, BookId)
SELECT Id, BookId FROM LibraryDb.dbo.BookCopy;