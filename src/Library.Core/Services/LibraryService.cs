using Library.Core.Domain;
using Library.Core.Repositories;

namespace Library.Core.Services;

/// <summary>
/// Цялата бизнес логика на библиотеката – единственият вход от интерфейса.
/// Получава хранилищата отвън (dependency injection), за да може в тестовете
/// да се ползват хранилища в паметта, а в приложението – файл.
/// При невалидни данни хвърля ValidationException, при дублиране – DuplicateException,
/// при липсващ запис – NotFoundException. Всички носят съобщение за потребителя.
///
/// Спринт 5: книги, екземпляри и читатели. Спринт 6: заемане и връщане.
/// Удължаване и списък с просрочени са със сигнатури и чакат следващите задачи.
/// </summary>
public sealed class LibraryService
{
    private readonly IBookRepository _books;
    private readonly ICopyRepository _copies;
    private readonly IReaderRepository _readers;
    private readonly ILoanRepository _loans;

    public LoanPolicy Policy { get; }

    public LibraryService(IBookRepository books, ICopyRepository copies, IReaderRepository readers,
        ILoanRepository loans, LoanPolicy? policy = null)
    {
        _books = books;
        _copies = copies;
        _readers = readers;
        _loans = loans;
        Policy = policy ?? new LoanPolicy();
    }

    // ------------------------------------------------------------------ Книги

    /// <summary>Добавя заглавие (FR-05). ISBN, ако е въведен, трябва да е уникален.</summary>
    public Book AddBook(string? title, string? author, string? isbn = null, int? year = null, string? genre = null)
    {
        var book = new Book(0, title, author, isbn, year, genre);
        EnsureIsbnIsFree(book.Isbn, null);
        return _books.Add(book);
    }

    public Book GetBook(int id)
    {
        var book = _books.Get(id);
        if (book == null)
        {
            throw new NotFoundException($"Няма книга с номер {id}.");
        }
        return book;
    }

    /// <summary>Редактира книга. Подават се всички полета с новите им стойности.</summary>
    public Book UpdateBook(int id, string? title, string? author, string? isbn, int? year, string? genre)
    {
        GetBook(id); // трябва да съществува
        var updated = new Book(id, title, author, isbn, year, genre); // валидира всички полета
        EnsureIsbnIsFree(updated.Isbn, id);
        _books.Update(updated);
        return updated;
    }

    /// <summary>Търсене по заглавие, автор или ISBN (FR-18, FR-19). Празно = всички.</summary>
    public IReadOnlyList<Book> SearchBooks(string? query = null)
    {
        return _books.Search(query);
    }

    // ------------------------------------------------------------- Екземпляри

    /// <summary>Добавя екземпляр с уникален инвентарен номер (FR-06, FR-07).</summary>
    public BookCopy AddCopy(int bookId, string? inventoryNumber, string? shelf = null, bool referenceOnly = false)
    {
        GetBook(bookId); // книгата трябва да съществува
        var copy = new BookCopy(inventoryNumber, bookId, CopyStatus.Available, shelf, referenceOnly);

        var existing = _copies.Get(copy.InventoryNumber);
        if (existing != null)
        {
            var owner = _books.Get(existing.BookId);
            var title = owner == null ? "друга книга" : $"„{owner.Title}“";
            throw new DuplicateException(Fields.InventoryNumber,
                $"Инвентарен номер {copy.InventoryNumber} вече е даден на екземпляр от {title}.");
        }
        return _copies.Add(copy);
    }

    public BookCopy GetCopy(string? inventoryNumber)
    {
        var number = Validate.InventoryNumber(inventoryNumber);
        var copy = _copies.Get(number);
        if (copy == null)
        {
            throw new NotFoundException($"Няма екземпляр с инвентарен номер {number}.");
        }
        return copy;
    }

    public IReadOnlyList<BookCopy> CopiesOfBook(int bookId)
    {
        GetBook(bookId);
        return _copies.FindByBook(bookId);
    }

    /// <summary>
    /// Редактира рафта и признака „само в библиотеката“.
    /// Инвентарният номер не се променя – той е идентификаторът.
    /// </summary>
    public BookCopy UpdateCopy(string? inventoryNumber, string? shelf, bool referenceOnly)
    {
        var updated = GetCopy(inventoryNumber).WithDetails(shelf, referenceOnly);
        _copies.Update(updated);
        return updated;
    }

    /// <summary>Отписва екземпляр (FR-09). Записът се пази; зает екземпляр не се отписва.</summary>
    public BookCopy WriteOffCopy(string? inventoryNumber)
    {
        var copy = GetCopy(inventoryNumber);
        if (copy.Status == CopyStatus.Loaned)
        {
            throw new ValidationException(Fields.Status,
                "Екземплярът е зает. Първо трябва да бъде върнат, после отписан.");
        }
        var updated = copy.WithStatus(CopyStatus.WrittenOff);
        _copies.Update(updated);
        return updated;
    }

    /// <summary>Брой екземпляри, които могат да се заемат в момента (FR-20).</summary>
    public int AvailableCopies(int bookId)
    {
        return CopiesOfBook(bookId).Count(c => c.IsAvailable);
    }

    /// <summary>Брой екземпляри във фонда (без отписаните).</summary>
    public int TotalCopies(int bookId)
    {
        return CopiesOfBook(bookId).Count(c => c.Status != CopyStatus.WrittenOff);
    }

    // --------------------------------------------------------------- Читатели

    /// <summary>
    /// Регистрира читател (FR-10). Читателският номер е уникален;
    /// ако не е подаден, се издава следващият свободен.
    /// </summary>
    public Reader RegisterReader(string? fullName, ReaderRole role, string? className = null,
        string? email = null, string? cardNumber = null)
    {
        var reader = new Reader(0, fullName, role, className, email, true, cardNumber);

        if (reader.CardNumber.Length > 0)
        {
            if (_readers.FindByCardNumber(reader.CardNumber) != null)
            {
                throw new DuplicateException(Fields.CardNumber,
                    $"Читателски номер {reader.CardNumber} вече е издаден.");
            }
        }
        else
        {
            reader = reader.WithCardNumber(NextCardNumber());
        }

        EnsureEmailIsFree(reader.Email, null);
        return _readers.Add(reader);
    }

    public Reader GetReader(int id)
    {
        var reader = _readers.Get(id);
        if (reader == null)
        {
            throw new NotFoundException($"Няма читател с номер {id}.");
        }
        return reader;
    }

    public Reader GetReaderByCard(string? cardNumber)
    {
        var number = Validate.CardNumber(cardNumber);
        var reader = _readers.FindByCardNumber(number);
        if (reader == null)
        {
            var shown = number.Length > 0 ? number : "(празно)";
            throw new NotFoundException($"Няма читател с читателски номер {shown}.");
        }
        return reader;
    }

    /// <summary>Търсене по име, клас или читателски номер. Празно = всички.</summary>
    public IReadOnlyList<Reader> SearchReaders(string? query = null)
    {
        return _readers.Search(query);
    }

    /// <summary>
    /// Редактира читател. Читателският номер и състоянието активен/деактивиран се запазват.
    /// </summary>
    public Reader UpdateReader(int id, string? fullName, ReaderRole role, string? className, string? email)
    {
        var current = GetReader(id);
        var updated = new Reader(id, fullName, role, className, email, current.Active, current.CardNumber);
        EnsureEmailIsFree(updated.Email, id);
        _readers.Update(updated);
        return updated;
    }

    /// <summary>Деактивира или активира читател. Читатели не се изтриват (FR-11).</summary>
    public Reader SetReaderActive(int id, bool active)
    {
        var updated = GetReader(id).WithActive(active);
        _readers.Update(updated);
        return updated;
    }

    // ------------------------------------------------------ Заемане и връщане

    /// <summary>
    /// Може ли читателят да заема изобщо (BR-05, BR-03, BR-01) и какво има заето в момента.
    /// Не хвърля при отказ – причината е в Refusal, за да може екранът да я покаже веднага
    /// след избора на читател, още преди да е въведена книга.
    /// </summary>
    public ReaderLoanStatus GetReaderStatus(int readerId, DateOnly today)
    {
        var reader = _readers.Get(readerId);
        if (reader == null)
        {
            throw new LoanRefusedException(RefusalCode.ReaderNotFound, $"(номер {readerId})");
        }

        var active = LoansOfReader(readerId);
        var overdue = active.Where(d => d.Loan.IsOverdue(today)).ToList();
        var max = Policy.MaxLoans(reader.Role);

        LoanRefusedException? refusal = null;
        if (!reader.Active)
        {
            refusal = new LoanRefusedException(RefusalCode.ReaderInactive,
                $"{reader.FullName} ({reader.CardNumber}) не може да заема книги.");
        }
        else if (overdue.Count > 0)
        {
            var first = overdue[0];
            var more = overdue.Count > 1 ? $" и още {overdue.Count - 1}" : "";
            refusal = new LoanRefusedException(RefusalCode.HasOverdue,
                $"„{first.Book.Title}“ ({first.Copy.InventoryNumber}) е просрочена с " +
                $"{DaysText(first.Loan.DaysOverdue(today))}{more}. Първо трябва да бъде върната.");
        }
        else if (active.Count >= max)
        {
            refusal = new LoanRefusedException(RefusalCode.LimitReached,
                $"{reader.FullName} има {active.Count} от {max} позволени книги.");
        }

        return new ReaderLoanStatus(reader, active, max, overdue, refusal);
    }

    /// <summary>
    /// Проверява дали заемането е позволено и изчислява срока, без да записва нищо.
    /// Ред на проверките: BR-05 активен читател → BR-03 няма просрочени → BR-01 лимит →
    /// екземплярът съществува → не е отписан/изгубен → BR-06 не е само за четене →
    /// BR-04 не е зает. При нарушение хвърля LoanRefusedException.
    /// </summary>
    public LoanPreview CheckLoan(int readerId, string? inventoryNumber, DateOnly today)
    {
        var status = GetReaderStatus(readerId, today);
        if (status.Refusal != null)
        {
            throw status.Refusal;
        }

        var number = Validate.InventoryNumber(inventoryNumber);
        var copy = _copies.Get(number);
        if (copy == null)
        {
            throw new LoanRefusedException(RefusalCode.CopyNotFound, $"({number})");
        }
        var book = GetBook(copy.BookId);

        if (copy.Status == CopyStatus.WrittenOff || copy.Status == CopyStatus.Lost)
        {
            throw new LoanRefusedException(RefusalCode.CopyNotAvailable,
                $"{number} е със статус „{copy.Status.ToBulgarian()}“.");
        }
        if (copy.ReferenceOnly)
        {
            throw new LoanRefusedException(RefusalCode.ReferenceOnly,
                $"„{book.Title}“ ({number}) е само за четене в библиотеката.");
        }

        var current = _loans.FindActiveByCopy(number);
        if (current != null || copy.Status == CopyStatus.Loaned)
        {
            var message = $"{number} вече е зает";
            var holder = current == null ? null : _readers.Get(current.ReaderId);
            if (holder != null)
            {
                message += $" от {holder.FullName} ({holder.CardNumber})";
            }
            if (current != null)
            {
                message += $" до {current.DueOn:dd.MM.yyyy}";
            }
            throw new LoanRefusedException(RefusalCode.CopyNotAvailable, message + ".");
        }

        return new LoanPreview(status.Reader, copy, book, DueDate(status.Reader.Role, today));
    }

    /// <summary>
    /// Заема екземпляр на читател (UC-01, FR-12, FR-13): проверява правилата,
    /// изчислява срока, записва заемането и маркира екземпляра като зает.
    /// </summary>
    public Loan LendCopy(int readerId, string? inventoryNumber, DateOnly today)
    {
        var preview = CheckLoan(readerId, inventoryNumber, today);
        var loan = _loans.Add(new Loan(0, preview.Copy.InventoryNumber, preview.Reader.Id, today, preview.DueOn));
        _copies.Update(preview.Copy.WithStatus(CopyStatus.Loaned));
        return loan;
    }

    /// <summary>
    /// Срок за връщане (BR-02): днес + дните според ролята.
    /// Ако се пада в събота или неделя, се премества на понеделник.
    /// </summary>
    public DateOnly DueDate(ReaderRole role, DateOnly today)
    {
        var due = today.AddDays(Policy.LoanDays(role));
        if (due.DayOfWeek == DayOfWeek.Saturday)
        {
            due = due.AddDays(2);
        }
        else if (due.DayOfWeek == DayOfWeek.Sunday)
        {
            due = due.AddDays(1);
        }
        return due;
    }

    /// <summary>
    /// Намира активното заемане на екземпляр – за преглед преди връщане (UC-02, стъпка 4).
    /// Ако екземплярът не е зает, хвърля LoanRefusedException(NotLoaned).
    /// </summary>
    public LoanDetails FindActiveLoan(string? inventoryNumber)
    {
        var number = Validate.InventoryNumber(inventoryNumber);
        var copy = _copies.Get(number);
        if (copy == null)
        {
            throw new LoanRefusedException(RefusalCode.CopyNotFound, $"({number})");
        }
        var loan = _loans.FindActiveByCopy(number);
        if (loan == null)
        {
            throw new LoanRefusedException(RefusalCode.NotLoaned,
                $"{number} е със статус „{copy.Status.ToBulgarian()}“.");
        }
        return Details(loan);
    }

    /// <summary>
    /// Приема върнат екземпляр (UC-02, FR-15, BR-08): приключва заемането с днешна дата
    /// и прави екземпляра отново наличен. Връща приключеното заемане (DaysLate показва закъснението).
    /// </summary>
    public Loan ReturnCopy(string? inventoryNumber, DateOnly today)
    {
        var details = FindActiveLoan(inventoryNumber);
        var closed = details.Loan.Returned(today); // отказва дата преди датата на заемане
        _loans.Update(closed);
        if (details.Copy.Status == CopyStatus.Loaned)
        {
            _copies.Update(details.Copy.WithStatus(CopyStatus.Available));
        }
        return closed;
    }

    /// <summary>Активни заемания на читател, най-ранният срок първи (FR-23).</summary>
    public IReadOnlyList<LoanDetails> LoansOfReader(int readerId)
    {
        return _loans.FindActiveByReader(readerId).Select(Details).OrderBy(d => d.Loan.DueOn).ToList();
    }

    /// <summary>
    /// Всички заети в момента книги, най-ранният срок първи.
    /// Търси по заглавие, инвентарен номер, име, клас или читателски номер.
    /// </summary>
    public IReadOnlyList<LoanDetails> ActiveLoans(string? query = null)
    {
        var q = (query ?? "").Trim();
        return _loans.FindAllActive()
            .Select(Details)
            .Where(d => (d.Book.Title + " " + d.Copy.InventoryNumber + " " + d.Reader.FullName + " " +
                         d.Reader.ClassName + " " + d.Reader.CardNumber).Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Loan.DueOn)
            .ThenBy(d => d.Copy.InventoryNumber, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Удължава веднъж с Policy.ExtensionDays (BR-07). Задача #14.</summary>
    public Loan ExtendLoan(int loanId, DateOnly today)
    {
        throw new NotImplementedException("Задача #14 от backlog-а.");
    }

    /// <summary>Списък с просрочени заемания по клас (FR-21, FR-22). Задача #11.</summary>
    public IReadOnlyList<LoanDetails> OverdueLoans(DateOnly today, string? className = null)
    {
        throw new NotImplementedException("Задача #11 от backlog-а.");
    }

    /// <summary>„1 ден“, „5 дни“.</summary>
    public static string DaysText(int days)
    {
        return days == 1 ? "1 ден" : days + " дни";
    }

    private LoanDetails Details(Loan loan)
    {
        var copy = _copies.Get(loan.InventoryNumber)
                   ?? throw new LibraryException($"Липсва екземпляр {loan.InventoryNumber} за заемане № {loan.Id}.");
        var reader = _readers.Get(loan.ReaderId)
                     ?? throw new LibraryException($"Липсва читател № {loan.ReaderId} за заемане № {loan.Id}.");
        return new LoanDetails(loan, copy, GetBook(copy.BookId), reader);
    }

    // ---------------------------------------------------------------- Помощни

    private void EnsureIsbnIsFree(string isbn, int? exceptBookId)
    {
        var other = _books.FindByIsbn(isbn);
        if (other != null && other.Id != exceptBookId)
        {
            throw new DuplicateException(Fields.Isbn,
                $"Книга с ISBN {isbn} вече съществува: „{other.Title}“. " +
                "Ако имате още една бройка, добавете екземпляр към нея.");
        }
    }

    private void EnsureEmailIsFree(string email, int? exceptReaderId)
    {
        var other = _readers.FindByEmail(email);
        if (other != null && other.Id != exceptReaderId)
        {
            throw new DuplicateException(Fields.Email,
                $"Имейлът {email} вече се използва от {other.FullName} ({other.CardNumber}).");
        }
    }

    private string NextCardNumber()
    {
        var number = _readers.Search(null).Count + 1;
        while (_readers.FindByCardNumber("R-" + number.ToString("D4")) != null)
        {
            number++;
        }
        return "R-" + number.ToString("D4");
    }
}
