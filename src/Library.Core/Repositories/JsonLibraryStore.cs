using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Library.Core.Domain;

namespace Library.Core.Repositories;

/// <summary>
/// Трайно съхранение в един JSON файл.
/// При отваряне зарежда данните в хранилищата в паметта, а след всяка промяна
/// записва целия файл. Записът е през временен файл, за да не се повреди
/// оригиналът, ако програмата спре по средата.
/// </summary>
public sealed class JsonLibraryStore
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly string _path;

    public InMemoryBookRepository Books { get; } = new InMemoryBookRepository();
    public InMemoryCopyRepository Copies { get; } = new InMemoryCopyRepository();
    public InMemoryReaderRepository Readers { get; } = new InMemoryReaderRepository();
    public InMemoryLoanRepository Loans { get; } = new InMemoryLoanRepository();

    public JsonLibraryStore(string path)
    {
        _path = path;
        Load();
        Books.Changed += Save;
        Copies.Changed += Save;
        Readers.Changed += Save;
        Loans.Changed += Save;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            // кирилицата се записва четимо, а не като А
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private void Load()
    {
        if (!File.Exists(_path))
        {
            return; // първо стартиране – празна библиотека
        }

        try
        {
            var file = JsonSerializer.Deserialize<LibraryFile>(File.ReadAllText(_path), Options) ?? new LibraryFile();

            Books.Load(file.Books.Select(b => new Book(b.Id, b.Title, b.Author, b.Isbn, b.Year, b.Genre)));
            Copies.Load(file.Copies.Select(c =>
                new BookCopy(c.InventoryNumber, c.BookId, c.Status, c.Shelf, c.ReferenceOnly)));
            Readers.Load(file.Readers.Select(r =>
                new Reader(r.Id, r.FullName, r.Role, r.ClassName, r.Email, r.Active, r.CardNumber)));
            Loans.Load(file.Loans.Select(l =>
                new Loan(l.Id, l.InventoryNumber, l.ReaderId, l.LoanedOn, l.DueOn, l.ReturnedOn, l.Extended)));
        }
        catch (Exception error) when (error is JsonException || error is LibraryException || error is ArgumentException)
        {
            throw new LibraryException(
                $"Файлът с данни е повреден и не може да се прочете: {_path}. Причина: {error.Message}");
        }
    }

    private void Save()
    {
        var file = new LibraryFile
        {
            Books = Books.All.OrderBy(b => b.Id).Select(b => new BookDto
            {
                Id = b.Id, Title = b.Title, Author = b.Author, Isbn = b.Isbn, Year = b.Year, Genre = b.Genre
            }).ToList(),
            Copies = Copies.All.OrderBy(c => c.InventoryNumber, StringComparer.Ordinal).Select(c => new CopyDto
            {
                InventoryNumber = c.InventoryNumber, BookId = c.BookId, Status = c.Status,
                Shelf = c.Shelf, ReferenceOnly = c.ReferenceOnly
            }).ToList(),
            Readers = Readers.All.OrderBy(r => r.Id).Select(r => new ReaderDto
            {
                Id = r.Id, CardNumber = r.CardNumber, FullName = r.FullName, Role = r.Role,
                ClassName = r.ClassName, Email = r.Email, Active = r.Active
            }).ToList(),
            Loans = Loans.All.OrderBy(l => l.Id).Select(l => new LoanDto
            {
                Id = l.Id, InventoryNumber = l.InventoryNumber, ReaderId = l.ReaderId, LoanedOn = l.LoanedOn,
                DueOn = l.DueOn, ReturnedOn = l.ReturnedOn, Extended = l.Extended
            }).ToList()
        };

        var folder = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(file, Options));
        File.Move(temporary, _path, true);
    }
}

// Формат на файла. Отделен е от модела, за да може моделът да остане
// неизменяем и да проверява данните си в конструктора.

public sealed class LibraryFile
{
    public int Version { get; set; } = 1;
    public List<BookDto> Books { get; set; } = new List<BookDto>();
    public List<CopyDto> Copies { get; set; } = new List<CopyDto>();
    public List<ReaderDto> Readers { get; set; } = new List<ReaderDto>();
    public List<LoanDto> Loans { get; set; } = new List<LoanDto>();
}

public sealed class BookDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public int? Year { get; set; }
    public string Genre { get; set; } = "";
}

public sealed class CopyDto
{
    public string InventoryNumber { get; set; } = "";
    public int BookId { get; set; }
    public CopyStatus Status { get; set; }
    public string Shelf { get; set; } = "";
    public bool ReferenceOnly { get; set; }
}

public sealed class ReaderDto
{
    public int Id { get; set; }
    public string CardNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public ReaderRole Role { get; set; }
    public string ClassName { get; set; } = "";
    public string Email { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class LoanDto
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = "";
    public int ReaderId { get; set; }
    public DateOnly LoanedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
    public bool Extended { get; set; }
}
