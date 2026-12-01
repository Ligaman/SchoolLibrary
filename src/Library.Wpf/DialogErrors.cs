using System.Windows;
using System.Windows.Controls;
using Library.Core.Domain;

namespace Library.Wpf;

/// <summary>Общо за диалозите: показва грешката в прозореца и поставя курсора в грешното поле.</summary>
internal static class DialogErrors
{
    /// <summary>Името на полето, за което е грешката, или null.</summary>
    public static string? FieldOf(LibraryException error)
    {
        var validation = error as ValidationException;
        if (validation != null)
        {
            return validation.Field;
        }
        var duplicate = error as DuplicateException;
        if (duplicate != null)
        {
            return duplicate.Field;
        }
        return null;
    }

    public static void Show(TextBlock errorText, LibraryException error, Control? fieldControl)
    {
        errorText.Text = error.Message;
        errorText.Visibility = Visibility.Visible;

        if (fieldControl != null && fieldControl.IsEnabled)
        {
            fieldControl.Focus();
            var box = fieldControl as TextBox;
            if (box != null)
            {
                box.SelectAll();
            }
        }
    }
}
