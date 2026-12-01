using Library.Core.Repositories;
using Library.Core.Services;

namespace Library.Core;

/// <summary>Сглобява услугата с избраното хранилище.</summary>
public static class LibraryFactory
{
    /// <summary>Данните са само в паметта – за тестове.</summary>
    public static LibraryService CreateInMemory()
    {
        return new LibraryService(
            new InMemoryBookRepository(),
            new InMemoryCopyRepository(),
            new InMemoryReaderRepository(),
            new InMemoryLoanRepository());
    }

    /// <summary>Данните се пазят в JSON файл и остават след затваряне на програмата.</summary>
    public static LibraryService OpenFile(string path)
    {
        var store = new JsonLibraryStore(path);
        return new LibraryService(store.Books, store.Copies, store.Readers, store.Loans);
    }
}
