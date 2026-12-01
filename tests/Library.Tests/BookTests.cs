using Library.Core.Domain;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>Модул „Книги“: заглавията в каталога.</summary>
[TestFixture("memory")]
[TestFixture("file")]
public class BookTests : ServiceTestBase
{
    public BookTests(string backend) : base(backend)
    {
    }

    // --- Създаване и преглед ---

    [Test]
    public void AddBook_AssignsIdAndCleansData()
    {
        var book = Service.AddBook("  Под   игото ", " Иван Вазов ", ValidIsbn13, 1894, "роман");

        Assert.That(book.Id, Is.GreaterThan(0));
        Assert.That(book.Title, Is.EqualTo("Под игото"));
        Assert.That(book.Author, Is.EqualTo("Иван Вазов"));
        Assert.That(book.Isbn, Is.EqualTo("9783161484100"));
        Assert.That(book.Year, Is.EqualTo(1894));
    }

    [Test]
    public void GetBook_ReturnsSavedBook()
    {
        var added = AddBook(genre: "роман");

        var loaded = Service.GetBook(added.Id);

        Assert.That(loaded.Title, Is.EqualTo("Под игото"));
        Assert.That(loaded.Genre, Is.EqualTo("роман"));
    }

    [Test]
    public void GetMissingBook_ThrowsNotFound()
    {
        var error = Assert.Throws<NotFoundException>(() => Service.GetBook(99))!;
        Assert.That(error.Message, Does.Contain("99"));
    }

    [Test]
    public void EachBook_GetsItsOwnId()
    {
        var first = AddBook();
        var second = AddBook("Чичовци");

        Assert.That(second.Id, Is.Not.EqualTo(first.Id));
    }

    // --- Валидация ---

    [Test]
    public void InvalidBook_IsRejectedAndNotSaved()
    {
        Assert.Throws<ValidationException>(() => Service.AddBook("", "Иван Вазов"));
        Assert.Throws<ValidationException>(() => Service.AddBook("Чичовци", "   "));
        Assert.Throws<ValidationException>(() => Service.AddBook("Чичовци", "Иван Вазов", year: 3024));
        Assert.Throws<ValidationException>(() => Service.AddBook("Чичовци", "Иван Вазов", isbn: "123"));

        Assert.That(Service.SearchBooks(), Is.Empty);
    }

    [Test]
    public void DuplicateIsbn_IsRejected_EvenWithDifferentFormatting()
    {
        AddBook(isbn: ValidIsbn13);

        var error = Assert.Throws<DuplicateException>(() => AddBook("Друго заглавие", isbn: "9783161484100"))!;

        Assert.That(error.Field, Is.EqualTo(Fields.Isbn));
        Assert.That(error.Message, Does.Contain("Под игото"));
        Assert.That(Service.SearchBooks(), Has.Count.EqualTo(1));
    }

    [Test]
    public void BooksWithoutIsbn_DoNotConflict()
    {
        AddBook("Чичовци");
        AddBook("Немили-недраги");

        Assert.That(Service.SearchBooks(), Has.Count.EqualTo(2));
    }

    // --- Редактиране ---

    [Test]
    public void UpdateBook_SavesNewValues()
    {
        var book = AddBook(year: 1894);

        Service.UpdateBook(book.Id, "Под игото (ново издание)", "Иван Вазов", null, 1894, "роман");

        var saved = Service.GetBook(book.Id);
        Assert.That(saved.Title, Is.EqualTo("Под игото (ново издание)"));
        Assert.That(saved.Genre, Is.EqualTo("роман"));
        Assert.That(saved.Year, Is.EqualTo(1894));
    }

    [Test]
    public void UpdateWithInvalidData_KeepsOldValues()
    {
        var book = AddBook();

        Assert.Throws<ValidationException>(() => Service.UpdateBook(book.Id, "", "Иван Вазов", null, null, null));

        Assert.That(Service.GetBook(book.Id).Title, Is.EqualTo("Под игото"));
    }

    [Test]
    public void Update_CannotTakeAnotherBooksIsbn()
    {
        AddBook(isbn: ValidIsbn13);
        var other = AddBook("Чичовци", isbn: ValidIsbn10);

        Assert.Throws<DuplicateException>(
            () => Service.UpdateBook(other.Id, "Чичовци", "Иван Вазов", ValidIsbn13, null, null));
    }

    [Test]
    public void Update_CanKeepOwnIsbn()
    {
        var book = AddBook(isbn: ValidIsbn13);

        Service.UpdateBook(book.Id, "Под игото", "Иван Вазов", ValidIsbn13, null, "роман");

        Assert.That(Service.GetBook(book.Id).Genre, Is.EqualTo("роман"));
    }

    [Test]
    public void UpdateMissingBook_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => Service.UpdateBook(99, "Нещо", "Някой", null, null, null));
    }

    // --- Търсене ---

    [Test]
    public void Search_IsPartialAndIgnoresCaseInCyrillic()
    {
        AddBook();
        AddBook("Тютюн", "Димитър Димов");

        Assert.That(Service.SearchBooks("ПОД ИГО").Select(b => b.Title), Is.EqualTo(new[] { "Под игото" }));
        Assert.That(Service.SearchBooks("димов").Select(b => b.Title), Is.EqualTo(new[] { "Тютюн" }));
        Assert.That(Service.SearchBooks("няма такава"), Is.Empty);
    }

    [Test]
    public void SearchWithoutQuery_ListsAllSortedByTitle()
    {
        AddBook("Тютюн");
        AddBook("Бай Ганьо");
        AddBook("Под игото");

        Assert.That(Service.SearchBooks().Select(b => b.Title),
            Is.EqualTo(new[] { "Бай Ганьо", "Под игото", "Тютюн" }));
    }
}
