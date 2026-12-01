using Library.Core.Domain;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>Правилата за валидност на отделните полета.</summary>
[TestFixture]
public class ValidateTests
{
    // --- Текст ---

    [Test]
    public void Title_IsTrimmedAndSpacesAreCollapsed()
    {
        Assert.That(Validate.Title("  Под   игото "), Is.EqualTo("Под игото"));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void EmptyTitleAndAuthor_AreRejected(string? value)
    {
        Assert.Throws<ValidationException>(() => Validate.Title(value));
        Assert.Throws<ValidationException>(() => Validate.Author(value));
    }

    [Test]
    public void TooLongTitle_IsRejected()
    {
        Assert.Throws<ValidationException>(() => Validate.Title(new string('а', 201)));
    }

    [Test]
    public void Error_CarriesFieldAndMessage()
    {
        var error = Assert.Throws<ValidationException>(() => Validate.Title(""))!;
        Assert.That(error.Field, Is.EqualTo(Fields.Title));
        Assert.That(error.Message, Is.EqualTo("Заглавието е задължително."));
    }

    // --- Година ---

    [Test]
    public void EmptyYear_IsAllowed()
    {
        Assert.That(Validate.ParseYear(""), Is.Null);
        Assert.That(Validate.ParseYear(null), Is.Null);
        Assert.That(Validate.Year(null), Is.Null);
    }

    [Test]
    public void YearAsText_IsConverted()
    {
        Assert.That(Validate.ParseYear(" 1894 "), Is.EqualTo(1894));
    }

    [TestCase("абв")]
    [TestCase("18.5")]
    [TestCase("-5")]
    [TestCase("1200")]
    [TestCase("3024")]
    public void BadYears_AreRejected(string text)
    {
        var error = Assert.Throws<ValidationException>(() => Validate.ParseYear(text))!;
        Assert.That(error.Field, Is.EqualTo(Fields.Year));
    }

    [Test]
    public void CurrentYear_IsAllowed_NextYearIsNot()
    {
        var thisYear = DateTime.Today.Year;
        Assert.That(Validate.Year(thisYear), Is.EqualTo(thisYear));
        Assert.Throws<ValidationException>(() => Validate.Year(thisYear + 1));
    }

    // --- ISBN ---

    [TestCase("978-3-16-148410-0", "9783161484100")]
    [TestCase("0-306-40615-2", "0306406152")]
    [TestCase("0-8044-2957-x", "080442957X")]
    [TestCase("", "")]
    public void ValidIsbn_IsNormalized(string input, string expected)
    {
        Assert.That(Validate.Isbn(input), Is.EqualTo(expected));
    }

    [TestCase("12345")]
    [TestCase("978-3-16-148410-1")]
    [TestCase("0-306-40615-3")]
    [TestCase("abcdefghij")]
    public void BadIsbn_IsRejected(string input)
    {
        Assert.Throws<ValidationException>(() => Validate.Isbn(input));
    }

    // --- Идентификатори ---

    [Test]
    public void InventoryNumber_IsUppercased()
    {
        Assert.That(Validate.InventoryNumber(" inv-0457 "), Is.EqualTo("INV-0457"));
    }

    [TestCase("")]
    [TestCase("457")]
    [TestCase("INV-12")]
    [TestCase("INV-ABCD")]
    [TestCase("ИНВ-0001")]
    [TestCase("INV-1234567")]
    public void BadInventoryNumbers_AreRejected(string input)
    {
        Assert.Throws<ValidationException>(() => Validate.InventoryNumber(input));
    }

    [Test]
    public void CardNumber_FormatIsChecked()
    {
        Assert.That(Validate.CardNumber("r-0001"), Is.EqualTo("R-0001"));
        Assert.That(Validate.CardNumber(""), Is.EqualTo(""));
        Assert.Throws<ValidationException>(() => Validate.CardNumber("0001"));
    }

    // --- Полета на читател ---

    [TestCase("8а", "8А")]
    [TestCase("12 б", "12Б")]
    [TestCase("1Г", "1Г")]
    public void ClassName_IsNormalized(string input, string expected)
    {
        Assert.That(Validate.ClassName(input), Is.EqualTo(expected));
    }

    [TestCase("13А")]
    [TestCase("0А")]
    [TestCase("8")]
    [TestCase("А8")]
    [TestCase("8АБ")]
    [TestCase("8A")] // латинско A
    public void BadClassNames_AreRejected(string input)
    {
        Assert.Throws<ValidationException>(() => Validate.ClassName(input));
    }

    [Test]
    public void FullName_IsCleaned()
    {
        Assert.That(Validate.FullName(" Анна-Мария  Петрова "), Is.EqualTo("Анна-Мария Петрова"));
    }

    [TestCase("")]
    [TestCase("Мария")]
    [TestCase("Мария 123")]
    [TestCase("Иван@ Петров")]
    public void BadFullNames_AreRejected(string input)
    {
        Assert.Throws<ValidationException>(() => Validate.FullName(input));
    }

    [Test]
    public void Email_IsLowercased()
    {
        Assert.That(Validate.Email("Maria@Uchilishte.BG"), Is.EqualTo("maria@uchilishte.bg"));
        Assert.That(Validate.Email(""), Is.EqualTo(""));
    }

    [TestCase("maria")]
    [TestCase("maria@")]
    [TestCase("@x.bg")]
    [TestCase("a b@x.bg")]
    [TestCase("maria@uchilishte")]
    public void BadEmails_AreRejected(string input)
    {
        Assert.Throws<ValidationException>(() => Validate.Email(input));
    }
}
