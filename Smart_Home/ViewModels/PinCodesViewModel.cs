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
using BCrypt.Net;

namespace Smart_Home.ViewModels
{
    public partial class PinCodesViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<PinCode> _pinsList = new();

        [ObservableProperty]
        private ObservableCollection<User> _usersList = new();

        [ObservableProperty]
        private PinCode? _selectedPin;

        [ObservableProperty]
        private User? _selectedUser;

        [ObservableProperty]
        private string _pinInput = string.Empty;

        [ObservableProperty]
        private bool _isActive = true;

        public PinCodesViewModel()
        {
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                var users = await context.Users.Where(u => u.Status != "deleted").ToListAsync();
                UsersList = new ObservableCollection<User>(users);

                await RefreshPinsAsync(context);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message);
            }
        }

        private async Task RefreshPinsAsync(AppDbContext context)
        {
            var pins = await context.PinCodes.Include(p => p.User).ToListAsync();
            PinsList = new ObservableCollection<PinCode>(pins);
        }

        partial void OnSelectedPinChanged(PinCode? value)
        {
            if (value != null)
            {
                PinInput = string.Empty; // Không hiển thị mã PIN cũ (đã hash)
                IsActive = value.IsActive;
                SelectedUser = UsersList.FirstOrDefault(u => u.Id == value.UserId);
            }
            else
            {
                PinInput = string.Empty;
                IsActive = true;
                if (UsersList.Any()) SelectedUser = UsersList.First();
            }
        }

        [RelayCommand]
        private async Task AddPinAsync()
        {
            if (string.IsNullOrWhiteSpace(PinInput) || SelectedUser == null)
            {
                MessageBox.Show("Vui lòng nhập Mã PIN và chọn Người dùng.");
                return;
            }
            
            if (PinInput.Length < 4)
            {
                MessageBox.Show("Mã PIN phải có ít nhất 4 ký tự.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                
                var newPin = new PinCode
                {
                    UserId = SelectedUser.Id,
                    PinHash = BCrypt.Net.BCrypt.HashPassword(PinInput),
                    IsActive = IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                context.PinCodes.Add(newPin);
                await context.SaveChangesAsync();
                
                await RefreshPinsAsync(context);
                MessageBox.Show("Thêm mã PIN thành công!");
                
                SelectedPin = null; 
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi thêm PIN: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task UpdatePinAsync()
        {
            if (SelectedPin == null || SelectedUser == null)
            {
                MessageBox.Show("Vui lòng chọn mã PIN để cập nhật.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                var pin = await context.PinCodes.FindAsync(SelectedPin.Id);
                if (pin != null)
                {
                    pin.UserId = SelectedUser.Id;
                    pin.IsActive = IsActive;
                    pin.UpdatedAt = DateTime.UtcNow;

                    // Nếu có nhập PIN mới thì mới đổi hash
                    if (!string.IsNullOrWhiteSpace(PinInput))
                    {
                        pin.PinHash = BCrypt.Net.BCrypt.HashPassword(PinInput);
                    }

                    await context.SaveChangesAsync();
                    await RefreshPinsAsync(context);
                    MessageBox.Show("Cập nhật thành công!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task DeletePinAsync()
        {
            if (SelectedPin == null)
            {
                MessageBox.Show("Vui lòng chọn mã PIN để khóa/xóa.");
                return;
            }

            var result = MessageBox.Show("Bạn có chắc muốn khóa/xóa mã PIN này?", "Xác nhận", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var context = new AppDbContext();
                    var pin = await context.PinCodes.FindAsync(SelectedPin.Id);
                    if (pin != null)
                    {
                        pin.IsActive = false; // Soft delete / Lock
                        pin.UpdatedAt = DateTime.UtcNow;
                        await context.SaveChangesAsync();
                        await RefreshPinsAsync(context);
                        MessageBox.Show("Đã khóa mã PIN!");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khóa mã PIN: " + ex.Message);
                }
            }
        }
    }
}
