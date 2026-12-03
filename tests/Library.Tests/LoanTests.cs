using Library.Core.Domain;
using Library.Core.Services;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>
/// Спринт 6: заемане и връщане.
/// Датите са фиксирани, за да не зависят тестовете от днешния ден.
/// 12.11.2026 е четвъртък → срок за ученик 26.11.2026 (четвъртък).
/// </summary>
[TestFixture("memory")]
[TestFixture("file")]
public class LoanTests : ServiceTestBase
{
    private static readonly DateOnly Today = new DateOnly(2026, 11, 12);

    private Book _book = null!;
    private Reader _maria = null!;
    private Reader _ivan = null!;

    public LoanTests(string backend) : base(backend)
    {
    }

    [SetUp]
    public void AddLibraryData()
    {
        _book = AddBook();
        Service.AddCopy(_book.Id, "INV-0001", "Б-3");
        Service.AddCopy(_book.Id, "INV-0002", "Б-3");
        Service.AddCopy(_book.Id, "INV-0003", "Б-3");
        Service.AddCopy(_book.Id, "INV-0004", "Б-3");
        _maria = AddStudent("Мария Иванова", "8А");
        _ivan = AddStudent("Иван Петров", "7Б");
    }

    private LoanRefusedException Refused(Action action, RefusalCode expected)
    {
        var error = Assert.Throws<LoanRefusedException>(() => action())!;
        Assert.That(error.Code, Is.EqualTo(expected), error.Message);
        return error;
    }

    // ============================================================ Успешно заемане

    [Test]
    public void FreeCopy_IsLentSuccessfully()
    {
        var loan = Service.LendCopy(_maria.Id, "INV-0001", Today);

        Assert.That(loan.Id, Is.GreaterThan(0));
        Assert.That(loan.ReaderId, Is.EqualTo(_maria.Id));
        Assert.That(loan.InventoryNumber, Is.EqualTo("INV-0001"));
        Assert.That(loan.LoanedOn, Is.EqualTo(Today));
        Assert.That(loan.IsActive, Is.True);
    }

    [Test]
    public void Lending_MarksCopyAsLoaned()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Loaned));
        Assert.That(Service.AvailableCopies(_book.Id), Is.EqualTo(3));
    }

    [Test]
    public void Student_Gets14Days()
    {
        var loan = Service.LendCopy(_maria.Id, "INV-0001", Today);

        Assert.That(loan.DueOn, Is.EqualTo(new DateOnly(2026, 11, 26)));
    }

    [Test]
    public void Teacher_Gets30Days()
    {
        var teacher = Service.RegisterReader("Елена Стоянова", ReaderRole.Teacher);

        var loan = Service.LendCopy(teacher.Id, "INV-0001", new DateOnly(2026, 11, 10));

        Assert.That(loan.DueOn, Is.EqualTo(new DateOnly(2026, 12, 10)));
    }

    [TestCase(2026, 11, 14, 2026, 11, 30)] // събота + 14 = събота → понеделник
    [TestCase(2026, 11, 15, 2026, 11, 30)] // неделя + 14 = неделя → понеделник
    [TestCase(2026, 11, 16, 2026, 11, 30)] // понеделник + 14 = понеделник
    public void DueDate_OnWeekend_MovesToMonday(int y, int m, int d, int ey, int em, int ed)
    {
        var loan = Service.LendCopy(_maria.Id, "INV-0001", new DateOnly(y, m, d));

        Assert.That(loan.DueOn, Is.EqualTo(new DateOnly(ey, em, ed)));
        Assert.That(loan.DueOn.DayOfWeek, Is.EqualTo(DayOfWeek.Monday));
    }

    [Test]
    public void InventoryNumber_IsAcceptedInLowercase()
    {
        var loan = Service.LendCopy(_maria.Id, " inv-0001 ", Today);

        Assert.That(loan.InventoryNumber, Is.EqualTo("INV-0001"));
    }

    [Test]
    public void CheckLoan_ShowsDueDateWithoutSaving()
    {
        var preview = Service.CheckLoan(_maria.Id, "INV-0001", Today);

        Assert.That(preview.Book.Title, Is.EqualTo("Под игото"));
        Assert.That(preview.DueOn, Is.EqualTo(new DateOnly(2026, 11, 26)));
        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Available));
        Assert.That(Service.ActiveLoans(), Is.Empty);
    }

    [Test]
    public void Student_CanBorrowUpToThreeBooks()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        Service.LendCopy(_maria.Id, "INV-0002", Today);
        Service.LendCopy(_maria.Id, "INV-0003", Today);

        Assert.That(Service.LoansOfReader(_maria.Id), Has.Count.EqualTo(3));
    }

    // ===================================== Един екземпляр не се заема два пъти

    [Test]
    public void SameCopy_CannotBeLentTwice_ToAnotherReader()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        var error = Refused(() => Service.LendCopy(_ivan.Id, "INV-0001", Today), RefusalCode.CopyNotAvailable);

        Assert.That(error.Message, Does.Contain("Мария Иванова"));
        Assert.That(error.Message, Does.Contain("26.11.2026"));
        Assert.That(Service.ActiveLoans(), Has.Count.EqualTo(1));
        Assert.That(Service.LoansOfReader(_ivan.Id), Is.Empty);
    }

    [Test]
    public void SameCopy_CannotBeLentTwice_ToTheSameReader()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        Refused(() => Service.LendCopy(_maria.Id, "inv-0001", Today), RefusalCode.CopyNotAvailable);

        Assert.That(Service.LoansOfReader(_maria.Id), Has.Count.EqualTo(1));
    }

    [Test]
    public void Repository_ItselfRefusesSecondActiveLoanOfCopy()
    {
        // Втора защита: дори услугата да бъде заобиколена, хранилището отказва.
        var loans = new Library.Core.Repositories.InMemoryLoanRepository();
        loans.Add(new Loan(0, "INV-0001", 1, Today, Today.AddDays(14)));

        Assert.Throws<DuplicateException>(() => loans.Add(new Loan(0, "INV-0001", 2, Today, Today.AddDays(14))));
    }

    // ============================================================ Отказано заемане

    [Test]
    public void InactiveReader_IsRefused() // BR-05
    {
        Service.SetReaderActive(_maria.Id, false);

        Refused(() => Service.LendCopy(_maria.Id, "INV-0001", Today), RefusalCode.ReaderInactive);
    }

    [Test]
    public void ReaderWithOverdueBook_IsRefused() // BR-03
    {
        Service.LendCopy(_maria.Id, "INV-0001", new DateOnly(2026, 10, 1)); // срок 15.10.2026

        var error = Refused(() => Service.LendCopy(_maria.Id, "INV-0002", Today), RefusalCode.HasOverdue);

        Assert.That(error.Message, Does.Contain("Под игото"));
        Assert.That(error.Message, Does.Contain("INV-0001"));
        Assert.That(error.Message, Does.Contain("28 дни"));
    }

    [Test]
    public void BookDueToday_IsNotOverdueYet()
    {
        Service.LendCopy(_maria.Id, "INV-0001", new DateOnly(2026, 10, 29)); // срок 12.11.2026

        Assert.DoesNotThrow(() => Service.LendCopy(_maria.Id, "INV-0002", Today));
    }

    [Test]
    public void FourthBook_ForStudent_IsRefused() // BR-01
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        Service.LendCopy(_maria.Id, "INV-0002", Today);
        Service.LendCopy(_maria.Id, "INV-0003", Today);

        var error = Refused(() => Service.LendCopy(_maria.Id, "INV-0004", Today), RefusalCode.LimitReached);

        Assert.That(error.Message, Does.Contain("3 от 3"));
        Assert.That(Service.GetCopy("INV-0004").Status, Is.EqualTo(CopyStatus.Available));
    }

    [Test]
    public void Teacher_CanBorrowMoreThanThree()
    {
        var teacher = Service.RegisterReader("Елена Стоянова", ReaderRole.Teacher);

        for (var i = 1; i <= 4; i++)
        {
            Service.LendCopy(teacher.Id, "INV-000" + i, Today);
        }

        Assert.That(Service.LoansOfReader(teacher.Id), Has.Count.EqualTo(4));
    }

    [Test]
    public void ReferenceOnlyCopy_IsRefused() // BR-06
    {
        Service.UpdateCopy("INV-0001", "Ч-1", true);

        Refused(() => Service.LendCopy(_maria.Id, "INV-0001", Today), RefusalCode.ReferenceOnly);
    }

    [Test]
    public void WrittenOffCopy_IsRefused()
    {
        Service.WriteOffCopy("INV-0001");

        var error = Refused(() => Service.LendCopy(_maria.Id, "INV-0001", Today), RefusalCode.CopyNotAvailable);

        Assert.That(error.Message, Does.Contain("отписано"));
    }

    [Test]
    public void MissingCopy_IsRefused()
    {
        Refused(() => Service.LendCopy(_maria.Id, "INV-9999", Today), RefusalCode.CopyNotFound);
    }

    [Test]
    public void MissingReader_IsRefused()
    {
        Refused(() => Service.LendCopy(99, "INV-0001", Today), RefusalCode.ReaderNotFound);
    }

    [TestCase("")]
    [TestCase("123")]
    [TestCase("INV-1")]
    public void BadInventoryNumber_IsRejected(string number)
    {
        Assert.Throws<ValidationException>(() => Service.LendCopy(_maria.Id, number, Today));
    }

    [Test]
    public void RefusedLoan_ChangesNothing()
    {
        Service.UpdateCopy("INV-0001", "Ч-1", true);

        Assert.Throws<LoanRefusedException>(() => Service.LendCopy(_maria.Id, "INV-0001", Today));

        Assert.That(Service.ActiveLoans(), Is.Empty);
        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Available));
    }

    [Test]
    public void ReaderIsChecked_BeforeTheCopy()
    {
        // Неактивен читател + несъществуващ екземпляр → съобщението е за читателя (UC-01, стъпка 4).
        Service.SetReaderActive(_maria.Id, false);

        Refused(() => Service.LendCopy(_maria.Id, "INV-9999", Today), RefusalCode.ReaderInactive);
    }

    // ============================================================ Състояние на читател

    [Test]
    public void ReaderStatus_ShowsLoansAndPermission()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        var status = Service.GetReaderStatus(_maria.Id, Today);

        Assert.That(status.CanBorrow, Is.True);
        Assert.That(status.ActiveLoans, Has.Count.EqualTo(1));
        Assert.That(status.MaxLoans, Is.EqualTo(3));
        Assert.That(status.OverdueLoans, Is.Empty);
    }

    [Test]
    public void ReaderStatus_ExplainsRefusal_WithoutThrowing()
    {
        Service.LendCopy(_maria.Id, "INV-0001", new DateOnly(2026, 10, 1));

        var status = Service.GetReaderStatus(_maria.Id, Today);

        Assert.That(status.CanBorrow, Is.False);
        Assert.That(status.Refusal!.Code, Is.EqualTo(RefusalCode.HasOverdue));
        Assert.That(status.OverdueLoans.Single().Copy.InventoryNumber, Is.EqualTo("INV-0001"));
    }

    // ================================================================== Връщане

    [Test]
    public void Return_ClosesLoanAndMakesCopyAvailable()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        var returnDay = new DateOnly(2026, 11, 20);

        var closed = Service.ReturnCopy("INV-0001", returnDay);

        Assert.That(closed.IsActive, Is.False);
        Assert.That(closed.ReturnedOn, Is.EqualTo(returnDay));
        Assert.That(closed.DaysLate, Is.EqualTo(0));
        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Available));
        Assert.That(Service.LoansOfReader(_maria.Id), Is.Empty);
        Assert.That(Service.AvailableCopies(_book.Id), Is.EqualTo(4));
    }

    [Test]
    public void ReturnedCopy_CanBeLentAgain()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        Service.ReturnCopy("INV-0001", Today);

        var second = Service.LendCopy(_ivan.Id, "INV-0001", Today);

        Assert.That(second.ReaderId, Is.EqualTo(_ivan.Id));
        Assert.That(Service.ActiveLoans().Single().Reader.FullName, Is.EqualTo("Иван Петров"));
    }

    [Test]
    public void FindActiveLoan_ShowsWhoHasTheCopy()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        var details = Service.FindActiveLoan("inv-0001");

        Assert.That(details.Reader.FullName, Is.EqualTo("Мария Иванова"));
        Assert.That(details.Book.Title, Is.EqualTo("Под игото"));
        Assert.That(details.Loan.DueOn, Is.EqualTo(new DateOnly(2026, 11, 26)));
    }

    [Test]
    public void LateReturn_ReportsDaysLate()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today); // срок 26.11.2026

        var closed = Service.ReturnCopy("INV-0001", new DateOnly(2026, 12, 1));

        Assert.That(closed.DaysLate, Is.EqualTo(5));
    }

    [Test]
    public void ReturningOverdueBook_AllowsBorrowingAgain() // US-L2, критерий 3
    {
        Service.LendCopy(_maria.Id, "INV-0001", new DateOnly(2026, 10, 1));
        Assert.That(Service.GetReaderStatus(_maria.Id, Today).CanBorrow, Is.False);

        Service.ReturnCopy("INV-0001", Today);

        Assert.That(Service.GetReaderStatus(_maria.Id, Today).CanBorrow, Is.True);
        Assert.DoesNotThrow(() => Service.LendCopy(_maria.Id, "INV-0002", Today));
    }

    [Test]
    public void ReturningOneBook_FreesASlotUnderTheLimit()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        Service.LendCopy(_maria.Id, "INV-0002", Today);
        Service.LendCopy(_maria.Id, "INV-0003", Today);

        Service.ReturnCopy("INV-0002", Today);

        Assert.DoesNotThrow(() => Service.LendCopy(_maria.Id, "INV-0004", Today));
    }

    [Test]
    public void ReturningCopyThatIsNotLoaned_IsRefused() // UC-02, B2
    {
        Refused(() => Service.ReturnCopy("INV-0001", Today), RefusalCode.NotLoaned);

        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Available));
    }

    [Test]
    public void ReturningTwice_IsRefused()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);
        Service.ReturnCopy("INV-0001", Today);

        Refused(() => Service.ReturnCopy("INV-0001", Today), RefusalCode.NotLoaned);
    }

    [Test]
    public void ReturningMissingCopy_IsRefused()
    {
        Refused(() => Service.ReturnCopy("INV-9999", Today), RefusalCode.CopyNotFound);
    }

    [Test]
    public void ReturnDate_BeforeLoanDate_IsRejected()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        Assert.Throws<ValidationException>(() => Service.ReturnCopy("INV-0001", Today.AddDays(-1)));

        Assert.That(Service.FindActiveLoan("INV-0001").Loan.IsActive, Is.True);
        Assert.That(Service.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Loaned));
    }

    [Test]
    public void LoanedCopy_CannotBeWrittenOff()
    {
        Service.LendCopy(_maria.Id, "INV-0001", Today);

        Assert.Throws<ValidationException>(() => Service.WriteOffCopy("INV-0001"));
    }

    // ============================================================ Списъци

    [Test]
    public void ActiveLoans_AreSortedByDueDateAndSearchable()
    {
        var teacher = Service.RegisterReader("Елена Стоянова", ReaderRole.Teacher);
        Service.LendCopy(teacher.Id, "INV-0001", Today);                    // 14.12.2026
        Service.LendCopy(_maria.Id, "INV-0002", Today);                     // 26.11.2026
        Service.LendCopy(_ivan.Id, "INV-0003", new DateOnly(2026, 11, 5));  // 19.11.2026

        Assert.That(Service.ActiveLoans().Select(d => d.Copy.InventoryNumber),
            Is.EqualTo(new[] { "INV-0003", "INV-0002", "INV-0001" }));
        Assert.That(Service.ActiveLoans("7б").Single().Reader.FullName, Is.EqualTo("Иван Петров"));
        Assert.That(Service.ActiveLoans("inv-0002").Single().Reader.FullName, Is.EqualTo("Мария Иванова"));
    }
}
