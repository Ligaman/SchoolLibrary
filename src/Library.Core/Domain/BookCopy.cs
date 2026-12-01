namespace Library.Core.Domain;

/// <summary>
/// Един физически екземпляр на книга (FR-06).
/// Инвентарният номер е уникален в цялата библиотека (FR-07) и не се променя –
/// той е идентификаторът на екземпляра.
/// </summary>
public sealed class BookCopy
{
    public string InventoryNumber { get; }
    public int BookId { get; }
    public CopyStatus Status { get; }
    public string Shelf { get; }

    /// <summary>Само за четене в библиотеката (BR-06).</summary>
    public bool ReferenceOnly { get; }

    public BookCopy(string? inventoryNumber, int bookId, CopyStatus status = CopyStatus.Available,
        string? shelf = null, bool referenceOnly = false)
    {
        InventoryNumber = Validate.InventoryNumber(inventoryNumber);
        BookId = bookId;
        Status = status;
        Shelf = Validate.Optional(shelf, Fields.Shelf, "Рафт", 20);
        ReferenceOnly = referenceOnly;
    }

    /// <summary>Може ли екземплярът да бъде зает в момента (BR-04, BR-06).</summary>
    public bool IsAvailable
    {
        get { return Status == CopyStatus.Available && !ReferenceOnly; }
    }

    public BookCopy WithStatus(CopyStatus status)
    {
        return new BookCopy(InventoryNumber, BookId, status, Shelf, ReferenceOnly);
    }

    public BookCopy WithDetails(string? shelf, bool referenceOnly)
    {
        return new BookCopy(InventoryNumber, BookId, Status, shelf, referenceOnly);
    }
}
