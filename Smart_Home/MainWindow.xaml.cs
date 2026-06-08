using System.Windows;
using Smart_Home.Data;
using System.Threading.Tasks;

namespace Smart_Home
{
    public partial class MainWindow : Window
    {
        public MainWindow(Smart_Home.ViewModels.MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var context = new AppDbContext();
            bool isConnected = await context.TestConnectionAsync();
            
            if (isConnected)
            {
                // Optionally remove this MessageBox so it doesn't pop up every time, or leave it for now.
                // MessageBox.Show("Kết nối Database thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Kết nối Database thất bại. Vui lòng kiểm tra lại cấu hình (Mật khẩu, Cổng, Host).", "Lỗi kết nối", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}