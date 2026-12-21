using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameStoreApp.Data;
using GameStoreApp.Models;
using GameStoreApp.Services;
using GameStoreApp.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace GameStoreApp;

public partial class MainWindow : Window
{
    private readonly UserSession _session;
    private readonly List<CartItem> _cart = new();
    private bool _isInitializing = true;

    private List<PopularGameReportRow> _lastPopularRows = new();
    private List<SalesByDayRow> _lastDailyRows = new();
    private decimal _lastTotalRevenue;
    private int _lastTotalOrders;
    private int _lastTotalCopies;

    public MainWindow(UserSession session)
    {
        InitializeComponent();
        _session = session;

        DpReportFrom.SelectedDate = new DateTime(2026, 10, 1);
        DpReportTo.SelectedDate = new DateTime(2026, 12, 31);

        ConfigureRolePermissions();
        LoadCatalogFilters();
        RefreshCatalog();
        RefreshPaymentMethods();

        if (_session.RoleType == UserRoleType.Customer)
        {
            RefreshCustomerOrders();
            SelectSection(0);
        }
        else if (_session.RoleType == UserRoleType.Manager)
        {
            RefreshManagerOrders();
            RefreshStock();
            RefreshAnalytics(logToDb: false);
            SelectSection(3);
        }
        else
        {
            RefreshManagerOrders();
            RefreshStock();
            RefreshAdminGames();
            RefreshDirectories();
            RefreshEmployees();
            RefreshAnalytics(logToDb: false);
            SelectSection(5);
        }

        _isInitializing = false;
    }

    private void ConfigureRolePermissions()
    {
        TxtUserName.Text = _session.FullName;
        TxtUserEmail.Text = _session.Email;
        TxtRoleBadge.Text = _session.RoleDisplayName.ToUpperInvariant();
        TxtSidebarDbStatus.Text = AppConfig.ActiveIsPostgreSql
            ? "СУБД: PostgreSQL (подключено)"
            : "СУБД: автономная БД (схема PostgreSQL)";

        if (_session.RoleType == UserRoleType.Customer)
        {
            BadgeRole.Background = new SolidColorBrush(Color.FromRgb(5, 150, 105));
            NavManagerOrders.Visibility = Visibility.Collapsed;
            NavStock.Visibility = Visibility.Collapsed;
            NavAdminGames.Visibility = Visibility.Collapsed;
            NavAdminDirs.Visibility = Visibility.Collapsed;
            NavAdminEmployees.Visibility = Visibility.Collapsed;
            NavReports.Visibility = Visibility.Collapsed;
        }
        else if (_session.RoleType == UserRoleType.Manager)
        {
            BadgeRole.Background = new SolidColorBrush(Color.FromRgb(37, 99, 235));
            NavCart.Visibility = Visibility.Collapsed;
            NavMyOrders.Visibility = Visibility.Collapsed;
            BtnGoCartTop.Visibility = Visibility.Collapsed;
            NavAdminGames.Visibility = Visibility.Collapsed;
            NavAdminDirs.Visibility = Visibility.Collapsed;
            NavAdminEmployees.Visibility = Visibility.Collapsed;
            NavReports.Content = "📊  Отчёты по моим заказам";
            TxtReportsHeading.Text = "Отчёты менеджера по обработанным заказам";
            TxtReportsSubheading.Text = "Персональная статистика заказов, закреплённых за текущим менеджером за выбранный период";
        }
        else // Administrator
        {
            BadgeRole.Background = new SolidColorBrush(Color.FromRgb(79, 70, 229));
            NavCart.Visibility = Visibility.Collapsed;
            NavMyOrders.Visibility = Visibility.Collapsed;
            BtnGoCartTop.Visibility = Visibility.Collapsed;
        }
    }

    public void SelectSection(int tabIndex)
    {
        MainTabs.SelectedIndex = tabIndex;
        Button[] buttons =
        {
            NavCatalog, NavCart, NavMyOrders,
            NavManagerOrders, NavStock,
            NavAdminGames, NavAdminDirs, NavAdminEmployees, NavReports
        };
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].Background = i == tabIndex
                ? new SolidColorBrush(Color.FromRgb(79, 70, 229))
                : Brushes.Transparent;
            buttons[i].Foreground = i == tabIndex
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(203, 213, 225));
        }
    }

    private void NavCatalog_Click(object sender, RoutedEventArgs e) { RefreshCatalog(); SelectSection(0); }
    private void NavCart_Click(object sender, RoutedEventArgs e) { RefreshCartUi(); SelectSection(1); }
    private void NavMyOrders_Click(object sender, RoutedEventArgs e) { RefreshCustomerOrders(); SelectSection(2); }
    private void NavManagerOrders_Click(object sender, RoutedEventArgs e) { RefreshManagerOrders(); SelectSection(3); }
    private void NavStock_Click(object sender, RoutedEventArgs e) { RefreshStock(); SelectSection(4); }
    private void NavAdminGames_Click(object sender, RoutedEventArgs e) { RefreshAdminGames(); SelectSection(5); }
    private void NavAdminDirs_Click(object sender, RoutedEventArgs e) { RefreshDirectories(); SelectSection(6); }
    private void NavAdminEmployees_Click(object sender, RoutedEventArgs e) { RefreshEmployees(); SelectSection(7); }
    private void NavReports_Click(object sender, RoutedEventArgs e) { RefreshAnalytics(logToDb: false); SelectSection(8); }

    // =====================================================================
    // 1. КАТАЛОГ И ФИЛЬТРАЦИЯ
    // =====================================================================
    private void LoadCatalogFilters()
    {
        using var db = new GameStoreDbContext();

        var genres = new List<Genre> { new() { IdGenre = 0, Name = "Все жанры" } };
        genres.AddRange(db.Genres.OrderBy(g => g.Name).ToList());
        CmbFilterGenre.ItemsSource = genres;
        CmbFilterGenre.DisplayMemberPath = "Name";
        CmbFilterGenre.SelectedValuePath = "IdGenre";
        CmbFilterGenre.SelectedIndex = 0;

        var platforms = new List<Platform> { new() { IdPlatform = 0, Name = "Все платформы" } };
        platforms.AddRange(db.Platforms.OrderBy(p => p.Name).ToList());
        CmbFilterPlatform.ItemsSource = platforms;
        CmbFilterPlatform.DisplayMemberPath = "Name";
        CmbFilterPlatform.SelectedValuePath = "IdPlatform";
        CmbFilterPlatform.SelectedIndex = 0;

        var pubs = new List<Publisher> { new() { IdPublisher = 0, Name = "Все издатели" } };
        pubs.AddRange(db.Publishers.OrderBy(p => p.Name).ToList());
        CmbFilterPublisher.ItemsSource = pubs;
        CmbFilterPublisher.DisplayMemberPath = "Name";
        CmbFilterPublisher.SelectedValuePath = "IdPublisher";
        CmbFilterPublisher.SelectedIndex = 0;
    }

    public List<GameCatalogItem> QueryCatalogItems()
    {
        using var db = new GameStoreDbContext();
        var query = db.Games
            .Include(g => g.Genre)
            .Include(g => g.Platform)
            .Include(g => g.Publisher)
            .Include(g => g.Reviews)
            .AsQueryable();

        string search = TxtSearch.Text.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.ToLower();
            query = query.Where(g => g.Title.ToLower().Contains(s) || g.Article.ToLower().Contains(s));
        }

        if (CmbFilterGenre.SelectedValue is int gId && gId > 0)
            query = query.Where(g => g.IdGenre == gId);

        if (CmbFilterPlatform.SelectedValue is int pId && pId > 0)
            query = query.Where(g => g.IdPlatform == pId);

        if (CmbFilterPublisher.SelectedValue is int pubId && pubId > 0)
            query = query.Where(g => g.IdPublisher == pubId);

        if (decimal.TryParse(TxtMinPrice.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal minP))
            query = query.Where(g => g.Price >= minP);

        if (decimal.TryParse(TxtMaxPrice.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal maxP))
            query = query.Where(g => g.Price <= maxP);

        if (ChkInStockOnly.IsChecked == true)
            query = query.Where(g => g.StockQuantity > 0);

        return query
            .OrderBy(g => g.Title)
            .AsEnumerable()
            .Select(g => new GameCatalogItem
            {
                IdGame = g.IdGame,
                Article = g.Article,
                Title = g.Title,
                IdGenre = g.IdGenre,
                GenreName = g.Genre?.Name ?? "",
                IdPlatform = g.IdPlatform,
                PlatformName = g.Platform?.Name ?? "",
                IdPublisher = g.IdPublisher,
                PublisherName = g.Publisher?.Name ?? "",
                Price = g.Price,
                AgeRating = g.AgeRating,
                StockQuantity = g.StockQuantity,
                AvgRating = g.Reviews.Count > 0 ? g.Reviews.Average(r => r.Rating) : 0,
                ReviewsCount = g.Reviews.Count
            })
            .ToList();
    }

    public void RefreshCatalog()
    {
        var items = QueryCatalogItems();
        CatalogItemsControl.ItemsSource = items;
        TxtCatalogCount.Text = $"Найдено видеоигр в каталоге: {items.Count}";
    }

    private void FilterChanged_Handler(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        RefreshCatalog();
    }

    private void FilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        RefreshCatalog();
    }

    private void BtnResetFilters_Click(object sender, RoutedEventArgs e)
    {
        _isInitializing = true;
        TxtSearch.Clear();
        TxtMinPrice.Clear();
        TxtMaxPrice.Clear();
        ChkInStockOnly.IsChecked = false;
        CmbFilterGenre.SelectedIndex = 0;
        CmbFilterPlatform.SelectedIndex = 0;
        CmbFilterPublisher.SelectedIndex = 0;
        _isInitializing = false;
        RefreshCatalog();
    }

    private void BtnOpenReviews_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is int gameId)
        {
            var dlg = new GameReviewsWindow(gameId, _session) { Owner = this };
            dlg.ShowDialog();
            if (dlg.ReviewsChanged)
                RefreshCatalog();
        }
    }

    // =====================================================================
    // 2. КОРЗИНА И ОФОРМЛЕНИЕ ЗАКАЗА (КЛИЕНТ)
    // =====================================================================
    private void RefreshPaymentMethods()
    {
        using var db = new GameStoreDbContext();
        CmbPaymentMethod.ItemsSource = db.PaymentMethods.OrderBy(p => p.IdPaymentMethod).ToList();
        if (CmbPaymentMethod.Items.Count > 0)
            CmbPaymentMethod.SelectedIndex = 0;
    }

    public void AddGameToCartById(int gameId, int quantity = 1)
    {
        using var db = new GameStoreDbContext();
        var game = db.Games.Include(g => g.Platform).FirstOrDefault(g => g.IdGame == gameId);
        if (game == null || game.StockQuantity <= 0) return;

        var existing = _cart.FirstOrDefault(c => c.IdGame == gameId);
        if (existing != null)
        {
            existing.AvailableStock = game.StockQuantity;
            if (existing.Quantity + quantity <= game.StockQuantity)
                existing.Quantity += quantity;
        }
        else
        {
            _cart.Add(new CartItem
            {
                IdGame = game.IdGame,
                Article = game.Article,
                Title = game.Title,
                PlatformName = game.Platform?.Name ?? "PC",
                UnitPrice = game.Price,
                Quantity = Math.Min(quantity, game.StockQuantity),
                AvailableStock = game.StockQuantity
            });
        }

        RefreshCartUi();
    }

    private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
    {
        if (_session.RoleType != UserRoleType.Customer)
        {
            MessageBox.Show("Оформление корзины доступно в режиме учётной записи клиента.", "Ролевой доступ", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if ((sender as Button)?.Tag is int gameId)
        {
            AddGameToCartById(gameId, 1);
        }
    }

    public void RefreshCartUi()
    {
        GridCart.ItemsSource = null;
        GridCart.ItemsSource = _cart;
        int totalQty = _cart.Sum(x => x.Quantity);
        decimal totalSum = _cart.Sum(x => x.Subtotal);

        NavCart.Content = $"🛒  Корзина ({totalQty})";
        BtnGoCartTop.Content = $"Перейти в корзину ({totalQty})";
        TxtCartSummaryCount.Text = $"Товаров в корзине: {totalQty} шт.";
        TxtCartTotal.Text = $"Итого: {totalSum:N2} ₽";
    }

    private void BtnCartDec_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is int id)
        {
            var item = _cart.FirstOrDefault(x => x.IdGame == id);
            if (item != null)
            {
                item.Quantity--;
                if (item.Quantity <= 0) _cart.Remove(item);
                RefreshCartUi();
            }
        }
    }

    private void BtnCartInc_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is int id)
        {
            var item = _cart.FirstOrDefault(x => x.IdGame == id);
            if (item != null && item.Quantity < item.AvailableStock)
            {
                item.Quantity++;
                RefreshCartUi();
            }
        }
    }

    private void BtnCartRemove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is int id)
        {
            _cart.RemoveAll(x => x.IdGame == id);
            RefreshCartUi();
        }
    }

    private void BtnClearCart_Click(object sender, RoutedEventArgs e)
    {
        _cart.Clear();
        RefreshCartUi();
    }

    private void BtnCheckout_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("Корзина пуста. Добавьте видеоигры из каталога перед оформлением заказа.", "Корзина пуста", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbPaymentMethod.SelectedValue is not int paymentMethodId)
        {
            MessageBox.Show("Выберите способ оплаты заказа.", "Способ оплаты", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new GameStoreDbContext();
        using var tx = db.Database.BeginTransaction();
        try
        {
            var newStatus = db.OrderStatuses.First(s => s.StatusName == "Новый");
            int nextSeq = db.Orders.Count() + 1;
            string orderNumber = $"ORD-{DateTime.Now:yyyy}-{nextSeq:D4}-{DateTime.Now:mmss}";

            decimal total = 0m;
            foreach (var ci in _cart)
            {
                var dbGame = db.Games.First(g => g.IdGame == ci.IdGame);
                if (dbGame.StockQuantity < ci.Quantity)
                    throw new InvalidOperationException($"Недостаточно товара «{dbGame.Title}» на складе (доступно: {dbGame.StockQuantity} шт.).");

                dbGame.StockQuantity -= ci.Quantity;
                total += dbGame.Price * ci.Quantity;
            }

            var order = new Order
            {
                OrderNumber = orderNumber,
                OrderDate = DateTime.Now,
                TotalAmount = total,
                IdCustomer = _session.UserId,
                IdEmployee = null,
                IdOrderStatus = newStatus.IdOrderStatus,
                IdPaymentMethod = paymentMethodId
            };
            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var ci in _cart)
            {
                db.OrderPositions.Add(new OrderPosition
                {
                    IdOrder = order.IdOrder,
                    IdGame = ci.IdGame,
                    Quantity = ci.Quantity,
                    Price = ci.UnitPrice
                });
            }
            db.SaveChanges();
            tx.Commit();

            _cart.Clear();
            RefreshCartUi();
            RefreshCatalog();
            RefreshCustomerOrders();

            var ask = MessageBox.Show(
                $"Заказ № {order.OrderNumber} на сумму {order.TotalAmount:N2} ₽ успешно оформлен!\n\nСформировать и сохранить чек заказа в формате PDF?",
                "Заказ оформлен",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (ask == MessageBoxResult.Yes)
                ExportOrderReceiptDialog(order.IdOrder);

            SelectSection(2);
        }
        catch (Exception ex)
        {
            tx.Rollback();
            MessageBox.Show($"Ошибка оформления заказа: {ex.Message}", "Ошибка транзакции", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // =====================================================================
    // 3. МОИ ЗАКАЗЫ И ЧЕКИ PDF (КЛИЕНТ)
    // =====================================================================
    public void RefreshCustomerOrders()
    {
        using var db = new GameStoreDbContext();
        var rows = db.Orders
            .Include(o => o.OrderStatus)
            .Include(o => o.PaymentMethod)
            .Include(o => o.Employee)
            .Where(o => o.IdCustomer == _session.UserId)
            .OrderByDescending(o => o.OrderDate)
            .AsEnumerable()
            .Select(o => new OrderDisplayRow
            {
                IdOrder = o.IdOrder,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                StatusName = o.OrderStatus?.StatusName ?? "Новый",
                IdStatus = o.IdOrderStatus,
                PaymentMethodName = o.PaymentMethod?.MethodName ?? "",
                ManagerName = o.Employee != null ? o.Employee.FullName : "Ожидает назначения",
                TotalAmount = o.TotalAmount
            })
            .ToList();

        GridCustomerOrders.ItemsSource = rows;
        if (rows.Count > 0)
            GridCustomerOrders.SelectedIndex = 0;
        else
            GridCustomerOrderItems.ItemsSource = null;
    }

    private void GridCustomerOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridCustomerOrders.SelectedItem is OrderDisplayRow row)
        {
            TxtSelectedMyOrderTitle.Text = $"Позиции заказа № {row.OrderNumber} ({row.StatusName}):";
            using var db = new GameStoreDbContext();
            var items = db.OrderPositions
                .Include(p => p.Game).ThenInclude(g => g!.Platform)
                .Where(p => p.IdOrder == row.IdOrder)
                .ToList();
            GridCustomerOrderItems.ItemsSource = items;
            if (items.Count > 0) GridCustomerOrderItems.SelectedIndex = 0;
        }
    }

    private void BtnDownloadMyReceipt_Click(object sender, RoutedEventArgs e)
    {
        if (GridCustomerOrders.SelectedItem is OrderDisplayRow row)
            ExportOrderReceiptDialog(row.IdOrder);
        else
            MessageBox.Show("Выберите заказ в таблице для скачивания PDF-чека.", "Выбор заказа", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnReviewFromOrder_Click(object sender, RoutedEventArgs e)
    {
        if (GridCustomerOrderItems.SelectedItem is OrderPosition pos)
        {
            var dlg = new GameReviewsWindow(pos.IdGame, _session) { Owner = this };
            dlg.ShowDialog();
            RefreshCatalog();
        }
        else
        {
            MessageBox.Show("Выберите видеоигру в нижней таблице состава заказа.", "Выбор игры", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ExportOrderReceiptDialog(int orderId)
    {
        using var db = new GameStoreDbContext();
        var order = db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Employee)
            .Include(o => o.OrderStatus)
            .Include(o => o.PaymentMethod)
            .FirstOrDefault(o => o.IdOrder == orderId);

        if (order == null) return;

        var positions = db.OrderPositions
            .Include(p => p.Game).ThenInclude(g => g!.Platform)
            .Where(p => p.IdOrder == orderId)
            .ToList();

        var sfd = new SaveFileDialog
        {
            Title = "Сохранить PDF-чек заказа",
            Filter = "PDF документ (*.pdf)|*.pdf",
            FileName = $"Чек_{order.OrderNumber}.pdf"
        };

        if (sfd.ShowDialog() == true)
        {
            PdfExportService.GenerateOrderReceiptPdf(order, positions, sfd.FileName);
            MessageBox.Show($"Электронный чек заказа успешно сохранён:\n{sfd.FileName}", "PDF-чек сформирован", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // =====================================================================
    // 4. ОБРАБОТКА ЗАКАЗОВ МЕНЕДЖЕРОМ
    // =====================================================================
    public void RefreshManagerOrders()
    {
        using var db = new GameStoreDbContext();
        if (CmbOrderStatusFilter.ItemsSource == null)
        {
            var filterList = new List<OrderStatus> { new() { IdOrderStatus = 0, StatusName = "Все статусы заказов" } };
            filterList.AddRange(db.OrderStatuses.OrderBy(s => s.IdOrderStatus).ToList());
            CmbOrderStatusFilter.ItemsSource = filterList;
            CmbOrderStatusFilter.DisplayMemberPath = "StatusName";
            CmbOrderStatusFilter.SelectedValuePath = "IdOrderStatus";
            CmbOrderStatusFilter.SelectedIndex = 0;

            CmbNewOrderStatus.ItemsSource = db.OrderStatuses.OrderBy(s => s.IdOrderStatus).ToList();
        }

        var query = db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Employee)
            .Include(o => o.OrderStatus)
            .Include(o => o.PaymentMethod)
            .AsQueryable();

        string search = TxtOrderSearch.Text.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.ToLower();
            query = query.Where(o => o.OrderNumber.ToLower().Contains(s) ||
                                     (o.Customer != null && o.Customer.FullName.ToLower().Contains(s)));
        }

        if (CmbOrderStatusFilter.SelectedValue is int stId && stId > 0)
            query = query.Where(o => o.IdOrderStatus == stId);

        var rows = query
            .OrderByDescending(o => o.OrderDate)
            .AsEnumerable()
            .Select(o => new OrderDisplayRow
            {
                IdOrder = o.IdOrder,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                CustomerName = o.Customer?.FullName ?? "",
                CustomerEmail = o.Customer?.Email ?? "",
                CustomerPhone = o.Customer?.Phone ?? "",
                ManagerName = o.Employee != null ? o.Employee.FullName : "Не назначен",
                IdStatus = o.IdOrderStatus,
                StatusName = o.OrderStatus?.StatusName ?? "",
                PaymentMethodName = o.PaymentMethod?.MethodName ?? "",
                TotalAmount = o.TotalAmount
            })
            .ToList();

        GridAllOrders.ItemsSource = rows;
        if (rows.Count > 0)
            GridAllOrders.SelectedIndex = 0;
        else
            GridAllOrderItems.ItemsSource = null;
    }

    private void ManagerOrderFilter_Changed(object sender, EventArgs e)
    {
        if (_isInitializing) return;
        RefreshManagerOrders();
    }

    private void BtnRefreshOrders_Click(object sender, RoutedEventArgs e) => RefreshManagerOrders();

    private void GridAllOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridAllOrders.SelectedItem is OrderDisplayRow row)
        {
            TxtManagerSelectedOrder.Text = $"Состав заказа № {row.OrderNumber} ({row.CustomerName}):";
            CmbNewOrderStatus.SelectedValue = row.IdStatus;

            using var db = new GameStoreDbContext();
            GridAllOrderItems.ItemsSource = db.OrderPositions
                .Include(p => p.Game).ThenInclude(g => g!.Platform)
                .Where(p => p.IdOrder == row.IdOrder)
                .ToList();
        }
    }

    private void BtnUpdateOrderStatus_Click(object sender, RoutedEventArgs e)
    {
        if (GridAllOrders.SelectedItem is not OrderDisplayRow row || CmbNewOrderStatus.SelectedValue is not int newStatusId)
        {
            MessageBox.Show("Выберите заказ и укажите новый статус.", "Обработка заказа", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        using var db = new GameStoreDbContext();
        var order = db.Orders
            .Include(o => o.OrderStatus)
            .Include(o => o.Positions)
            .FirstOrDefault(o => o.IdOrder == row.IdOrder);
        var targetStatus = db.OrderStatuses.FirstOrDefault(s => s.IdOrderStatus == newStatusId);

        if (order == null || targetStatus == null) return;

        string oldName = order.OrderStatus?.StatusName ?? "";
        string newName = targetStatus.StatusName;

        // Return stock if cancelling an active order
        if (oldName != "Отменен" && newName == "Отменен")
        {
            foreach (var pos in order.Positions)
            {
                var game = db.Games.FirstOrDefault(g => g.IdGame == pos.IdGame);
                if (game != null) game.StockQuantity += pos.Quantity;
            }
        }

        order.IdOrderStatus = newStatusId;
        if (_session.RoleType != UserRoleType.Customer)
            order.IdEmployee = _session.UserId;

        db.SaveChanges();
        RefreshManagerOrders();
        RefreshStock();
        RefreshAnalytics(logToDb: false);

        MessageBox.Show($"Статус заказа № {order.OrderNumber} изменён на «{newName}».", "Статус обновлён", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnManagerExportReceipt_Click(object sender, RoutedEventArgs e)
    {
        if (GridAllOrders.SelectedItem is OrderDisplayRow row)
            ExportOrderReceiptDialog(row.IdOrder);
    }

    // =====================================================================
    // 5. КОНТРОЛЬ ОСТАТКОВ НА СКЛАДЕ
    // =====================================================================
    public void RefreshStock()
    {
        using var db = new GameStoreDbContext();
        var all = db.Games
            .Include(g => g.Genre)
            .Include(g => g.Platform)
            .Include(g => g.Publisher)
            .OrderBy(g => g.StockQuantity)
            .ThenBy(g => g.Title)
            .AsEnumerable()
            .Select(g => new GameCatalogItem
            {
                IdGame = g.IdGame,
                Article = g.Article,
                Title = g.Title,
                GenreName = g.Genre?.Name ?? "",
                PlatformName = g.Platform?.Name ?? "",
                PublisherName = g.Publisher?.Name ?? "",
                Price = g.Price,
                StockQuantity = g.StockQuantity
            })
            .ToList();

        TxtStockTotalTitles.Text = all.Count.ToString();
        TxtStockTotalUnits.Text = $"{all.Sum(x => x.StockQuantity)} шт.";
        TxtStockLowCount.Text = $"{all.Count(x => x.StockQuantity <= 5)} поз.";

        var filtered = ChkLowStockOnly.IsChecked == true
            ? all.Where(x => x.StockQuantity <= 5).ToList()
            : all;

        GridStock.ItemsSource = filtered;
        if (filtered.Count > 0) GridStock.SelectedIndex = 0;
    }

    private void ChkLowStockOnly_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        RefreshStock();
    }

    private void BtnAddStock_Click(object sender, RoutedEventArgs e)
    {
        if (GridStock.SelectedItem is not GameCatalogItem item) return;
        if (!int.TryParse(TxtStockInput.Text.Trim(), out int addQty) || addQty <= 0)
        {
            MessageBox.Show("Укажите положительное целое количество для пополнения склада.", "Складской учёт", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new GameStoreDbContext();
        var game = db.Games.First(g => g.IdGame == item.IdGame);
        game.StockQuantity += addQty;
        db.SaveChanges();

        RefreshStock();
        RefreshCatalog();
        MessageBox.Show($"Остаток игры «{game.Title}» увеличен на {addQty} шт. Текущий остаток: {game.StockQuantity} шт.", "Поставка принята", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnSetExactStock_Click(object sender, RoutedEventArgs e)
    {
        if (GridStock.SelectedItem is not GameCatalogItem item) return;
        if (!int.TryParse(TxtStockInput.Text.Trim(), out int exactQty) || exactQty < 0)
        {
            MessageBox.Show("Укажите корректное неотрицательное количество.", "Складской учёт", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new GameStoreDbContext();
        var game = db.Games.First(g => g.IdGame == item.IdGame);
        game.StockQuantity = exactQty;
        db.SaveChanges();

        RefreshStock();
        RefreshCatalog();
    }

    // =====================================================================
    // 6. АДМИНИСТРИРОВАНИЕ КАТАЛОГА (CRUD ИГР)
    // =====================================================================
    public void RefreshAdminGames()
    {
        using var db = new GameStoreDbContext();
        var list = db.Games
            .Include(g => g.Genre)
            .Include(g => g.Platform)
            .Include(g => g.Publisher)
            .Include(g => g.Reviews)
            .OrderBy(g => g.IdGame)
            .AsEnumerable()
            .Select(g => new GameCatalogItem
            {
                IdGame = g.IdGame,
                Article = g.Article,
                Title = g.Title,
                GenreName = g.Genre?.Name ?? "",
                PlatformName = g.Platform?.Name ?? "",
                PublisherName = g.Publisher?.Name ?? "",
                AgeRating = g.AgeRating,
                Price = g.Price,
                StockQuantity = g.StockQuantity,
                AvgRating = g.Reviews.Count > 0 ? g.Reviews.Average(r => r.Rating) : 0,
                ReviewsCount = g.Reviews.Count
            })
            .ToList();

        GridAdminGames.ItemsSource = list;
        if (list.Count > 0) GridAdminGames.SelectedIndex = 0;
    }

    private void BtnAdminAddGame_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new GameEditWindow(null) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            RefreshAdminGames();
            RefreshCatalog();
            RefreshStock();
        }
    }

    private void BtnAdminEditGame_Click(object sender, RoutedEventArgs e)
    {
        if (GridAdminGames.SelectedItem is GameCatalogItem row)
        {
            var dlg = new GameEditWindow(row.IdGame) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                RefreshAdminGames();
                RefreshCatalog();
                RefreshStock();
            }
        }
    }

    private void BtnAdminDeleteGame_Click(object sender, RoutedEventArgs e)
    {
        if (GridAdminGames.SelectedItem is not GameCatalogItem row) return;

        using var db = new GameStoreDbContext();
        bool hasOrders = db.OrderPositions.Any(op => op.IdGame == row.IdGame);
        if (hasOrders)
        {
            MessageBox.Show(
                $"Удаление запрещено правилом ссылочной целостности (ON DELETE RESTRICT): видеоигра «{row.Title}» фигурирует в оформленных заказах.",
                "Контроль целостности БД",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Удалить игру «{row.Title}» из каталога?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            var game = db.Games.First(g => g.IdGame == row.IdGame);
            db.Games.Remove(game);
            db.SaveChanges();
            RefreshAdminGames();
            RefreshCatalog();
            RefreshStock();
        }
    }

    // =====================================================================
    // 7. ВЕДЕНИЕ СПРАВОЧНИКОВ-КЛАССИФИКАТОРОВ
    // =====================================================================
    public void RefreshDirectories()
    {
        using var db = new GameStoreDbContext();
        GridGenres.ItemsSource = db.Genres.OrderBy(g => g.IdGenre).ToList();
        GridPlatforms.ItemsSource = db.Platforms.OrderBy(p => p.IdPlatform).ToList();
        var countries = db.Countries.OrderBy(c => c.IdCountry).ToList();
        GridCountries.ItemsSource = countries;
        CmbPubCountry.ItemsSource = countries;
        if (countries.Count > 0 && CmbPubCountry.SelectedIndex < 0)
            CmbPubCountry.SelectedIndex = 0;
        GridPublishers.ItemsSource = db.Publishers.Include(p => p.Country).OrderBy(p => p.IdPublisher).ToList();

        LoadCatalogFilters();
    }

    private void GridGenres_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridGenres.SelectedItem is Genre g)
        {
            TxtGenreName.Text = g.Name;
            TxtGenreDesc.Text = g.Description ?? "";
        }
    }

    private void BtnAddGenre_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtGenreName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        if (db.Genres.Any(x => x.Name.ToLower() == name.ToLower()))
        {
            MessageBox.Show("Жанр с таким наименованием уже существует.", "Справочник жанров", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        db.Genres.Add(new Genre { Name = name, Description = TxtGenreDesc.Text.Trim() });
        db.SaveChanges();
        RefreshDirectories();
    }

    private void BtnUpdateGenre_Click(object sender, RoutedEventArgs e)
    {
        if (GridGenres.SelectedItem is not Genre sel) return;
        string name = TxtGenreName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        var entity = db.Genres.First(x => x.IdGenre == sel.IdGenre);
        entity.Name = name;
        entity.Description = TxtGenreDesc.Text.Trim();
        db.SaveChanges();
        RefreshDirectories();
        RefreshCatalog();
    }

    private void BtnDeleteGenre_Click(object sender, RoutedEventArgs e)
    {
        if (GridGenres.SelectedItem is not Genre sel) return;
        using var db = new GameStoreDbContext();
        if (db.Games.Any(g => g.IdGenre == sel.IdGenre))
        {
            MessageBox.Show("Невозможно удалить жанр, так как к нему привязаны игры в каталоге (ON DELETE RESTRICT).", "Ссылочная целостность", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        db.Genres.Remove(db.Genres.First(x => x.IdGenre == sel.IdGenre));
        db.SaveChanges();
        RefreshDirectories();
    }

    private void GridPlatforms_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridPlatforms.SelectedItem is Platform p)
        {
            TxtPlatformName.Text = p.Name;
            TxtPlatformDesc.Text = p.Description ?? "";
        }
    }

    private void BtnAddPlatform_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtPlatformName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        if (db.Platforms.Any(x => x.Name.ToLower() == name.ToLower())) return;
        db.Platforms.Add(new Platform { Name = name, Description = TxtPlatformDesc.Text.Trim() });
        db.SaveChanges();
        RefreshDirectories();
    }

    private void BtnUpdatePlatform_Click(object sender, RoutedEventArgs e)
    {
        if (GridPlatforms.SelectedItem is not Platform sel) return;
        string name = TxtPlatformName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        var entity = db.Platforms.First(x => x.IdPlatform == sel.IdPlatform);
        entity.Name = name;
        entity.Description = TxtPlatformDesc.Text.Trim();
        db.SaveChanges();
        RefreshDirectories();
        RefreshCatalog();
    }

    private void BtnDeletePlatform_Click(object sender, RoutedEventArgs e)
    {
        if (GridPlatforms.SelectedItem is not Platform sel) return;
        using var db = new GameStoreDbContext();
        if (db.Games.Any(g => g.IdPlatform == sel.IdPlatform))
        {
            MessageBox.Show("Невозможно удалить платформу, используемую в каталоге игр (ON DELETE RESTRICT).", "Ссылочная целостность", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        db.Platforms.Remove(db.Platforms.First(x => x.IdPlatform == sel.IdPlatform));
        db.SaveChanges();
        RefreshDirectories();
    }

    private void GridPublishers_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridPublishers.SelectedItem is Publisher pub)
        {
            TxtPubName.Text = pub.Name;
            TxtPubContact.Text = pub.ContactPerson ?? "";
            CmbPubCountry.SelectedValue = pub.IdCountry;
        }
    }

    private void BtnAddPublisher_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtPubName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) || CmbPubCountry.SelectedValue is not int cId) return;
        using var db = new GameStoreDbContext();
        db.Publishers.Add(new Publisher { Name = name, ContactPerson = TxtPubContact.Text.Trim(), IdCountry = cId });
        db.SaveChanges();
        RefreshDirectories();
    }

    private void BtnUpdatePublisher_Click(object sender, RoutedEventArgs e)
    {
        if (GridPublishers.SelectedItem is not Publisher sel || CmbPubCountry.SelectedValue is not int cId) return;
        string name = TxtPubName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        var entity = db.Publishers.First(x => x.IdPublisher == sel.IdPublisher);
        entity.Name = name;
        entity.ContactPerson = TxtPubContact.Text.Trim();
        entity.IdCountry = cId;
        db.SaveChanges();
        RefreshDirectories();
        RefreshCatalog();
    }

    private void BtnDeletePublisher_Click(object sender, RoutedEventArgs e)
    {
        if (GridPublishers.SelectedItem is not Publisher sel) return;
        using var db = new GameStoreDbContext();
        if (db.Games.Any(g => g.IdPublisher == sel.IdPublisher))
        {
            MessageBox.Show("Невозможно удалить издателя, у которого есть игры в каталоге (ON DELETE RESTRICT).", "Ссылочная целостность", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        db.Publishers.Remove(db.Publishers.First(x => x.IdPublisher == sel.IdPublisher));
        db.SaveChanges();
        RefreshDirectories();
    }

    private void GridCountries_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridCountries.SelectedItem is Country c)
            TxtCountryName.Text = c.Name;
    }

    private void BtnAddCountry_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtCountryName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        if (db.Countries.Any(c => c.Name.ToLower() == name.ToLower())) return;
        db.Countries.Add(new Country { Name = name });
        db.SaveChanges();
        RefreshDirectories();
    }

    private void BtnUpdateCountry_Click(object sender, RoutedEventArgs e)
    {
        if (GridCountries.SelectedItem is not Country sel) return;
        string name = TxtCountryName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        using var db = new GameStoreDbContext();
        var entity = db.Countries.First(x => x.IdCountry == sel.IdCountry);
        entity.Name = name;
        db.SaveChanges();
        RefreshDirectories();
    }

    private void BtnDeleteCountry_Click(object sender, RoutedEventArgs e)
    {
        if (GridCountries.SelectedItem is not Country sel) return;
        using var db = new GameStoreDbContext();
        if (db.Publishers.Any(p => p.IdCountry == sel.IdCountry))
        {
            MessageBox.Show("Невозможно удалить страну, связанную с издателями (ON DELETE RESTRICT).", "Ссылочная целостность", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        db.Countries.Remove(db.Countries.First(x => x.IdCountry == sel.IdCountry));
        db.SaveChanges();
        RefreshDirectories();
    }

    // =====================================================================
    // 8. УПРАВЛЕНИЕ СОТРУДНИКАМИ
    // =====================================================================
    public void RefreshEmployees()
    {
        using var db = new GameStoreDbContext();
        var list = db.Employees.Include(e => e.Role).OrderBy(e => e.IdEmployee).ToList();
        GridEmployees.ItemsSource = list;
        if (list.Count > 0) GridEmployees.SelectedIndex = 0;
    }

    private void BtnAddEmployee_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new EmployeeEditWindow(null) { Owner = this };
        if (dlg.ShowDialog() == true)
            RefreshEmployees();
    }

    private void BtnEditEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (GridEmployees.SelectedItem is Employee emp)
        {
            var dlg = new EmployeeEditWindow(emp.IdEmployee) { Owner = this };
            if (dlg.ShowDialog() == true)
                RefreshEmployees();
        }
    }

    private void BtnToggleBlockEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (GridEmployees.SelectedItem is not Employee emp) return;
        if (emp.IdEmployee == _session.UserId)
        {
            MessageBox.Show("Нельзя заблокировать собственную активную учётную запись администратора.", "Безопасность", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new GameStoreDbContext();
        var entity = db.Employees.First(x => x.IdEmployee == emp.IdEmployee);
        bool targetBlock = !entity.IsBlocked;
        entity.PasswordHash = SecurityService.ToggleBlockedHash(entity.PasswordHash, targetBlock);
        db.SaveChanges();

        RefreshEmployees();
        MessageBox.Show(
            targetBlock
                ? $"Учётная запись сотрудника «{entity.FullName}» заблокирована."
                : $"Доступ сотрудника «{entity.FullName}» восстановлен.",
            "Статус сотрудника",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // =====================================================================
    // 9. АНАЛИТИЧЕСКИЕ ОТЧЁТЫ И ЭКСПОРТ В PDF
    // =====================================================================
    public void RefreshAnalytics(bool logToDb)
    {
        DateTime from = (DpReportFrom.SelectedDate ?? new DateTime(2026, 1, 1)).Date;
        DateTime to = (DpReportTo.SelectedDate ?? DateTime.Now).Date.AddDays(1).AddSeconds(-1);

        using var db = new GameStoreDbContext();

        var ordersQuery = db.Orders
            .Include(o => o.OrderStatus)
            .Include(o => o.Positions).ThenInclude(p => p.Game).ThenInclude(g => g!.Genre)
            .Include(o => o.Positions).ThenInclude(p => p.Game).ThenInclude(g => g!.Platform)
            .Where(o => o.OrderDate >= from && o.OrderDate <= to &&
                        (o.OrderStatus == null || o.OrderStatus.StatusName != "Отменен"));

        if (_session.RoleType == UserRoleType.Manager)
            ordersQuery = ordersQuery.Where(o => o.IdEmployee == _session.UserId);

        var activeOrders = ordersQuery.ToList();
        var allPositions = activeOrders.SelectMany(o => o.Positions).ToList();
        var reviewsLookup = db.Reviews.ToList().GroupBy(r => r.IdGame)
            .ToDictionary(g => g.Key, g => g.Average(x => x.Rating));

        _lastTotalOrders = activeOrders.Count;
        _lastTotalCopies = allPositions.Sum(p => p.Quantity);
        _lastTotalRevenue = allPositions.Sum(p => p.Quantity * p.Price);
        decimal avgCheck = _lastTotalOrders > 0 ? _lastTotalRevenue / _lastTotalOrders : 0m;

        TxtKpiRevenue.Text = $"{_lastTotalRevenue:N2} ₽";
        TxtKpiOrders.Text = _lastTotalOrders.ToString();
        TxtKpiCopies.Text = $"{_lastTotalCopies} шт.";
        TxtKpiAvgCheck.Text = $"{avgCheck:N2} ₽";

        // 1. Popular Games
        var popRaw = allPositions
            .Where(p => p.Game != null)
            .GroupBy(p => p.Game!)
            .Select(g => new PopularGameReportRow
            {
                Article = g.Key.Article,
                Title = g.Key.Title,
                GenreName = g.Key.Genre?.Name ?? "",
                PlatformName = g.Key.Platform?.Name ?? "",
                CopiesSold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.Quantity * x.Price),
                AvgRating = reviewsLookup.TryGetValue(g.Key.IdGame, out double avg) ? avg : 0
            })
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.CopiesSold)
            .ToList();

        decimal maxRev = popRaw.Count > 0 ? popRaw.Max(x => x.Revenue) : 1m;
        for (int i = 0; i < popRaw.Count; i++)
        {
            popRaw[i].Rank = i + 1;
            popRaw[i].BarWidthPercent = maxRev > 0 ? (double)(popRaw[i].Revenue / maxRev * 100m) : 0;
        }
        _lastPopularRows = popRaw;
        GridReportPopular.ItemsSource = popRaw;

        // 2. Daily Sales
        _lastDailyRows = activeOrders
            .GroupBy(o => o.OrderDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new SalesByDayRow
            {
                DateLabel = g.Key.ToString("dd.MM.yyyy"),
                OrdersCount = g.Count(),
                CopiesSold = g.SelectMany(o => o.Positions).Sum(p => p.Quantity),
                Revenue = g.SelectMany(o => o.Positions).Sum(p => p.Quantity * p.Price)
            })
            .ToList();
        GridReportByDay.ItemsSource = _lastDailyRows;

        // 3. Genre & Platform Breakdown
        var catRows = new List<CategoryStatsRow>();
        var byGenre = allPositions.Where(p => p.Game?.Genre != null)
            .GroupBy(p => p.Game!.Genre!.Name)
            .OrderByDescending(g => g.Sum(x => x.Quantity * x.Price));
        foreach (var g in byGenre)
        {
            decimal rev = g.Sum(x => x.Quantity * x.Price);
            catRows.Add(new CategoryStatsRow
            {
                CategoryGroup = "Жанр видеоигр",
                CategoryName = g.Key,
                OrdersCount = g.Select(x => x.IdOrder).Distinct().Count(),
                CopiesSold = g.Sum(x => x.Quantity),
                Revenue = rev,
                SharePercent = _lastTotalRevenue > 0 ? (double)(rev / _lastTotalRevenue * 100m) : 0
            });
        }

        var byPlat = allPositions.Where(p => p.Game?.Platform != null)
            .GroupBy(p => p.Game!.Platform!.Name)
            .OrderByDescending(g => g.Sum(x => x.Quantity * x.Price));
        foreach (var p in byPlat)
        {
            decimal rev = p.Sum(x => x.Quantity * x.Price);
            catRows.Add(new CategoryStatsRow
            {
                CategoryGroup = "Игровая платформа",
                CategoryName = p.Key,
                OrdersCount = p.Select(x => x.IdOrder).Distinct().Count(),
                CopiesSold = p.Sum(x => x.Quantity),
                Revenue = rev,
                SharePercent = _lastTotalRevenue > 0 ? (double)(rev / _lastTotalRevenue * 100m) : 0
            });
        }
        GridReportCategories.ItemsSource = catRows;

        if (logToDb && _session.RoleType != UserRoleType.Customer)
        {
            string repName = _session.RoleType == UserRoleType.Manager
                ? $"Отчёт менеджера по заказам ({from:dd.MM.yyyy}–{to:dd.MM.yyyy})"
                : $"Сводный отчёт по продажам и выручке ({from:dd.MM.yyyy}–{to:dd.MM.yyyy})";

            db.Reports.Add(new ReportRecord
            {
                ReportType = repName,
                CreationDate = DateTime.Now,
                IdEmployee = _session.UserId
            });
            db.SaveChanges();
        }

        GridReportLog.ItemsSource = db.Reports
            .Include(r => r.Employee)
            .OrderByDescending(r => r.CreationDate)
            .ToList();
    }

    private void BtnGenerateReport_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalytics(logToDb: true);
        MessageBox.Show("Аналитический отчёт сформирован и зафиксирован в журнале БД (таблица reports).", "Отчёт сформирован", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnExportReportPdf_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalytics(logToDb: false);
        DateTime from = (DpReportFrom.SelectedDate ?? new DateTime(2026, 10, 1)).Date;
        DateTime to = (DpReportTo.SelectedDate ?? DateTime.Now).Date;

        var sfd = new SaveFileDialog
        {
            Title = "Экспорт аналитического отчёта в PDF",
            Filter = "PDF документ (*.pdf)|*.pdf",
            FileName = $"Отчет_продажи_{from:yyyyMMdd}_{to:yyyyMMdd}.pdf"
        };

        if (sfd.ShowDialog() == true)
        {
            string title = _session.RoleType == UserRoleType.Manager
                ? "Отчёт по обработанным заказам менеджера"
                : "Сводный отчёт по продажам, выручке и популярности видеоигр";

            PdfExportService.GenerateAnalyticsReportPdf(
                title,
                $"{from:dd.MM.yyyy} — {to:dd.MM.yyyy}",
                _session.FullName,
                _lastTotalOrders,
                _lastTotalCopies,
                _lastTotalRevenue,
                _lastPopularRows,
                _lastDailyRows,
                sfd.FileName);

            MessageBox.Show($"PDF-отчёт успешно сформирован и сохранён:\n{sfd.FileName}", "Экспорт завершён", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // =====================================================================
    // ВЫХОД ИЗ АККАУНТА
    // =====================================================================
    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        var login = new LoginWindow();
        login.Show();
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (Application.Current.Windows.Count == 0)
            Application.Current.Shutdown();
    }
}
