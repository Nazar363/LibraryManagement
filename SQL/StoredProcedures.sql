USE LibraryDb;
GO

CREATE OR ALTER PROCEDURE usp_AddBookWithAuthor
    @Title NVARCHAR(200),
    @PublishYear INT,
    @Pages INT,
    @Isbn NVARCHAR(20),
    @PublisherId INT,
    @AuthorId INT
AS
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;
            INSERT INTO Book (Title,PublishYear,Pages,Isbn,PublisherId) VALUES (@Title,@PublishYear,@Pages,@Isbn,@PublisherId);
            DECLARE @BookId INT = SCOPE_IDENTITY();
            INSERT INTO BookAuthor (BookId, AuthorId) VALUES (@BookId, @AuthorId);
        COMMIT TRANSACTION;
        SELECT @BookId AS Value;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO