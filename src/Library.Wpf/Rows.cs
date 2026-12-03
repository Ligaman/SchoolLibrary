using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

// Редове за таблиците в главния прозорец: готов текст за всяка колона.

public sealed class BookRow
{
    public BookRow(Book book, int available, int total)
    {
        Book = book;
        Availability = available + " от " + total;
    }

    public Book Book { get; }
    public int Id { get { return Book.Id; } }
    public string Title { get { return Book.Title; } }
    public string Author { get { return Book.Author; } }
    public string Year { get { return Book.Year.HasValue ? Book.Year.Value.ToString() : ""; } }
    public string Genre { get { return Book.Genre; } }
    public string Isbn { get { return Book.Isbn; } }
    public string Availability { get; }
}

public sealed class CopyRow
{
    public CopyRow(BookCopy copy)
    {
        Copy = copy;
    }

    public BookCopy Copy { get; }
    public string InventoryNumber { get { return Copy.InventoryNumber; } }
    public string Status { get { return Copy.Status.ToBulgarian(); } }
    public string Shelf { get { return Copy.Shelf; } }
    public string ReferenceOnly { get { return Copy.ReferenceOnly ? "да" : ""; } }
}

public sealed class ReaderRow
{
    public ReaderRow(Reader reader)
    {
        Reader = reader;
    }

    public Reader Reader { get; }
    public int Id { get { return Reader.Id; } }
    public string CardNumber { get { return Reader.CardNumber; } }
    public string FullName { get { return Reader.FullName; } }
    public string Role { get { return Reader.Role.ToBulgarian(); } }
    public string ClassName { get { return Reader.ClassName; } }
    public string Email { get { return Reader.Email; } }
    public string State { get { return Reader.Active ? "активен" : "деактивиран"; } }

    /// <summary>Един ред в списъка за избор на читател при заемане.</summary>
    public string Display
    {
        get
        {
            var text = Reader.CardNumber + " · " + Reader.FullName;
            if (Reader.ClassName.Length > 0)
            {
                text += ", " + Reader.ClassName;
            }
            else
            {
                text += ", " + Reader.Role.ToBulgarian();
            }
            if (!Reader.Active)
            {
                text += " (деактивиран)";
            }
            return text;
        }
    }
}

public sealed class LoanRow
{
    public LoanRow(LoanDetails details, DateOnly today)
    {
        Details = details;
        var days = details.Loan.DaysOverdue(today);
        IsOverdue = days > 0;
        Overdue = IsOverdue ? LibraryService.DaysText(days) : "";
    }

    public LoanDetails Details { get; }
    public string InventoryNumber { get { return Details.Copy.InventoryNumber; } }
    public string Title { get { return Details.Book.Title; } }
    public string Reader { get { return Details.Reader.FullName + " (" + Details.Reader.CardNumber + ")"; } }
    public string ClassName { get { return Details.Reader.ClassName; } }
    public string LoanedOn { get { return Details.Loan.LoanedOn.ToString("dd.MM.yyyy"); } }
    public string DueOn { get { return Details.Loan.DueOn.ToString("dd.MM.yyyy"); } }
    public string Overdue { get; }
    public bool IsOverdue { get; }
}
