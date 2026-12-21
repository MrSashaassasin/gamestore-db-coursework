using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GameStoreApp.Data;
using GameStoreApp.Models;
using Microsoft.Win32;

namespace GameStoreApp.Views;

public partial class GameEditWindow : Window
{
    private readonly int? _editGameId;
    private string? _selectedCoverSourcePath;

    public GameEditWindow(int? editGameId = null)
    {
        InitializeComponent();
        _editGameId = editGameId;
        LoadLookupsAndData();
    }

    private void LoadLookupsAndData()
    {
        using var db = new GameStoreDbContext();
        CmbGenre.ItemsSource = db.Genres.OrderBy(g => g.Name).ToList();
        CmbPlatform.ItemsSource = db.Platforms.OrderBy(p => p.Name).ToList();
        CmbPublisher.ItemsSource = db.Publishers.OrderBy(p => p.Name).ToList();

        if (_editGameId.HasValue)
        {
            TxtHeader.Text = "Редактирование карточки видеоигры";
            var game = db.Games.FirstOrDefault(x => x.IdGame == _editGameId.Value);
            if (game != null)
            {
                TxtTitle.Text = game.Title;
                TxtArticle.Text = game.Article;
                TxtPrice.Text = game.Price.ToString("F2");
                TxtStock.Text = game.StockQuantity.ToString();
                CmbGenre.SelectedValue = game.IdGenre;
                CmbPlatform.SelectedValue = game.IdPlatform;
                CmbPublisher.SelectedValue = game.IdPublisher;

                foreach (ComboBoxItem item in CmbAgeRating.Items)
                {
                    if (string.Equals(item.Content?.ToString(), game.AgeRating, StringComparison.OrdinalIgnoreCase))
                    {
                        CmbAgeRating.SelectedItem = item;
                        break;
                    }
                }
                LoadPreviewByArticle(game.Article);
            }
        }
        else
        {
            if (CmbGenre.Items.Count > 0) CmbGenre.SelectedIndex = 0;
            if (CmbPlatform.Items.Count > 0) CmbPlatform.SelectedIndex = 0;
            if (CmbPublisher.Items.Count > 0) CmbPublisher.SelectedIndex = 0;
            TxtArticle.Text = $"GM-NEW-{DateTime.Now:HHmm}";
            LoadPreviewByArticle("default");
        }
    }

    private void LoadPreviewByArticle(string article)
    {
        string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Covers");
        string path = Path.Combine(coversDir, $"{article}.png");
        if (!File.Exists(path))
        {
            string jpg = Path.Combine(coversDir, $"{article}.jpg");
            path = File.Exists(jpg) ? jpg : Path.Combine(coversDir, "default.png");
        }
        SetPreviewFromFile(path);
    }

    private void SetPreviewFromFile(string path)
    {
        if (!File.Exists(path)) return;
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(path, UriKind.Absolute);
        bmp.EndInit();
        ImgCoverPreview.Source = bmp;
    }

    private void BtnPickCover_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Выберите изображение обложки видеоигры",
            Filter = "Изображения PNG/JPG (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
        };
        if (dlg.ShowDialog() == true)
        {
            _selectedCoverSourcePath = dlg.FileName;
            TxtCoverInfo.Text = Path.GetFileName(dlg.FileName);
            SetPreviewFromFile(dlg.FileName);
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string title = TxtTitle.Text.Trim();
        string article = TxtArticle.Text.Trim();
        string priceRaw = TxtPrice.Text.Trim().Replace(',', '.');

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(article))
        {
            MessageBox.Show("Укажите наименование и артикул видеоигры.", "Проверка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(priceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) || price < 0)
        {
            MessageBox.Show("Введите корректное неотрицательное значение цены.", "Проверка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtStock.Text.Trim(), out int stock) || stock < 0)
        {
            MessageBox.Show("Количество на складе должно быть целым неотрицательным числом.", "Проверка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbGenre.SelectedValue is not int genreId ||
            CmbPlatform.SelectedValue is not int platformId ||
            CmbPublisher.SelectedValue is not int publisherId)
        {
            MessageBox.Show("Выберите жанр, платформу и издателя из выпадающих списков.", "Проверка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string ageRating = (CmbAgeRating.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "16+";

        using var db = new GameStoreDbContext();
        bool duplicateArticle = db.Games.Any(g => g.Article.ToLower() == article.ToLower() && g.IdGame != (_editGameId ?? 0));
        if (duplicateArticle)
        {
            MessageBox.Show($"Игра с артикулом «{article}» уже существует в каталоге.", "Дублирование артикула", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Game entity;
        if (_editGameId.HasValue)
        {
            entity = db.Games.First(g => g.IdGame == _editGameId.Value);
        }
        else
        {
            entity = new Game();
            db.Games.Add(entity);
        }

        entity.Title = title;
        entity.Article = article;
        entity.Price = price;
        entity.StockQuantity = stock;
        entity.AgeRating = ageRating;
        entity.IdGenre = genreId;
        entity.IdPlatform = platformId;
        entity.IdPublisher = publisherId;

        db.SaveChanges();

        if (!string.IsNullOrWhiteSpace(_selectedCoverSourcePath) && File.Exists(_selectedCoverSourcePath))
        {
            string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Covers");
            Directory.CreateDirectory(coversDir);
            string ext = Path.GetExtension(_selectedCoverSourcePath).ToLowerInvariant();
            string dest = Path.Combine(coversDir, $"{article}{(ext == ".jpg" || ext == ".jpeg" ? ".jpg" : ".png")}");
            File.Copy(_selectedCoverSourcePath, dest, overwrite: true);
        }

        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();
}
