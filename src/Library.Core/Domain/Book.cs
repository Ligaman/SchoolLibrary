namespace Library.Core.Domain;

/// <summary>
/// Заглавие в каталога (FR-05). Описва книгата, а не конкретен екземпляр –
/// наличността се определя от екземплярите (BookCopy).
/// Обектът е неизменяем и винаги валиден: данните се почистват и проверяват в конструктора.
/// </summary>
public sealed class Book
{
    public int Id { get; }
    public string Title { get; }
    public string Author { get; }
    public string Isbn { get; }
    public int? Year { get; }
    public string Genre { get; }

    public Book(int id, string? title, string? author, string? isbn = null, int? year = null, string? genre = null)
    {
        Id = id;
        Title = Validate.Title(title);
        Author = Validate.Author(author);
        Isbn = Validate.Isbn(isbn);
        Year = Validate.Year(year);
        Genre = Validate.Optional(genre, Fields.Genre, "Жанр", 100);
    }

    public Book WithId(int id)
    {
        return new Book(id, Title, Author, Isbn, Year, Genre);
    }
}
