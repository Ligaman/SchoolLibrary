using Library.Core;
using Library.Core.Domain;
using Library.Core.Repositories;
using Library.Core.Services;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>Трайно съхранение във файл, модел и свързване на слоевете.</summary>
[TestFixture]
public class StorageAndModelTests
{
    private string _folder = "";
    private string _path = "";

    [SetUp]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "library-tests-" + Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_folder, "library.json");
    }

    [TearDown]
    public void DeleteFolder()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    // --- Файл ---

    [Test]
    public void Data_SurvivesRestart()
    {
        var first = LibraryFactory.OpenFile(_path);
        var book = first.AddBook("Под игото", "Иван Вазов", null, 1894, "роман");
        first.AddCopy(book.Id, "INV-0001", "Б-3", true);
        var reader = first.RegisterReader("Мария Иванова", ReaderRole.Student, "8А", "maria@uchilishte.bg");
        first.SetReaderActive(reader.Id, false);

        var second = LibraryFactory.OpenFile(_path); // „рестарт“ на програмата

        Assert.That(second.SearchBooks().Single().Title, Is.EqualTo("Под игото"));
        Assert.That(second.GetBook(book.Id).Year, Is.EqualTo(1894));
        var copy = second.GetCopy("INV-0001");
        Assert.That(copy.Shelf, Is.EqualTo("Б-3"));
        Assert.That(copy.ReferenceOnly, Is.True);
        var loaded = second.GetReaderByCard("R-0001");
        Assert.That(loaded.ClassName, Is.EqualTo("8А"));
        Assert.That(loaded.Active, Is.False);
    }

    [Test]
    public void AfterRestart_IdsAndCardNumbersContinue()
    {
        var first = LibraryFactory.OpenFile(_path);
        var firstBook = first.AddBook("Под игото", "Иван Вазов");
        first.RegisterReader("Мария Иванова", ReaderRole.Student, "8А");

        var second = LibraryFactory.OpenFile(_path);
        var secondBook = second.AddBook("Чичовци", "Иван Вазов");
        var secondReader = second.RegisterReader("Иван Петров", ReaderRole.Student, "7Б");

        Assert.That(secondBook.Id, Is.GreaterThan(firstBook.Id));
        Assert.That(secondReader.CardNumber, Is.EqualTo("R-0002"));
    }

    [Test]
    public void AfterRestart_DuplicatesAreStillRejected()
    {
        var first = LibraryFactory.OpenFile(_path);
        var book = first.AddBook("Под игото", "Иван Вазов");
        first.AddCopy(book.Id, "INV-0001");

        var second = LibraryFactory.OpenFile(_path);

        Assert.Throws<DuplicateException>(() => second.AddCopy(book.Id, "INV-0001"));
    }

    [Test]
    public void File_IsReadableTextWithCyrillic()
    {
        var service = LibraryFactory.OpenFile(_path);
        service.AddBook("Под игото", "Иван Вазов");

        var text = File.ReadAllText(_path);

        Assert.That(text, Does.Contain("Под игото"));
    }

    [Test]
    public void CorruptedFile_GivesClearError()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_path, "{ това не е валиден файл");

        var error = Assert.Throws<LibraryException>(() => LibraryFactory.OpenFile(_path))!;

        Assert.That(error.Message, Does.Contain("повреден"));
    }

    [Test]
    public void Repository_ItselfRefusesDuplicateInventoryNumber()
    {
        // Втора защита: дори да се заобиколи услугата, хранилището отказва.
        var copies = new InMemoryCopyRepository();
        copies.Add(new BookCopy("INV-0001", 1));

        Assert.Throws<DuplicateException>(() => copies.Add(new BookCopy("INV-0001", 2)));
    }

    // --- Модел ---

    [Test]
    public void NewCopy_IsAvailable_UnlessReferenceOnly()
    {
        Assert.That(new BookCopy("INV-0001", 1).IsAvailable, Is.True);
        Assert.That(new BookCopy("INV-0001", 1, CopyStatus.Available, null, true).IsAvailable, Is.False);
        Assert.That(new BookCopy("INV-0001", 1, CopyStatus.Loaned).IsAvailable, Is.False);
    }

    [Test]
    public void Loan_IsOverdueFromTheDayAfterDueDate() // BR-10
    {
        var loan = new Loan(1, "INV-0112", 1, new DateOnly(2026, 10, 24), new DateOnly(2026, 11, 7));

        Assert.That(loan.IsOverdue(new DateOnly(2026, 11, 7)), Is.False);
        Assert.That(loan.IsOverdue(new DateOnly(2026, 11, 8)), Is.True);
        Assert.That(loan.DaysOverdue(new DateOnly(2026, 11, 12)), Is.EqualTo(5));
        Assert.That(loan.Returned(new DateOnly(2026, 11, 12)).IsOverdue(new DateOnly(2026, 11, 20)), Is.False);
    }

    [Test]
    public void StatusAndRole_HaveBulgarianNames()
    {
        Assert.That(CopyStatus.WrittenOff.ToBulgarian(), Is.EqualTo("отписано"));
        Assert.That(ReaderRole.Student.ToBulgarian(), Is.EqualTo("ученик"));
    }

    // --- Свързване ---

    [Test]
    public void Service_HasDefaultPolicy()
    {
        var service = LibraryFactory.CreateInMemory();

        Assert.That(service.Policy.MaxLoans(ReaderRole.Student), Is.EqualTo(3));
        Assert.That(new LoanPolicy().LoanDays(ReaderRole.Teacher), Is.EqualTo(30));
    }

    [Test]
    public void Loans_SurviveRestart()
    {
        var first = LibraryFactory.OpenFile(_path);
        var book = first.AddBook("Под игото", "Иван Вазов");
        first.AddCopy(book.Id, "INV-0001");
        first.AddCopy(book.Id, "INV-0002");
        var reader = first.RegisterReader("Мария Иванова", ReaderRole.Student, "8А");
        first.LendCopy(reader.Id, "INV-0001", new DateOnly(2026, 11, 12));
        first.LendCopy(reader.Id, "INV-0002", new DateOnly(2026, 11, 12));
        first.ReturnCopy("INV-0002", new DateOnly(2026, 11, 20));

        var second = LibraryFactory.OpenFile(_path); // „рестарт“ на програмата

        var active = second.ActiveLoans().Single();
        Assert.That(active.Copy.InventoryNumber, Is.EqualTo("INV-0001"));
        Assert.That(active.Loan.DueOn, Is.EqualTo(new DateOnly(2026, 11, 26)));
        Assert.That(second.GetCopy("INV-0001").Status, Is.EqualTo(CopyStatus.Loaned));
        Assert.That(second.GetCopy("INV-0002").Status, Is.EqualTo(CopyStatus.Available));
    }

    [Test]
    public void AfterRestart_LoanedCopyStillCannotBeLentAgain()
    {
        var first = LibraryFactory.OpenFile(_path);
        var book = first.AddBook("Под игото", "Иван Вазов");
        first.AddCopy(book.Id, "INV-0001");
        var maria = first.RegisterReader("Мария Иванова", ReaderRole.Student, "8А");
        var ivan = first.RegisterReader("Иван Петров", ReaderRole.Student, "7Б");
        first.LendCopy(maria.Id, "INV-0001", new DateOnly(2026, 11, 12));

        var second = LibraryFactory.OpenFile(_path);

        var error = Assert.Throws<LoanRefusedException>(
            () => second.LendCopy(ivan.Id, "INV-0001", new DateOnly(2026, 11, 13)))!;
        Assert.That(error.Code, Is.EqualTo(RefusalCode.CopyNotAvailable));
    }

    [Test]
    public void Loan_RejectsImpossibleDates()
    {
        var day = new DateOnly(2026, 11, 12);

        Assert.Throws<ValidationException>(() => new Loan(1, "INV-0001", 1, day, day.AddDays(-1)));
        Assert.Throws<ValidationException>(() => new Loan(1, "INV-0001", 1, day, day.AddDays(14), day.AddDays(-1)));
    }

    [Test]
    public void DaysText_UsesCorrectBulgarianForm()
    {
        Assert.That(LibraryService.DaysText(1), Is.EqualTo("1 ден"));
        Assert.That(LibraryService.DaysText(5), Is.EqualTo("5 дни"));
    }
}
