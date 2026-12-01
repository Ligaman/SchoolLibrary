using Library.Core.Domain;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>Модул „Книги“: екземплярите и уникалният инвентарен номер.</summary>
[TestFixture("memory")]
[TestFixture("file")]
public class CopyTests : ServiceTestBase
{
    public CopyTests(string backend) : base(backend)
    {
    }

    [Test]
    public void AddCopy_IsAvailableAndNumberIsNormalized()
    {
        var book = AddBook();

        var copy = Service.AddCopy(book.Id, "inv-0001", "Б-3");

        Assert.That(copy.InventoryNumber, Is.EqualTo("INV-0001"));
        Assert.That(copy.Status, Is.EqualTo(CopyStatus.Available));
        Assert.That(Service.GetCopy("Inv-0001").Shelf, Is.EqualTo("Б-3"));
    }

    [Test]
    public void DuplicateInventoryNumber_IsRejectedAcrossBooks() // FR-07
    {
        var first = AddBook();
        var second = AddBook("Чичовци");
        Service.AddCopy(first.Id, "INV-0001");

        var error = Assert.Throws<DuplicateException>(() => Service.AddCopy(second.Id, "inv-0001"))!;

        Assert.That(error.Field, Is.EqualTo(Fields.InventoryNumber));
        Assert.That(error.Message, Does.Contain("Под игото"));
        Assert.That(Service.CopiesOfBook(second.Id), Is.Empty);
    }

    [TestCase("")]
    [TestCase("1")]
    [TestCase("INV-1")]
    [TestCase("ABC-0001")]
    public void InvalidInventoryNumber_IsRejected(string number)
    {
        var book = AddBook();

        Assert.Throws<ValidationException>(() => Service.AddCopy(book.Id, number));

        Assert.That(Service.CopiesOfBook(book.Id), Is.Empty);
    }

    [Test]
    public void Copy_NeedsExistingBook()
    {
        Assert.Throws<NotFoundException>(() => Service.AddCopy(99, "INV-0001"));
    }

    [Test]
    public void GetMissingCopy_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => Service.GetCopy("INV-9999"));
    }

    [Test]
    public void Copies_AreListedInOrderAndCounted()
    {
        var book = AddBook();
        Service.AddCopy(book.Id, "INV-0003");
        Service.AddCopy(book.Id, "INV-0001");
        Service.AddCopy(book.Id, "INV-0002");

        Assert.That(Service.CopiesOfBook(book.Id).Select(c => c.InventoryNumber),
            Is.EqualTo(new[] { "INV-0001", "INV-0002", "INV-0003" }));
        Assert.That(Service.AvailableCopies(book.Id), Is.EqualTo(3));
        Assert.That(Service.TotalCopies(book.Id), Is.EqualTo(3));
    }

    [Test]
    public void UpdateCopy_ChangesShelfAndReferenceOnly()
    {
        var book = AddBook();
        Service.AddCopy(book.Id, "INV-0001");

        Service.UpdateCopy("INV-0001", "Ч-1", true);

        var copy = Service.GetCopy("INV-0001");
        Assert.That(copy.Shelf, Is.EqualTo("Ч-1"));
        Assert.That(copy.ReferenceOnly, Is.True);
        Assert.That(Service.AvailableCopies(book.Id), Is.EqualTo(0)); // BR-06
        Assert.That(Service.TotalCopies(book.Id), Is.EqualTo(1));
    }

    [Test]
    public void UpdateCopy_WithTooLongShelf_KeepsOldValues()
    {
        var book = AddBook();
        Service.AddCopy(book.Id, "INV-0001", "Б-3");

        Assert.Throws<ValidationException>(() => Service.UpdateCopy("INV-0001", new string('x', 21), false));

        Assert.That(Service.GetCopy("INV-0001").Shelf, Is.EqualTo("Б-3"));
    }

    [Test]
    public void WrittenOffCopy_IsKeptButNotCounted() // FR-09
    {
        var book = AddBook();
        Service.AddCopy(book.Id, "INV-0001");
        Service.AddCopy(book.Id, "INV-0002");

        Service.WriteOffCopy("INV-0002");

        Assert.That(Service.GetCopy("INV-0002").Status, Is.EqualTo(CopyStatus.WrittenOff));
        Assert.That(Service.AvailableCopies(book.Id), Is.EqualTo(1));
        Assert.That(Service.TotalCopies(book.Id), Is.EqualTo(1));
        Assert.That(Service.CopiesOfBook(book.Id), Has.Count.EqualTo(2));
    }

    [Test]
    public void WrittenOffNumber_CannotBeReused()
    {
        var book = AddBook();
        Service.AddCopy(book.Id, "INV-0001");
        Service.WriteOffCopy("INV-0001");

        Assert.Throws<DuplicateException>(() => Service.AddCopy(book.Id, "INV-0001"));
    }
}
