namespace Library.Core.Domain;

/// <summary>
/// Едно заемане на екземпляр от читател (FR-16).
/// Знае дали е активно и просрочено. Дали заемането е позволено, решава LibraryService.
/// </summary>
public sealed class Loan
{
    public int Id { get; }
    public string InventoryNumber { get; }
    public int ReaderId { get; }
    public DateOnly LoanedOn { get; }
    public DateOnly DueOn { get; }
    public DateOnly? ReturnedOn { get; }
    public bool Extended { get; }

    public Loan(int id, string inventoryNumber, int readerId, DateOnly loanedOn, DateOnly dueOn,
        DateOnly? returnedOn = null, bool extended = false)
    {
        Id = id;
        InventoryNumber = Validate.InventoryNumber(inventoryNumber);
        ReaderId = readerId;
        LoanedOn = loanedOn;
        DueOn = dueOn;
        ReturnedOn = returnedOn;
        Extended = extended;
    }

    public bool IsActive
    {
        get { return ReturnedOn == null; }
    }

    /// <summary>Просрочено е от деня след срока, ако не е върнато (BR-10).</summary>
    public bool IsOverdue(DateOnly today)
    {
        return IsActive && today > DueOn;
    }

    public int DaysOverdue(DateOnly today)
    {
        return IsOverdue(today) ? today.DayNumber - DueOn.DayNumber : 0;
    }

    public Loan WithId(int id)
    {
        return new Loan(id, InventoryNumber, ReaderId, LoanedOn, DueOn, ReturnedOn, Extended);
    }

    public Loan Returned(DateOnly on)
    {
        return new Loan(Id, InventoryNumber, ReaderId, LoanedOn, DueOn, on, Extended);
    }
}
