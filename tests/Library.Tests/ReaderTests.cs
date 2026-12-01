using Library.Core.Domain;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>Модул „Читатели“.</summary>
[TestFixture("memory")]
[TestFixture("file")]
public class ReaderTests : ServiceTestBase
{
    public ReaderTests(string backend) : base(backend)
    {
    }

    // --- Регистриране и преглед ---

    [Test]
    public void RegisterStudent_GetsCardNumberAndCleanData()
    {
        var reader = AddStudent(" Мария  Иванова ", "8а", "Maria@Uchilishte.bg");

        Assert.That(reader.CardNumber, Is.EqualTo("R-0001"));
        Assert.That(reader.FullName, Is.EqualTo("Мария Иванова"));
        Assert.That(reader.ClassName, Is.EqualTo("8А"));
        Assert.That(reader.Email, Is.EqualTo("maria@uchilishte.bg"));
        Assert.That(reader.Active, Is.True);
    }

    [Test]
    public void CardNumbers_AreIssuedInSequence()
    {
        var first = AddStudent("Мария Иванова");
        var second = AddStudent("Иван Петров");
        var third = AddStudent("Ния Димова");

        Assert.That(new[] { first.CardNumber, second.CardNumber, third.CardNumber },
            Is.EqualTo(new[] { "R-0001", "R-0002", "R-0003" }));
    }

    [Test]
    public void AutoNumber_SkipsNumbersAlreadyTaken()
    {
        AddStudent(cardNumber: "R-0002");

        Assert.That(AddStudent("Иван Петров").CardNumber, Is.EqualTo("R-0003"));
        Assert.That(AddStudent("Ния Димова").CardNumber, Is.EqualTo("R-0004"));
    }

    [Test]
    public void Teacher_HasNoClass()
    {
        var teacher = Service.RegisterReader("Елена Стоянова", ReaderRole.Teacher, "8А");

        Assert.That(teacher.ClassName, Is.EqualTo(""));
    }

    [Test]
    public void GetReader_ByIdAndByCard()
    {
        var reader = AddStudent();

        Assert.That(Service.GetReader(reader.Id).FullName, Is.EqualTo("Мария Иванова"));
        Assert.That(Service.GetReaderByCard("r-0001").Id, Is.EqualTo(reader.Id));
    }

    [Test]
    public void MissingReader_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => Service.GetReader(99));
        Assert.Throws<NotFoundException>(() => Service.GetReaderByCard("R-0099"));
    }

    // --- Валидация и дублиране ---

    [TestCase("", "8А", "")]
    [TestCase("Мария", "8А", "")]
    [TestCase("Мария Иванова", "", "")]
    [TestCase("Мария Иванова", "13Я", "")]
    [TestCase("Мария Иванова", "8А", "maria@")]
    public void InvalidStudent_IsRejectedAndNotSaved(string name, string className, string email)
    {
        Assert.Throws<ValidationException>(
            () => Service.RegisterReader(name, ReaderRole.Student, className, email));

        Assert.That(Service.SearchReaders(), Is.Empty);
    }

    [Test]
    public void UnknownRole_IsRejected()
    {
        var error = Assert.Throws<ValidationException>(
            () => Service.RegisterReader("Мария Иванова", (ReaderRole)99, "8А"))!;

        Assert.That(error.Field, Is.EqualTo(Fields.Role));
    }

    [Test]
    public void DuplicateCardNumber_IsRejected()
    {
        AddStudent(cardNumber: "R-0007");

        var error = Assert.Throws<DuplicateException>(() => AddStudent("Иван Петров", cardNumber: "r-0007"))!;

        Assert.That(error.Field, Is.EqualTo(Fields.CardNumber));
        Assert.That(Service.SearchReaders(), Has.Count.EqualTo(1));
    }

    [Test]
    public void DuplicateEmail_IsRejected_IgnoringCase()
    {
        AddStudent(email: "maria@uchilishte.bg");

        var error = Assert.Throws<DuplicateException>(
            () => AddStudent("Иван Петров", email: "MARIA@uchilishte.bg"))!;

        Assert.That(error.Field, Is.EqualTo(Fields.Email));
        Assert.That(error.Message, Does.Contain("Мария Иванова"));
    }

    [Test]
    public void SameName_IsAllowedWithDifferentCardNumbers()
    {
        var first = AddStudent("Мария Иванова", "8А");
        var second = AddStudent("Мария Иванова", "10В");

        Assert.That(second.CardNumber, Is.Not.EqualTo(first.CardNumber));
    }

    // --- Редактиране ---

    [Test]
    public void UpdateReader_SavesNewValuesAndKeepsCardNumber()
    {
        var reader = AddStudent(email: "maria@uchilishte.bg");

        Service.UpdateReader(reader.Id, "Мария Иванова", ReaderRole.Student, "9а", "maria@uchilishte.bg");

        var saved = Service.GetReader(reader.Id);
        Assert.That(saved.ClassName, Is.EqualTo("9А"));
        Assert.That(saved.Email, Is.EqualTo("maria@uchilishte.bg"));
        Assert.That(saved.CardNumber, Is.EqualTo("R-0001"));
    }

    [Test]
    public void UpdateWithInvalidData_KeepsOldValues()
    {
        var reader = AddStudent();

        Assert.Throws<ValidationException>(
            () => Service.UpdateReader(reader.Id, "Мария Иванова", ReaderRole.Student, "", null));
        Assert.Throws<ValidationException>(
            () => Service.UpdateReader(reader.Id, "Мария", ReaderRole.Student, "8А", null));

        var saved = Service.GetReader(reader.Id);
        Assert.That(saved.FullName, Is.EqualTo("Мария Иванова"));
        Assert.That(saved.ClassName, Is.EqualTo("8А"));
    }

    [Test]
    public void Update_CannotTakeAnotherReadersEmail_ButCanKeepOwn()
    {
        AddStudent(email: "maria@uchilishte.bg");
        var other = AddStudent("Иван Петров", "7Б", "ivan@uchilishte.bg");

        Assert.Throws<DuplicateException>(
            () => Service.UpdateReader(other.Id, "Иван Петров", ReaderRole.Student, "7Б", "maria@uchilishte.bg"));

        Service.UpdateReader(other.Id, "Иван Петров", ReaderRole.Student, "8Б", "ivan@uchilishte.bg");
        Assert.That(Service.GetReader(other.Id).ClassName, Is.EqualTo("8Б"));
    }

    [Test]
    public void ChangingRoleToTeacher_ClearsClass()
    {
        var reader = AddStudent();

        Service.UpdateReader(reader.Id, "Мария Иванова", ReaderRole.Teacher, "8А", null);

        Assert.That(Service.GetReader(reader.Id).ClassName, Is.EqualTo(""));
    }

    [Test]
    public void DeactivateAndActivateReader() // FR-11
    {
        var reader = AddStudent();

        Service.SetReaderActive(reader.Id, false);
        Assert.That(Service.GetReader(reader.Id).Active, Is.False);
        Assert.That(Service.SearchReaders(), Has.Count.EqualTo(1)); // не се изтрива

        Service.SetReaderActive(reader.Id, true);
        Assert.That(Service.GetReader(reader.Id).Active, Is.True);
    }

    [Test]
    public void EditingDeactivatedReader_KeepsHimDeactivated()
    {
        var reader = AddStudent();
        Service.SetReaderActive(reader.Id, false);

        Service.UpdateReader(reader.Id, "Мария Иванова", ReaderRole.Student, "9А", null);

        Assert.That(Service.GetReader(reader.Id).Active, Is.False);
    }

    // --- Търсене ---

    [Test]
    public void Search_ByNameClassAndCardNumber()
    {
        AddStudent("Мария Иванова", "8А");
        AddStudent("Иван Петров", "7Б");
        Service.RegisterReader("Елена Стоянова", ReaderRole.Teacher);

        Assert.That(Service.SearchReaders("мари").Select(r => r.FullName), Is.EqualTo(new[] { "Мария Иванова" }));
        Assert.That(Service.SearchReaders("7б").Select(r => r.FullName), Is.EqualTo(new[] { "Иван Петров" }));
        Assert.That(Service.SearchReaders("R-0003").Select(r => r.FullName), Is.EqualTo(new[] { "Елена Стоянова" }));
        Assert.That(Service.SearchReaders().Select(r => r.FullName),
            Is.EqualTo(new[] { "Елена Стоянова", "Иван Петров", "Мария Иванова" }));
    }
}
