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
    public partial class RFIDCardsViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<RfidCard> _cardsList = new();

        [ObservableProperty]
        private ObservableCollection<User> _usersList = new();

        [ObservableProperty]
        private RfidCard? _selectedCard;

        [ObservableProperty]
        private User? _selectedUser;

        [ObservableProperty]
        private string _cardUid = string.Empty;

        [ObservableProperty]
        private string _cardLabel = string.Empty;

        [ObservableProperty]
        private bool _isActive = true;

        public RFIDCardsViewModel()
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

                await RefreshCardsAsync(context);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message);
            }
        }

        private async Task RefreshCardsAsync(AppDbContext context)
        {
            var cards = await context.RfidCards.Include(c => c.User).ToListAsync();
            CardsList = new ObservableCollection<RfidCard>(cards);
        }

        partial void OnSelectedCardChanged(RfidCard? value)
        {
            if (value != null)
            {
                CardUid = value.CardUid;
                CardLabel = value.CardLabel ?? string.Empty;
                IsActive = value.IsActive;
                SelectedUser = UsersList.FirstOrDefault(u => u.Id == value.UserId);
            }
            else
            {
                CardUid = string.Empty;
                CardLabel = string.Empty;
                IsActive = true;
                if (UsersList.Any()) SelectedUser = UsersList.First();
            }
        }

        [RelayCommand]
        private async Task AddCardAsync()
        {
            if (string.IsNullOrWhiteSpace(CardUid) || SelectedUser == null)
            {
                MessageBox.Show("Vui lòng nhập UID thẻ và chọn Người dùng.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                
                // Kiểm tra trùng UID
                var exists = await context.RfidCards.AnyAsync(c => c.CardUid == CardUid);
                if (exists)
                {
                    MessageBox.Show("UID thẻ đã tồn tại trong hệ thống.");
                    return;
                }

                var newCard = new RfidCard
                {
                    CardUid = CardUid,
                    CardLabel = CardLabel,
                    UserId = SelectedUser.Id,
                    IsActive = IsActive,
                    CreatedAt = DateTime.UtcNow
                };

                context.RfidCards.Add(newCard);
                await context.SaveChangesAsync();
                
                await RefreshCardsAsync(context);
                MessageBox.Show("Thêm thẻ RFID thành công!");
                
                SelectedCard = null; // Reset form
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi thêm thẻ: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task UpdateCardAsync()
        {
            if (SelectedCard == null || SelectedUser == null)
            {
                MessageBox.Show("Vui lòng chọn thẻ để cập nhật.");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                var card = await context.RfidCards.FindAsync(SelectedCard.Id);
                if (card != null)
                {
                    // Check duplicate UID on update
                    if (card.CardUid != CardUid)
                    {
                        var exists = await context.RfidCards.AnyAsync(c => c.CardUid == CardUid);
                        if (exists)
                        {
                            MessageBox.Show("UID thẻ đã tồn tại trong hệ thống.");
                            return;
                        }
                    }

                    card.CardUid = CardUid;
                    card.CardLabel = CardLabel;
                    card.UserId = SelectedUser.Id;
                    card.IsActive = IsActive;
                    card.UpdatedAt = DateTime.UtcNow;

                    if (!IsActive && card.IsActive) 
                        card.DeactivatedAt = DateTime.UtcNow;

                    await context.SaveChangesAsync();
                    await RefreshCardsAsync(context);
                    MessageBox.Show("Cập nhật thành công!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task DeleteCardAsync()
        {
            if (SelectedCard == null)
            {
                MessageBox.Show("Vui lòng chọn thẻ để khóa/xóa.");
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc muốn khóa thẻ {SelectedCard.CardUid}?", "Xác nhận", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var context = new AppDbContext();
                    var card = await context.RfidCards.FindAsync(SelectedCard.Id);
                    if (card != null)
                    {
                        card.IsActive = false; // Soft delete / Lock
                        card.DeactivatedAt = DateTime.UtcNow;
                        card.UpdatedAt = DateTime.UtcNow;
                        await context.SaveChangesAsync();
                        await RefreshCardsAsync(context);
                        MessageBox.Show("Đã khóa thẻ RFID!");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khóa thẻ: " + ex.Message);
                }
            }
        }
    }
}
