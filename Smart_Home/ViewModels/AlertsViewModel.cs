using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Smart_Home.Data;
using Smart_Home.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Smart_Home.ViewModels
{
    public partial class AlertsViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<Alert> _alertsList = new();

        [ObservableProperty]
        private DateTime? _startDate = DateTime.Today.AddDays(-7);

        [ObservableProperty]
        private DateTime? _endDate = DateTime.Today;

        public AlertsViewModel()
        {
            _ = LoadDataAsync();
        }

        [RelayCommand]
        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                
                var query = context.Alerts
                    .Include(a => a.Node)
                    .AsQueryable();

                if (StartDate.HasValue)
                {
                    var start = StartDate.Value.ToUniversalTime();
                    query = query.Where(a => a.CreatedAt >= start);
                }
                
                if (EndDate.HasValue)
                {
                    var end = EndDate.Value.AddDays(1).AddTicks(-1).ToUniversalTime();
                    query = query.Where(a => a.CreatedAt <= end);
                }

                var alerts = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
                AlertsList = new ObservableCollection<Alert>(alerts);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải lịch sử cảnh báo: " + ex.Message);
            }
        }
    }
}
