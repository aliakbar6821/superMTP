using System.Globalization;
using System.Windows;
using System.Windows.Data;
using SuperMTP.Engine;

namespace SuperMTP.App.Converters;

public class StatusToProgressVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p,
                          CultureInfo c)
        => v is TransferStatus s &&
           s == TransferStatus.Transferring
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object v, Type t, object p,
                              CultureInfo c)
        => throw new NotSupportedException();
}

public class NullToCollapsedConverter : IValueConverter
{
    public object Convert(object v, Type t, object p,
                          CultureInfo c)
        => string.IsNullOrEmpty(v as string)
            ? Visibility.Collapsed
            : Visibility.Visible;

    public object ConvertBack(object v, Type t, object p,
                              CultureInfo c)
        => throw new NotSupportedException();
}

public class ZeroToVisibleConverter : IValueConverter
{
    public object Convert(object v, Type t, object p,
                          CultureInfo c)
        => v is int n && n == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object v, Type t, object p,
                              CultureInfo c)
        => throw new NotSupportedException();
}
