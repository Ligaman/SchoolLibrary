using Library.Core.Domain;

namespace Library.Core.Repositories;

// Интерфейси (договори) на хранилищата. LibraryService зависи само от тях,
// затова хранилището може да се смени (памет, JSON файл, база данни),
// без да се променя бизнес логиката. Тук няма бизнес правила – само четене и запис.

public interface IBookRepository
{
    /// <summary>Записва книгата и я връща с попълнен Id.</summary>
    Book Add(Book book);

    Book? Get(int id);

    void Update(Book book);

    Book? FindByIsbn(string isbn);

    /// <summary>
    /// Търсене по заглавие, автор или ISBN, без значение от главни букви (FR-19).
    /// Празна заявка връща всички книги. Резултатът е подреден по заглавие.
    /// </summary>
    IReadOnlyList<Book> Search(string? query);
}

public interface ICopyRepository
{
    /// <summary>Отказва дублиран инвентарен номер с DuplicateException (FR-07).</summary>
    BookCopy Add(BookCopy copy);

    BookCopy? Get(string inventoryNumber);

    void Update(BookCopy copy);

    /// <summary>Екземплярите на книга, подредени по инвентарен номер.</summary>
    IReadOnlyList<BookCopy> FindByBook(int bookId);
}

public interface IReaderRepository
{
    /// <summary>Записва читателя и го връща с попълнен Id.</summary>
    Reader Add(Reader reader);

    Reader? Get(int id);

    void Update(Reader reader);

    Reader? FindByCardNumber(string cardNumber);

    Reader? FindByEmail(string email);

    /// <summary>
    /// Търсене по име, клас или читателски номер (UC-01, стъпка 3).
    /// Празна заявка връща всички читатели. Резултатът е подреден по име.
    /// </summary>
    IReadOnlyList<Reader> Search(string? query);
}

public interface ILoanRepository
{
    /// <summary>
    /// Записва заемането и го връща с попълнен Id. Отказва с DuplicateException
    /// второ активно заемане на същия екземпляр (NFR-10).
    /// </summary>
    Loan Add(Loan loan);

    Loan? Get(int id);

    void Update(Loan loan);

    IReadOnlyList<Loan> FindActiveByReader(int readerId);

    Loan? FindActiveByCopy(string inventoryNumber);

    IReadOnlyList<Loan> FindAllActive();
}
