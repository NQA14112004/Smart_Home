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
    public partial class AccessLogsViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<AccessLog> _logsList = new();

        [ObservableProperty]
        private DateTime? _startDate = DateTime.Today.AddDays(-7);

        [ObservableProperty]
        private DateTime? _endDate = DateTime.Today;

        public AccessLogsViewModel()
        {
            _ = LoadDataAsync();
        }

        [RelayCommand]
        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                
                var query = context.AccessLogs
                    .Include(l => l.User)
                    .AsQueryable();

                if (StartDate.HasValue)
                {
                    var start = StartDate.Value.ToUniversalTime();
                    query = query.Where(l => l.CreatedAt >= start);
                }
                
                if (EndDate.HasValue)
                {
                    // Add 1 day minus 1 tick to include the whole end day
                    var end = EndDate.Value.AddDays(1).AddTicks(-1).ToUniversalTime();
                    query = query.Where(l => l.CreatedAt <= end);
                }

                var logs = await query.OrderByDescending(l => l.CreatedAt).ToListAsync();
                LogsList = new ObservableCollection<AccessLog>(logs);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải lịch sử truy cập: " + ex.Message);
            }
        }
    }
}
