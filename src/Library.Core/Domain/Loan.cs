namespace Library.Core.Domain;

/// <summary>
/// Едно заемане на екземпляр от читател (FR-16).
/// Знае дали е активно и просрочено. Дали заемането е позволено, решава LibraryService.
/// Обектът е неизменяем; връщането създава нов обект с попълнена дата на връщане.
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
        if (dueOn < loanedOn)
        {
            throw new ValidationException("DueOn", "Срокът за връщане не може да е преди датата на заемане.");
        }
        if (returnedOn != null && returnedOn.Value < loanedOn)
        {
            throw new ValidationException("ReturnedOn",
                $"Датата на връщане не може да е преди датата на заемане ({loanedOn:dd.MM.yyyy}).");
        }

        Id = id;
        InventoryNumber = Validate.InventoryNumber(inventoryNumber);
        ReaderId = readerId;
        LoanedOn = loanedOn;
        DueOn = dueOn;
        ReturnedOn = returnedOn;
        Extended = extended;
    }

    /// <summary>Книгата още не е върната.</summary>
    public bool IsActive
    {
        get { return ReturnedOn == null; }
    }

    /// <summary>Просрочено е от деня след срока, ако не е върнато (BR-10).</summary>
    public bool IsOverdue(DateOnly today)
    {
        return IsActive && today > DueOn;
    }

    /// <summary>С колко дни е просрочено към днес (0, ако не е).</summary>
    public int DaysOverdue(DateOnly today)
    {
        return IsOverdue(today) ? today.DayNumber - DueOn.DayNumber : 0;
    }

    /// <summary>С колко дни след срока е върната книгата (0, ако е навреме или още не е върната).</summary>
    public int DaysLate
    {
        get
        {
            if (ReturnedOn == null || ReturnedOn.Value <= DueOn)
            {
                return 0;
            }
            return ReturnedOn.Value.DayNumber - DueOn.DayNumber;
        }
    }

    public Loan WithId(int id)
    {
        return new Loan(id, InventoryNumber, ReaderId, LoanedOn, DueOn, ReturnedOn, Extended);
    }

    /// <summary>Приключва заемането с дата на връщане (BR-08).</summary>
    public Loan Returned(DateOnly on)
    {
        return new Loan(Id, InventoryNumber, ReaderId, LoanedOn, DueOn, on, Extended);
    }
}
