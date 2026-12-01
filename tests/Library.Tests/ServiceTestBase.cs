using Library.Core;
using Library.Core.Domain;
using Library.Core.Services;
using NUnit.Framework;

namespace Library.Tests;

/// <summary>
/// Обща основа за тестовете на LibraryService.
/// Всеки клас с тестове се изпълнява два пъти – с хранилище в паметта ("memory")
/// и с JSON файл ("file"), за да е сигурно, че двете се държат еднакво.
/// </summary>
public abstract class ServiceTestBase
{
    protected const string ValidIsbn13 = "978-3-16-148410-0";
    protected const string ValidIsbn10 = "0-306-40615-2";

    private readonly string _backend;
    private string? _folder;

    protected LibraryService Service = null!;

    protected ServiceTestBase(string backend)
    {
        _backend = backend;
    }

    [SetUp]
    public void CreateService()
    {
        if (_backend == "file")
        {
            _folder = Path.Combine(Path.GetTempPath(), "library-tests-" + Guid.NewGuid().ToString("N"));
            Service = LibraryFactory.OpenFile(Path.Combine(_folder, "library.json"));
        }
        else
        {
            Service = LibraryFactory.CreateInMemory();
        }
    }

    [TearDown]
    public void DeleteTemporaryFiles()
    {
        if (_folder != null && Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
        _folder = null;
    }

    protected Book AddBook(string title = "Под игото", string author = "Иван Вазов",
        string? isbn = null, int? year = null, string? genre = null)
    {
        return Service.AddBook(title, author, isbn, year, genre);
    }

    protected Reader AddStudent(string name = "Мария Иванова", string className = "8А",
        string? email = null, string? cardNumber = null)
    {
        return Service.RegisterReader(name, ReaderRole.Student, className, email, cardNumber);
    }
}
