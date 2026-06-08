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
    public partial class UsersViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<User> _usersList = new();

        [ObservableProperty]
        private ObservableCollection<Role> _rolesList = new();

        [ObservableProperty]
        private User _selectedUser;

        // Form Fields
        [ObservableProperty]
        private string _fullName = string.Empty;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private Role _selectedRole;

        public UsersViewModel()
        {
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                var roles = await context.Roles.ToListAsync();
                RolesList = new ObservableCollection<Role>(roles);
                
                if (RolesList.Any())
                    SelectedRole = RolesList.First();

                await RefreshUsersAsync(context);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message);
            }
        }

        private async Task RefreshUsersAsync(AppDbContext context)
        {
            var users = await context.Users.Include(u => u.Role).ToListAsync();
            UsersList = new ObservableCollection<User>(users);
        }

        partial void OnSelectedUserChanged(User value)
        {
            if (value != null)
            {
                FullName = value.FullName;
                Username = value.Username;
                SelectedRole = RolesList.FirstOrDefault(r => r.Id == value.RoleId);
            }
            else
            {
                FullName = string.Empty;
                Username = string.Empty;
                if (RolesList.Any()) SelectedRole = RolesList.First();
            }
        }

        [RelayCommand]
        private async Task AddUserAsync()
        {
            if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Username) || SelectedRole == null)
            {
                MessageBox.Show("Vui lòng điền đầy đủ thông tin.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                var newUser = new User
                {
                    FullName = FullName,
                    Username = Username,
                    RoleId = SelectedRole.Id,
                    Status = "active",
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(newUser);
                await context.SaveChangesAsync();
                
                await RefreshUsersAsync(context);
                MessageBox.Show("Thêm người dùng thành công!");
                
                SelectedUser = null; // Reset form
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi thêm người dùng: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task UpdateUserAsync()
        {
            if (SelectedUser == null)
            {
                MessageBox.Show("Vui lòng chọn người dùng để cập nhật.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                var user = await context.Users.FindAsync(SelectedUser.Id);
                if (user != null)
                {
                    user.FullName = FullName;
                    user.Username = Username;
                    user.RoleId = SelectedRole.Id;
                    user.UpdatedAt = DateTime.UtcNow;

                    await context.SaveChangesAsync();
                    await RefreshUsersAsync(context);
                    MessageBox.Show("Cập nhật thành công!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task DeleteUserAsync()
        {
            if (SelectedUser == null)
            {
                MessageBox.Show("Vui lòng chọn người dùng để xóa.");
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc muốn khóa/xóa user {SelectedUser.Username}?", "Xác nhận", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var context = new AppDbContext();
                    var user = await context.Users.FindAsync(SelectedUser.Id);
                    if (user != null)
                    {
                        user.Status = "deleted";
                        user.UpdatedAt = DateTime.UtcNow;
                        await context.SaveChangesAsync();
                        await RefreshUsersAsync(context);
                        MessageBox.Show("Đã khóa/xóa người dùng!");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi xóa: " + ex.Message);
                }
            }
        }
    }
}
