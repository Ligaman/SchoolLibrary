using Library.Core.Domain;

namespace Library.Core.Repositories;

// Хранилища в паметта. Използват се директно в тестовете, а JsonLibraryStore
// ги използва като работно копие на данните от файла.
// Събитието Changed се вдига след всяка промяна – по него файлът се записва.

public sealed class InMemoryBookRepository : IBookRepository
{
    private readonly Dictionary<int, Book> _items = new Dictionary<int, Book>();
    private int _nextId = 1;

    public event Action? Changed;

    public IEnumerable<Book> All
    {
        get { return _items.Values; }
    }

    /// <summary>Зарежда готови данни (от файл), без да вдига Changed.</summary>
    public void Load(IEnumerable<Book> books)
    {
        _items.Clear();
        foreach (var book in books)
        {
            _items[book.Id] = book;
        }
        _nextId = _items.Count == 0 ? 1 : _items.Keys.Max() + 1;
    }

    public Book Add(Book book)
    {
        var saved = book.WithId(_nextId);
        _nextId++;
        _items[saved.Id] = saved;
        Changed?.Invoke();
        return saved;
    }

    public Book? Get(int id)
    {
        return _items.TryGetValue(id, out var book) ? book : null;
    }

    public void Update(Book book)
    {
        _items[book.Id] = book;
        Changed?.Invoke();
    }

    public Book? FindByIsbn(string isbn)
    {
        if (string.IsNullOrEmpty(isbn))
        {
            return null;
        }
        return _items.Values.FirstOrDefault(b => b.Isbn == isbn);
    }

    public IReadOnlyList<Book> Search(string? query)
    {
        var q = (query ?? "").Trim();
        return _items.Values
            .Where(b => (b.Title + " " + b.Author + " " + b.Isbn).Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(b => b.Id)
            .ToList();
    }
}

public sealed class InMemoryCopyRepository : ICopyRepository
{
    private readonly Dictionary<string, BookCopy> _items = new Dictionary<string, BookCopy>();

    public event Action? Changed;

    public IEnumerable<BookCopy> All
    {
        get { return _items.Values; }
    }

    public void Load(IEnumerable<BookCopy> copies)
    {
        _items.Clear();
        foreach (var copy in copies)
        {
            _items[copy.InventoryNumber] = copy;
        }
    }

    public BookCopy Add(BookCopy copy)
    {
        if (_items.ContainsKey(copy.InventoryNumber))
        {
            throw new DuplicateException(Fields.InventoryNumber,
                $"Инвентарен номер {copy.InventoryNumber} вече съществува.");
        }
        _items[copy.InventoryNumber] = copy;
        Changed?.Invoke();
        return copy;
    }

    public BookCopy? Get(string inventoryNumber)
    {
        return _items.TryGetValue(inventoryNumber, out var copy) ? copy : null;
    }

    public void Update(BookCopy copy)
    {
        _items[copy.InventoryNumber] = copy;
        Changed?.Invoke();
    }

    public IReadOnlyList<BookCopy> FindByBook(int bookId)
    {
        return _items.Values
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.InventoryNumber, StringComparer.Ordinal)
            .ToList();
    }
}

public sealed class InMemoryReaderRepository : IReaderRepository
{
    private readonly Dictionary<int, Reader> _items = new Dictionary<int, Reader>();
    private int _nextId = 1;

    public event Action? Changed;

    public IEnumerable<Reader> All
    {
        get { return _items.Values; }
    }

    public void Load(IEnumerable<Reader> readers)
    {
        _items.Clear();
        foreach (var reader in readers)
        {
            _items[reader.Id] = reader;
        }
        _nextId = _items.Count == 0 ? 1 : _items.Keys.Max() + 1;
    }

    public Reader Add(Reader reader)
    {
        if (FindByCardNumber(reader.CardNumber) != null)
        {
            throw new DuplicateException(Fields.CardNumber,
                $"Читателски номер {reader.CardNumber} вече е издаден.");
        }
        var saved = reader.WithId(_nextId);
        _nextId++;
        _items[saved.Id] = saved;
        Changed?.Invoke();
        return saved;
    }

    public Reader? Get(int id)
    {
        return _items.TryGetValue(id, out var reader) ? reader : null;
    }

    public void Update(Reader reader)
    {
        _items[reader.Id] = reader;
        Changed?.Invoke();
    }

    public Reader? FindByCardNumber(string cardNumber)
    {
        if (string.IsNullOrEmpty(cardNumber))
        {
            return null;
        }
        return _items.Values.FirstOrDefault(r => r.CardNumber == cardNumber);
    }

    public Reader? FindByEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            return null;
        }
        return _items.Values.FirstOrDefault(r => r.Email == email);
    }

    public IReadOnlyList<Reader> Search(string? query)
    {
        var q = (query ?? "").Trim();
        return _items.Values
            .Where(r => (r.FullName + " " + r.ClassName + " " + r.CardNumber).Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.FullName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.Id)
            .ToList();
    }
}

public sealed class InMemoryLoanRepository : ILoanRepository
{
    private readonly Dictionary<int, Loan> _items = new Dictionary<int, Loan>();
    private int _nextId = 1;

    public event Action? Changed;

    public IEnumerable<Loan> All
    {
        get { return _items.Values; }
    }

    public void Load(IEnumerable<Loan> loans)
    {
        _items.Clear();
        foreach (var loan in loans)
        {
            _items[loan.Id] = loan;
        }
        _nextId = _items.Count == 0 ? 1 : _items.Keys.Max() + 1;
    }

    public Loan Add(Loan loan)
    {
        // Втора защита (NFR-10): един екземпляр има най-много едно активно заемане,
        // дори LibraryService да бъде заобиколен.
        if (loan.IsActive && FindActiveByCopy(loan.InventoryNumber) != null)
        {
            throw new DuplicateException(Fields.InventoryNumber,
                $"Екземпляр {loan.InventoryNumber} вече е зает.");
        }
        var saved = loan.WithId(_nextId);
        _nextId++;
        _items[saved.Id] = saved;
        Changed?.Invoke();
        return saved;
    }

    public Loan? Get(int id)
    {
        return _items.TryGetValue(id, out var loan) ? loan : null;
    }

    public void Update(Loan loan)
    {
        _items[loan.Id] = loan;
        Changed?.Invoke();
    }

    public IReadOnlyList<Loan> FindActiveByReader(int readerId)
    {
        return _items.Values
            .Where(l => l.ReaderId == readerId && l.IsActive)
            .OrderBy(l => l.DueOn)
            .ToList();
    }

    public Loan? FindActiveByCopy(string inventoryNumber)
    {
        return _items.Values.FirstOrDefault(l => l.InventoryNumber == inventoryNumber && l.IsActive);
    }

    public IReadOnlyList<Loan> FindAllActive()
    {
        return _items.Values.Where(l => l.IsActive).OrderBy(l => l.DueOn).ToList();
    }
}
