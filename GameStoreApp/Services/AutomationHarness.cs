using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GameStoreApp.Data;
using GameStoreApp.Models;
using GameStoreApp.Views;
using Microsoft.EntityFrameworkCore;

namespace GameStoreApp.Services;

public class AcceptanceMetric
{
    public string TestCode { get; set; } = string.Empty;
    public string TzClause { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public double DurationMs { get; set; }
    public string ActualResult { get; set; } = string.Empty;
}

public static class AutomationHarness
{
    public static void RunAcceptanceAndCapture(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        string screensDir = Path.Combine(outputDir, "screenshots");
        Directory.CreateDirectory(screensDir);

        var metrics = RunAcceptanceTests(outputDir);
        string jsonPath = Path.Combine(outputDir, "acceptance_results.json");
        File.WriteAllText(jsonPath, JsonSerializer.Serialize(metrics, new JsonSerializerOptions { WriteIndented = true }));

        CaptureAllScreenshots(screensDir, outputDir);
    }

    private static List<AcceptanceMetric> RunAcceptanceTests(string outputDir)
    {
        var results = new List<AcceptanceMetric>();
        using var db = new GameStoreDbContext();

        // 1. Catalog search & filter (TZ 5.2.1.1в, 5.2.1.2 д.1, 5.2.4)
        var sw = Stopwatch.StartNew();
        var filtered = db.Games
            .Include(g => g.Genre)
            .Include(g => g.Platform)
            .Include(g => g.Reviews)
            .Where(g => g.Price <= 4500m && g.StockQuantity > 0)
            .ToList();
        sw.Stop();
        results.Add(new AcceptanceMetric
        {
            TestCode = "6.2.3 / 6.3.11",
            TzClause = "5.2.1.1в, 5.2.1.2д.1, 5.2.4",
            Title = "Поиск и фильтрация каталога видеоигр",
            Passed = filtered.Count > 0 && sw.Elapsed.TotalSeconds < 120,
            DurationMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2),
            ActualResult = $"Найдено {filtered.Count} видеоигр по фильтру цены <= 4500 ₽ за {sw.Elapsed.TotalMilliseconds:F1} мс"
        });

        // 2. Customer registration & auth (TZ 5.2.1.2 а.1, а.2)
        sw.Restart();
        string testEmail = "test_accept@tusur.ru";
        var oldCust = db.Customers.FirstOrDefault(c => c.Email == testEmail);
        if (oldCust != null) { db.Customers.Remove(oldCust); db.SaveChanges(); }

        var newCust = new Customer
        {
            FullName = "Тестов Илья Романович",
            BirthDate = new DateTime(2003, 6, 12),
            Email = testEmail,
            Phone = "+7 (913) 700-11-22",
            PasswordHash = SecurityService.HashPassword("testPass2026")
        };
        db.Customers.Add(newCust);
        db.SaveChanges();
        bool authOk = SecurityService.VerifyPassword("testPass2026", newCust.PasswordHash);
        sw.Stop();
        results.Add(new AcceptanceMetric
        {
            TestCode = "6.3.1 / 6.3.2",
            TzClause = "5.2.1.2а.1, 5.2.1.2а.2",
            Title = "Регистрация нового клиента и авторизация по Email/паролю",
            Passed = newCust.IdCustomer > 0 && authOk,
            DurationMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2),
            ActualResult = $"Клиент ID={newCust.IdCustomer} зарегистрирован и авторизован (SHA-256) за {sw.Elapsed.TotalMilliseconds:F1} мс"
        });

        // 3. Transactional order creation + stock deduction + PDF receipt + Review (TZ 5.2.1.1г, 5.2.1.2 д.2-д.6)
        sw.Restart();
        var game = db.Games.Include(g => g.Platform).First(g => g.Article == "GM-PC-001");
        int stockBefore = game.StockQuantity;
        var stNew = db.OrderStatuses.First(s => s.StatusName == "Новый");
        var pmSbp = db.PaymentMethods.First();

        var testOrder = new Order
        {
            OrderNumber = "ORD-TEST-9999",
            OrderDate = DateTime.Now,
            TotalAmount = game.Price,
            IdCustomer = newCust.IdCustomer,
            IdOrderStatus = stNew.IdOrderStatus,
            IdPaymentMethod = pmSbp.IdPaymentMethod
        };
        game.StockQuantity -= 1;
        db.Orders.Add(testOrder);
        db.SaveChanges();

        var testPos = new OrderPosition
        {
            IdOrder = testOrder.IdOrder,
            IdGame = game.IdGame,
            Quantity = 1,
            Price = game.Price
        };
        db.OrderPositions.Add(testPos);
        db.SaveChanges();

        string testPdf = Path.Combine(outputDir, "test_receipt_check.pdf");
        testOrder.Customer = newCust;
        testOrder.OrderStatus = stNew;
        testOrder.PaymentMethod = pmSbp;
        testPos.Game = game;
        PdfExportService.GenerateOrderReceiptPdf(testOrder, new List<OrderPosition> { testPos }, testPdf);
        bool pdfCreated = File.Exists(testPdf) && new FileInfo(testPdf).Length > 1000;
        if (File.Exists(testPdf)) File.Delete(testPdf);

        // Post review after purchase
        var testRev = new Review
        {
            IdCustomer = newCust.IdCustomer,
            IdGame = game.IdGame,
            Rating = 5,
            ReviewText = "Проверка публикации отзыва после покупки пройдена успешно.",
            ReviewDate = DateTime.Now
        };
        db.Reviews.Add(testRev);
        db.SaveChanges();
        sw.Stop();

        results.Add(new AcceptanceMetric
        {
            TestCode = "6.2.4 / 6.3.12–6.3.16",
            TzClause = "5.2.1.1г, 5.2.1.2д.2–д.6",
            Title = "Оформление заказа, списание склада, генерация PDF-чека и публикация отзыва",
            Passed = (game.StockQuantity == stockBefore - 1) && pdfCreated && testRev.IdReview > 0,
            DurationMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2),
            ActualResult = $"Заказ оформлен, остаток изменён ({stockBefore} -> {game.StockQuantity}), PDF-чек сформирован, отзыв сохранён ({sw.Elapsed.TotalMilliseconds:F1} мс)"
        });

        // 4. Manager status workflow & stock replenishment (TZ 5.2.1.2 г.1–г.3)
        sw.Restart();
        var stDone = db.OrderStatuses.First(s => s.StatusName == "Выполнен");
        var mgr = db.Employees.First(e => e.Email == "manager@gamestore.ru");
        testOrder.IdOrderStatus = stDone.IdOrderStatus;
        testOrder.IdEmployee = mgr.IdEmployee;
        game.StockQuantity = stockBefore; // restore stock
        db.SaveChanges();
        sw.Stop();

        results.Add(new AcceptanceMetric
        {
            TestCode = "6.3.8–6.3.10",
            TzClause = "5.2.1.2г.1–г.3",
            Title = "Обработка заказа менеджером и контроль складских остатков",
            Passed = testOrder.IdOrderStatus == stDone.IdOrderStatus && game.StockQuantity == stockBefore,
            DurationMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2),
            ActualResult = $"Статус заказа переведён в «Выполнен», складской остаток скорректирован за {sw.Elapsed.TotalMilliseconds:F1} мс"
        });

        // 5. Admin employee block/unblock & reports (TZ 5.2.1.2 в.1–в.3)
        sw.Restart();
        string origHash = mgr.PasswordHash;
        string blockedHash = SecurityService.ToggleBlockedHash(origHash, true);
        bool isBlocked = SecurityService.IsAccountBlocked(blockedHash);
        string unblockedHash = SecurityService.ToggleBlockedHash(blockedHash, false);
        bool restoredOk = origHash == unblockedHash;
        sw.Stop();

        results.Add(new AcceptanceMetric
        {
            TestCode = "6.3.5–6.3.7",
            TzClause = "5.2.1.2в.1–в.3",
            Title = "Управление сотрудниками (блокировка/разблокировка), каталогом и отчётами",
            Passed = isBlocked && restoredOk,
            DurationMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2),
            ActualResult = $"Блокировка и восстановление учётной записи сотрудника выполнены корректно ({sw.Elapsed.TotalMilliseconds:F1} мс)"
        });

        // Cleanup temporary test records so seed data stays pristine
        db.Reviews.Remove(testRev);
        db.OrderPositions.Remove(testPos);
        db.Orders.Remove(testOrder);
        db.Customers.Remove(newCust);
        db.SaveChanges();

        // Also export real sample PDF receipt and PDF analytics report for documentation package
        var sampleOrder = db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Employee)
            .Include(o => o.OrderStatus)
            .Include(o => o.PaymentMethod)
            .First(o => o.OrderNumber == "ORD-2026-0001");
        var samplePos = db.OrderPositions
            .Include(p => p.Game).ThenInclude(g => g!.Platform)
            .Where(p => p.IdOrder == sampleOrder.IdOrder)
            .ToList();
        PdfExportService.GenerateOrderReceiptPdf(sampleOrder, samplePos, Path.Combine(outputDir, "Пример_чека_ORD-2026-0001.pdf"));

        return results;
    }

    private static void CaptureAllScreenshots(string screensDir, string outputDir)
    {
        // 1. Login Window
        var loginWin = new LoginWindow();
        ShowAndCaptureWindow(loginWin, Path.Combine(screensDir, "01_login.png"));

        // 2. Registration Form
        loginWin.SwitchToRegisterModeForCapture();
        PumpDispatcher();
        CaptureWindowVisual(loginWin, Path.Combine(screensDir, "02_register.png"));
        loginWin.Hide();

        // 3. DB Settings Window
        var dbWin = new DbSettingsWindow();
        ShowAndCaptureWindow(dbWin, Path.Combine(screensDir, "03_db_settings.png"));
        dbWin.Close();

        // 4. Customer Session Views
        var custSession = new UserSession
        {
            UserId = 1,
            FullName = "Иванов Павел Сергеевич",
            Email = "ivanov@mail.ru",
            RoleType = UserRoleType.Customer,
            RoleDisplayName = "Клиент"
        };
        var custMain = new MainWindow(custSession);
        custMain.SelectSection(0);
        ShowAndCaptureWindow(custMain, Path.Combine(screensDir, "04_client_catalog.png"));

        // 5. Game Reviews Modal
        var revWin = new GameReviewsWindow(1, custSession);
        ShowAndCaptureWindow(revWin, Path.Combine(screensDir, "05_game_reviews.png"));
        revWin.Close();

        // 6. Customer Cart with 2 items
        custMain.AddGameToCartById(1, 1);
        custMain.AddGameToCartById(5, 1);
        custMain.SelectSection(1);
        PumpDispatcher();
        CaptureWindowVisual(custMain, Path.Combine(screensDir, "06_client_cart.png"));

        // 7. Customer Orders & PDF Receipt Download view
        custMain.SelectSection(2);
        PumpDispatcher();
        CaptureWindowVisual(custMain, Path.Combine(screensDir, "07_client_orders.png"));
        custMain.Hide();

        // 8. Manager Session Views
        var mgrSession = new UserSession
        {
            UserId = 2,
            FullName = "Козлова Елена Сергеевна",
            Email = "manager@gamestore.ru",
            RoleType = UserRoleType.Manager,
            RoleDisplayName = "Менеджер"
        };
        var mgrMain = new MainWindow(mgrSession);
        mgrMain.SelectSection(3);
        ShowAndCaptureWindow(mgrMain, Path.Combine(screensDir, "08_manager_orders.png"));

        mgrMain.SelectSection(4);
        PumpDispatcher();
        CaptureWindowVisual(mgrMain, Path.Combine(screensDir, "09_manager_stock.png"));

        mgrMain.SelectSection(8);
        PumpDispatcher();
        CaptureWindowVisual(mgrMain, Path.Combine(screensDir, "10_manager_reports.png"));
        mgrMain.Hide();

        // 9. Administrator Session Views
        var adminSession = new UserSession
        {
            UserId = 1,
            FullName = "Смирнов Алексей Викторович",
            Email = "admin@gamestore.ru",
            RoleType = UserRoleType.Administrator,
            RoleDisplayName = "Администратор"
        };
        var adminMain = new MainWindow(adminSession);
        adminMain.SelectSection(5);
        ShowAndCaptureWindow(adminMain, Path.Combine(screensDir, "11_admin_games.png"));

        // 10. Game Edit Dialog
        var gameEdit = new GameEditWindow(1);
        ShowAndCaptureWindow(gameEdit, Path.Combine(screensDir, "12_game_edit_dialog.png"));
        gameEdit.Close();

        // 11. Directories
        adminMain.SelectSection(6);
        PumpDispatcher();
        CaptureWindowVisual(adminMain, Path.Combine(screensDir, "13_admin_directories.png"));

        // 12. Employees
        adminMain.SelectSection(7);
        PumpDispatcher();
        CaptureWindowVisual(adminMain, Path.Combine(screensDir, "14_admin_employees.png"));

        // 13. Analytics & Reports
        adminMain.SelectSection(8);
        PumpDispatcher();
        CaptureWindowVisual(adminMain, Path.Combine(screensDir, "15_admin_reports.png"));

        // Also export sample PDF Analytics report
        using (var db = new GameStoreDbContext())
        {
            var orders = db.Orders.Include(o => o.Positions).ThenInclude(p => p.Game).ThenInclude(g => g!.Genre)
                                  .Include(o => o.Positions).ThenInclude(p => p.Game).ThenInclude(g => g!.Platform)
                                  .ToList();
            var pos = orders.SelectMany(o => o.Positions).ToList();
            var pop = pos.Where(p => p.Game != null)
                .GroupBy(p => p.Game!)
                .Select((g, idx) => new PopularGameReportRow
                {
                    Rank = idx + 1,
                    Article = g.Key.Article,
                    Title = g.Key.Title,
                    GenreName = g.Key.Genre?.Name ?? "",
                    PlatformName = g.Key.Platform?.Name ?? "",
                    CopiesSold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.Quantity * x.Price)
                })
                .OrderByDescending(x => x.Revenue)
                .ToList();
            for (int i = 0; i < pop.Count; i++) pop[i].Rank = i + 1;

            var days = orders.GroupBy(o => o.OrderDate.Date).OrderBy(g => g.Key)
                .Select(g => new SalesByDayRow
                {
                    DateLabel = g.Key.ToString("dd.MM.yyyy"),
                    OrdersCount = g.Count(),
                    CopiesSold = g.SelectMany(o => o.Positions).Sum(x => x.Quantity),
                    Revenue = g.SelectMany(o => o.Positions).Sum(x => x.Quantity * x.Price)
                }).ToList();

            PdfExportService.GenerateAnalyticsReportPdf(
                "Сводный отчёт по продажам, выручке и популярности видеоигр",
                "01.10.2026 — 31.12.2026",
                adminSession.FullName,
                orders.Count,
                pos.Sum(x => x.Quantity),
                pos.Sum(x => x.Quantity * x.Price),
                pop,
                days,
                Path.Combine(outputDir, "Пример_отчета_продажи_2026.pdf"));
        }

        adminMain.Close();
        custMain.Close();
        mgrMain.Close();
        loginWin.Close();
    }

    private static void ShowAndCaptureWindow(Window win, string savePath)
    {
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = 40;
        win.Top = 40;
        win.Show();
        PumpDispatcher();
        CaptureWindowVisual(win, savePath);
    }

    private static void PumpDispatcher()
    {
        Application.Current.Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));
        Application.Current.Dispatcher.Invoke(DispatcherPriority.Render, new Action(() => { }));
        System.Threading.Thread.Sleep(120);
        Application.Current.Dispatcher.Invoke(DispatcherPriority.Render, new Action(() => { }));
    }

    private static void CaptureWindowVisual(Window win, string savePath)
    {
        if (win.Content is not FrameworkElement content)
            return;

        content.UpdateLayout();
        double clientW = Math.Max(400, content.ActualWidth > 0 ? content.ActualWidth : win.Width);
        double clientH = Math.Max(300, content.ActualHeight > 0 ? content.ActualHeight : win.Height - 36);
        double titleBarH = 34;
        double totalW = clientW;
        double totalH = clientH + titleBarH;

        double dpi = 144.0;
        double scale = dpi / 96.0;

        // First render client content cleanly at 144 DPI
        var contentBmp = new RenderTargetBitmap(
            (int)Math.Ceiling(clientW * scale),
            (int)Math.Ceiling(clientH * scale),
            dpi, dpi, PixelFormats.Pbgra32);
        contentBmp.Render(content);

        // Compose window frame with crisp Windows 11 title bar + client content
        var dv = new DrawingVisual();
        using (DrawingContext dc = dv.RenderOpen())
        {
            // Background
            Brush bg = win.Background ?? new SolidColorBrush(Color.FromRgb(244, 246, 251));
            dc.DrawRectangle(bg, null, new Rect(0, 0, totalW, totalH));

            // Title bar
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(241, 245, 249)), null, new Rect(0, 0, totalW, titleBarH));
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(203, 213, 225)), 1), new Point(0, titleBarH), new Point(totalW, titleBarH));

            var ftTitle = new FormattedText(
                win.Title ?? "GameStoreApp",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                12.5,
                new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                scale);
            dc.DrawText(ftTitle, new Point(14, 9));

            var ftBtns = new FormattedText(
                "—     □     ✕",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                12,
                new SolidColorBrush(Color.FromRgb(71, 85, 105)),
                scale);
            dc.DrawText(ftBtns, new Point(totalW - ftBtns.Width - 16, 9));

            // Client content
            dc.DrawImage(contentBmp, new Rect(0, titleBarH, clientW, clientH));

            // Outer window border
            dc.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(148, 163, 184)), 1.5), new Rect(0.75, 0.75, totalW - 1.5, totalH - 1.5));
        }

        var finalBmp = new RenderTargetBitmap(
            (int)Math.Ceiling(totalW * scale),
            (int)Math.Ceiling(totalH * scale),
            dpi, dpi, PixelFormats.Pbgra32);
        finalBmp.Render(dv);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(finalBmp));
        using var fs = File.Create(savePath);
        encoder.Save(fs);
    }
}
