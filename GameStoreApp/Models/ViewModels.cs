using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GameStoreApp.Models;

public enum UserRoleType
{
    Administrator,
    Manager,
    Customer
}

public class UserSession
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRoleType RoleType { get; set; }
    public string RoleDisplayName { get; set; } = string.Empty;
}

public class GameCatalogItem
{
    public int IdGame { get; set; }
    public string Article { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int IdGenre { get; set; }
    public string GenreName { get; set; } = string.Empty;
    public int IdPlatform { get; set; }
    public string PlatformName { get; set; } = string.Empty;
    public int IdPublisher { get; set; }
    public string PublisherName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string AgeRating { get; set; } = "12+";
    public int StockQuantity { get; set; }
    public double AvgRating { get; set; }
    public int ReviewsCount { get; set; }

    public string PriceFormatted => $"{Price:N2} ₽";
    public string RatingFormatted => ReviewsCount > 0 ? $"★ {AvgRating:F1} ({ReviewsCount})" : "★ Нет оценок";
    public string StockFormatted => StockQuantity > 0 ? $"В наличии: {StockQuantity} шт." : "Нет в наличии";
    public bool IsInStock => StockQuantity > 0;
    public bool IsLowStock => StockQuantity <= 5;
    public Brush StockBadgeBrush => StockQuantity == 0
        ? new SolidColorBrush(Color.FromRgb(239, 68, 68))
        : (StockQuantity <= 5
            ? new SolidColorBrush(Color.FromRgb(245, 158, 11))
            : new SolidColorBrush(Color.FromRgb(16, 185, 129)));

    public ImageSource? CoverImage
    {
        get
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string path = Path.Combine(baseDir, "Covers", $"{Article}.png");
                if (!File.Exists(path))
                {
                    string jpgPath = Path.Combine(baseDir, "Covers", $"{Article}.jpg");
                    path = File.Exists(jpgPath) ? jpgPath : Path.Combine(baseDir, "Covers", "default.png");
                }
                if (!File.Exists(path)) return null;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }
    }
}

public class CartItem
{
    public int IdGame { get; set; }
    public string Article { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PlatformName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int AvailableStock { get; set; }

    public decimal Subtotal => UnitPrice * Quantity;
    public string UnitPriceFormatted => $"{UnitPrice:N2} ₽";
    public string SubtotalFormatted => $"{Subtotal:N2} ₽";
}

public class OrderDisplayRow
{
    public int IdOrder { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string OrderDateFormatted => OrderDate.ToString("dd.MM.yyyy HH:mm");
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public int IdStatus { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string PaymentMethodName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string TotalAmountFormatted => $"{TotalAmount:N2} ₽";

    public Brush StatusBrush => StatusName switch
    {
        "Выполнен" => new SolidColorBrush(Color.FromRgb(16, 185, 129)),
        "Отправлен" => new SolidColorBrush(Color.FromRgb(59, 130, 246)),
        "Оплачен" => new SolidColorBrush(Color.FromRgb(99, 102, 241)),
        "В обработке" => new SolidColorBrush(Color.FromRgb(245, 158, 11)),
        "Отменен" => new SolidColorBrush(Color.FromRgb(239, 68, 68)),
        _ => new SolidColorBrush(Color.FromRgb(100, 116, 139))
    };
}

public class SalesByDayRow
{
    public string DateLabel { get; set; } = string.Empty;
    public int OrdersCount { get; set; }
    public int CopiesSold { get; set; }
    public decimal Revenue { get; set; }
    public string RevenueFormatted => $"{Revenue:N2} ₽";
}

public class PopularGameReportRow
{
    public int Rank { get; set; }
    public string Article { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string GenreName { get; set; } = string.Empty;
    public string PlatformName { get; set; } = string.Empty;
    public int CopiesSold { get; set; }
    public decimal Revenue { get; set; }
    public double AvgRating { get; set; }
    public double BarWidthPercent { get; set; }
    public string RevenueFormatted => $"{Revenue:N2} ₽";
    public string RatingFormatted => AvgRating > 0 ? $"{AvgRating:F1}" : "—";
}

public class CategoryStatsRow
{
    public string CategoryGroup { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int OrdersCount { get; set; }
    public int CopiesSold { get; set; }
    public decimal Revenue { get; set; }
    public double SharePercent { get; set; }
    public string RevenueFormatted => $"{Revenue:N2} ₽";
    public string ShareFormatted => $"{SharePercent:F1}%";
}
