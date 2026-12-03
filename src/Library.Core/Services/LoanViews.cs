using Library.Core.Domain;

namespace Library.Core.Services;

// Готови „изгледи“ за интерфейса: заемането заедно с книгата, екземпляра и читателя,
// за да не се налага прозорецът сам да събира данните от няколко хранилища.

/// <summary>Едно заемане с всичко, което трябва да се покаже за него.</summary>
public sealed class LoanDetails
{
    public LoanDetails(Loan loan, BookCopy copy, Book book, Reader reader)
    {
        Loan = loan;
        Copy = copy;
        Book = book;
        Reader = reader;
    }

    public Loan Loan { get; }
    public BookCopy Copy { get; }
    public Book Book { get; }
    public Reader Reader { get; }
}

/// <summary>
/// Резултат от проверка преди заемане: всичко е наред и това е срокът.
/// Нищо не е записано – записът става с LendCopy.
/// </summary>
public sealed class LoanPreview
{
    public LoanPreview(Reader reader, BookCopy copy, Book book, DateOnly dueOn)
    {
        Reader = reader;
        Copy = copy;
        Book = book;
        DueOn = dueOn;
    }

    public Reader Reader { get; }
    public BookCopy Copy { get; }
    public Book Book { get; }
    public DateOnly DueOn { get; }
}

/// <summary>Може ли читателят да заема изобщо, без значение коя книга (BR-01, BR-03, BR-05).</summary>
public sealed class ReaderLoanStatus
{
    public ReaderLoanStatus(Reader reader, IReadOnlyList<LoanDetails> activeLoans, int maxLoans,
        IReadOnlyList<LoanDetails> overdueLoans, LoanRefusedException? refusal)
    {
        Reader = reader;
        ActiveLoans = activeLoans;
        MaxLoans = maxLoans;
        OverdueLoans = overdueLoans;
        Refusal = refusal;
    }

    public Reader Reader { get; }
    public IReadOnlyList<LoanDetails> ActiveLoans { get; }
    public int MaxLoans { get; }
    public IReadOnlyList<LoanDetails> OverdueLoans { get; }

    /// <summary>Причината, поради която не може да заема, или null.</summary>
    public LoanRefusedException? Refusal { get; }

    public bool CanBorrow
    {
        get { return Refusal == null; }
    }
}
