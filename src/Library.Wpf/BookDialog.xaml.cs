using System.Windows;
using System.Windows.Controls;
using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

/// <summary>Добавяне или редактиране на книга. При грешка прозорецът остава отворен.</summary>
public partial class BookDialog : Window
{
    private readonly LibraryService _service;
    private readonly Book? _book;

    /// <summary>Записаната книга, ако потребителят е натиснал „Запази“.</summary>
    public Book? Result { get; private set; }

    public BookDialog(LibraryService service, Book? book)
    {
        _service = service;
        _book = book;
        InitializeComponent();

        if (book == null)
        {
            Title = "Нова книга";
        }
        else
        {
            Title = "Редактиране на книга № " + book.Id;
            TitleBox.Text = book.Title;
            AuthorBox.Text = book.Author;
            IsbnBox.Text = book.Isbn;
            YearBox.Text = book.Year.HasValue ? book.Year.Value.ToString() : "";
            GenreBox.Text = book.Genre;
        }

        Loaded += (sender, e) => TitleBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var year = Validate.ParseYear(YearBox.Text);
            if (_book == null)
            {
                Result = _service.AddBook(TitleBox.Text, AuthorBox.Text, IsbnBox.Text, year, GenreBox.Text);
            }
            else
            {
                Result = _service.UpdateBook(_book.Id, TitleBox.Text, AuthorBox.Text, IsbnBox.Text, year, GenreBox.Text);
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
            case Fields.Title: return TitleBox;
            case Fields.Author: return AuthorBox;
            case Fields.Isbn: return IsbnBox;
            case Fields.Year: return YearBox;
            case Fields.Genre: return GenreBox;
            default: return null;
        }
    }
}
