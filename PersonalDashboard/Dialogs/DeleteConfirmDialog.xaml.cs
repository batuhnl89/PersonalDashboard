using System.Windows;

namespace PersonalDashboard.Dialogs
{
    public partial class DeleteConfirmDialog : Window
    {
        public DeleteConfirmDialog(string itemTitle, string itemType = "task")
        {
            InitializeComponent();
            string normalizedType = string.IsNullOrWhiteSpace(itemType) ? "item" : itemType.Trim().ToLowerInvariant();
            DeleteTitleText.Text = $"Delete {normalizedType}?";
            DeletePromptText.Text = $"Are you sure you want to delete this {normalizedType}?";
            MessageText.Text = $"\"{itemTitle}\"";
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
        private void DeleteButton_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
