using System.Windows;
using System.Windows.Controls;
using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

/// <summary>Добавяне или редактиране на екземпляр на избраната книга.</summary>
public partial class CopyDialog : Window
{
    private readonly LibraryService _service;
    private readonly Book _book;
    private readonly BookCopy? _copy;

    public BookCopy? Result { get; private set; }

    public CopyDialog(LibraryService service, Book book, BookCopy? copy)
    {
        _service = service;
        _book = book;
        _copy = copy;
        InitializeComponent();

        BookText.Text = "„" + book.Title + "“ – " + book.Author;

        if (copy == null)
        {
            Title = "Нов екземпляр";
            Loaded += (sender, e) => InventoryBox.Focus();
        }
        else
        {
            Title = "Редактиране на екземпляр";
            InventoryBox.Text = copy.InventoryNumber;
            InventoryBox.IsEnabled = false; // идентификаторът не се променя
            ShelfBox.Text = copy.Shelf;
            ReferenceBox.IsChecked = copy.ReferenceOnly;
            Loaded += (sender, e) => ShelfBox.Focus();
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var referenceOnly = ReferenceBox.IsChecked == true;
        try
        {
            if (_copy == null)
            {
                Result = _service.AddCopy(_book.Id, InventoryBox.Text, ShelfBox.Text, referenceOnly);
            }
            else
            {
                Result = _service.UpdateCopy(_copy.InventoryNumber, ShelfBox.Text, referenceOnly);
            }
            DialogResult = true;
        }
        catch (LibraryException error)
        {
            DialogErrors.Show(ErrorText, error, ControlFor(DialogErrors.FieldOf(error)));
        }
    }

    private Control? ControlFor(string? field)
    {
        switch (field)
        {
            case Fields.InventoryNumber: return InventoryBox;
            case Fields.Shelf: return ShelfBox;
            default: return null;
        }
    }
}
