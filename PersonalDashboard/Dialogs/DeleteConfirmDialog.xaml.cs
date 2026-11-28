using System.Windows;

namespace PersonalDashboard.Dialogs
{
    public partial class DeleteConfirmDialog : Window
    {
        public DeleteConfirmDialog(string taskTitle)
        {
            InitializeComponent();
            MessageText.Text = $"Delete \"{taskTitle}\"? This cannot be undone.";
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
        private void DeleteButton_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
