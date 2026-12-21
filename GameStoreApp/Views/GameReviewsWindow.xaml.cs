using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GameStoreApp.Data;
using GameStoreApp.Models;
using Microsoft.EntityFrameworkCore;

namespace GameStoreApp.Views;

public partial class GameReviewsWindow : Window
{
    private readonly int _gameId;
    private readonly UserSession _session;
    public bool ReviewsChanged { get; private set; }

    public GameReviewsWindow(int gameId, UserSession session)
    {
        InitializeComponent();
        _gameId = gameId;
        _session = session;
        LoadGameAndReviews();
    }

    private void LoadGameAndReviews()
    {
        using var db = new GameStoreDbContext();
        var game = db.Games
            .Include(g => g.Genre)
            .Include(g => g.Platform)
            .Include(g => g.Publisher).ThenInclude(p => p!.Country)
            .FirstOrDefault(g => g.IdGame == _gameId);

        if (game == null) return;

        var reviews = db.Reviews
            .Include(r => r.Customer)
            .Where(r => r.IdGame == _gameId)
            .OrderByDescending(r => r.ReviewDate)
            .ToList();

        double avg = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;

        var catalogVm = new GameCatalogItem { Article = game.Article };
        ImgCover.Source = catalogVm.CoverImage;

        TxtGameTitle.Text = game.Title;
        TxtGameMeta.Text = $"Артикул: {game.Article} • Жанр: {game.Genre?.Name} • Платформа: {game.Platform?.Name} • Издатель: {game.Publisher?.Name} ({game.Publisher?.Country?.Name}) • Возраст: {game.AgeRating}";
        TxtPrice.Text = $"{game.Price:N2} ₽";
        TxtAvgRating.Text = reviews.Count > 0 ? $"★ {avg:F1} ({reviews.Count} отз.)" : "★ Нет оценок";
        TxtStock.Text = $"В наличии: {game.StockQuantity} шт.";

        GridReviews.ItemsSource = reviews;

        if (_session.RoleType != UserRoleType.Customer)
        {
            PanelAddReview.Visibility = Visibility.Collapsed;
        }
        else
        {
            bool purchased = db.Orders
                .Include(o => o.Positions)
                .Include(o => o.OrderStatus)
                .Any(o => o.IdCustomer == _session.UserId
                          && (o.OrderStatus == null || o.OrderStatus.StatusName != "Отменен")
                          && o.Positions.Any(p => p.IdGame == _gameId));

            if (!purchased)
            {
                TxtReviewHint.Text = "Оставить отзыв можно только после оформления покупки данной видеоигры.";
                CmbRating.IsEnabled = false;
                TxtNewReview.IsEnabled = false;
                BtnPublishReview.IsEnabled = false;
            }
        }
    }

    private void BtnPublishReview_Click(object sender, RoutedEventArgs e)
    {
        string text = TxtNewReview.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show("Введите текст комментария к видеоигре.", "Пустой отзыв", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int rating = int.TryParse((CmbRating.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out int r) ? r : 5;

        using var db = new GameStoreDbContext();
        var existing = db.Reviews.FirstOrDefault(x => x.IdCustomer == _session.UserId && x.IdGame == _gameId);
        if (existing != null)
        {
            existing.Rating = rating;
            existing.ReviewText = text;
            existing.ReviewDate = DateTime.Now;
        }
        else
        {
            db.Reviews.Add(new Review
            {
                IdCustomer = _session.UserId,
                IdGame = _gameId,
                Rating = rating,
                ReviewText = text,
                ReviewDate = DateTime.Now
            });
        }

        db.SaveChanges();
        TxtNewReview.Clear();
        ReviewsChanged = true;
        LoadGameAndReviews();
        MessageBox.Show("Ваш отзыв и оценка успешно сохранены!", "Отзыв опубликован", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
