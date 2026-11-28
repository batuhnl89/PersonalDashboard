using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PersonalDashboard.Helpers
{
    public static class TooltipHelper
    {
        public static readonly DependencyProperty EnableWhenTruncatedProperty =
            DependencyProperty.RegisterAttached("EnableWhenTruncated", typeof(bool), typeof(TooltipHelper),
                new PropertyMetadata(false, OnChanged));

        public static bool GetEnableWhenTruncated(DependencyObject obj) => (bool)obj.GetValue(EnableWhenTruncatedProperty);
        public static void SetEnableWhenTruncated(DependencyObject obj, bool value) => obj.SetValue(EnableWhenTruncatedProperty, value);

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBlock tb)
            {
                tb.SizeChanged += (s, _) => Update(tb);
                tb.Loaded += (s, _) => Update(tb);
                if (tb.IsLoaded) Update(tb);
            }
        }

        private static void Update(TextBlock tb)
        {
            if (!GetEnableWhenTruncated(tb)) return;
            if (string.IsNullOrEmpty(tb.Text) || tb.ActualWidth <= 0) { tb.ToolTip = null; return; }

            var ft = new FormattedText(tb.Text, CultureInfo.CurrentCulture, tb.FlowDirection,
                new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch),
                tb.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(tb).PixelsPerDip);
            bool truncated = ft.Width > tb.ActualWidth + 0.5;
            tb.ToolTip = truncated ? tb.Text : null;
        }
    }
}
