using System;
using System.Collections.Generic;
using System.Linq;
using GameStoreApp.Models;
using GameStoreApp.Services;
using Npgsql;

namespace GameStoreApp.Data;

public static class DbInitializer
{
    public static void EnsureInitialized()
    {
        using var db = new GameStoreDbContext();
        db.Database.EnsureCreated();
        SeedIfEmpty(db);
    }

    public static void DeployAndSeedPostgreSql(string targetConnString)
    {
        var builder = new NpgsqlConnectionStringBuilder(targetConnString);
        string targetDb = string.IsNullOrWhiteSpace(builder.Database) ? "gamestore_db" : builder.Database;

        // 1. Connect to 'postgres' database to create target database if it doesn't exist
        var adminBuilder = new NpgsqlConnectionStringBuilder(targetConnString)
        {
            Database = "postgres",
            Timeout = 5
        };
        using (var adminConn = new NpgsqlConnection(adminBuilder.ConnectionString))
        {
            adminConn.Open();
            using var checkCmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @db", adminConn);
            checkCmd.Parameters.AddWithValue("db", targetDb);
            var exists = checkCmd.ExecuteScalar();
            if (exists == null)
            {
                using var createCmd = new NpgsqlCommand($"CREATE DATABASE \"{targetDb.Replace("\"", "")}\"", adminConn);
                createCmd.ExecuteNonQuery();
            }
        }

        // 2. Ensure EF Core schema & seed data in target PostgreSQL database
        builder.Database = targetDb;
        using var pgContext = new GameStoreDbContext(true, builder.ConnectionString);
        pgContext.Database.EnsureCreated();
        SeedIfEmpty(pgContext);
    }

    public static void SeedIfEmpty(GameStoreDbContext db)
    {
        if (db.EmployeeRoles.Any())
            return;

        // 1. Roles
        var roleAdmin = new EmployeeRole { RoleName = "Администратор" };
        var roleManager = new EmployeeRole { RoleName = "Менеджер" };
        var roleSenior = new EmployeeRole { RoleName = "Старший менеджер" };
        db.EmployeeRoles.AddRange(roleAdmin, roleManager, roleSenior);
        db.SaveChanges();

        // 2. Statuses
        var stNew = new OrderStatus { StatusName = "Новый" };
        var stProc = new OrderStatus { StatusName = "В обработке" };
        var stPaid = new OrderStatus { StatusName = "Оплачен" };
        var stShip = new OrderStatus { StatusName = "Отправлен" };
        var stDone = new OrderStatus { StatusName = "Выполнен" };
        var stCancel = new OrderStatus { StatusName = "Отменен" };
        db.OrderStatuses.AddRange(stNew, stProc, stPaid, stShip, stDone, stCancel);

        // 3. Payment Methods
        var pmCard = new PaymentMethod { MethodName = "Банковская карта" };
        var pmSbp = new PaymentMethod { MethodName = "Система быстрых платежей (СБП)" };
        var pmWallet = new PaymentMethod { MethodName = "Электронный кошелек" };
        var pmCash = new PaymentMethod { MethodName = "При получении" };
        db.PaymentMethods.AddRange(pmCard, pmSbp, pmWallet, pmCash);

        // 4. Genres
        var gActionRpg = new Genre { Name = "Action/RPG", Description = "Ролевые игры с динамичной боевой системой в реальном времени" };
        var gShooter = new Genre { Name = "Shooter", Description = "Шутеры от первого и третьего лица с высокой динамикой боя" };
        var gStrategy = new Genre { Name = "Strategy", Description = "Пошаговые глобальные стратегии и стратегии в реальном времени (RTS)" };
        var gAdventure = new Genre { Name = "Adventure", Description = "Приключенческие игры с упором на сюжет и исследование открытого мира" };
        var gRacing = new Genre { Name = "Racing", Description = "Реалистичные автосимуляторы и аркадные гонки" };
        var gSports = new Genre { Name = "Sports", Description = "Спортивные симуляторы командных и индивидуальных видов спорта" };
        var gCrpg = new Genre { Name = "CRPG", Description = "Классические партийные ролевые игры с тактическими боями" };
        db.Genres.AddRange(gActionRpg, gShooter, gStrategy, gAdventure, gRacing, gSports, gCrpg);

        // 5. Platforms
        var plPc = new Platform { Name = "PC (Windows)", Description = "Персональные компьютеры под управлением ОС Windows 10/11" };
        var plPs5 = new Platform { Name = "PlayStation 5", Description = "Игровая консоль 9-го поколения от Sony Interactive Entertainment" };
        var plXbox = new Platform { Name = "Xbox Series X/S", Description = "Игровая консоль 9-го поколения от корпорации Microsoft" };
        var plSwitch = new Platform { Name = "Nintendo Switch", Description = "Гибридная портативно-стационарная консоль от компании Nintendo" };
        db.Platforms.AddRange(plPc, plPs5, plXbox, plSwitch);

        // 6. Countries
        var cJp = new Country { Name = "Япония" };
        var cUs = new Country { Name = "США" };
        var cPl = new Country { Name = "Польша" };
        var cFr = new Country { Name = "Франция" };
        var cRu = new Country { Name = "Россия" };
        var cBe = new Country { Name = "Бельгия" };
        db.Countries.AddRange(cJp, cUs, cPl, cFr, cRu, cBe);
        db.SaveChanges();

        // 7. Publishers
        var pubCdpr = new Publisher { Name = "CD Projekt Red", ContactPerson = "Марчин Ивинский", IdCountry = cPl.IdCountry };
        var pubFrom = new Publisher { Name = "FromSoftware", ContactPerson = "Хидэтака Миядзаки", IdCountry = cJp.IdCountry };
        var pubUbi = new Publisher { Name = "Ubisoft", ContactPerson = "Ив Гиймо", IdCountry = cFr.IdCountry };
        var pubEa = new Publisher { Name = "Electronic Arts", ContactPerson = "Эндрю Уилсон", IdCountry = cUs.IdCountry };
        var pubBeth = new Publisher { Name = "Bethesda Softworks", ContactPerson = "Тодд Говард", IdCountry = cUs.IdCountry };
        var pubMund = new Publisher { Name = "Mundfish", ContactPerson = "Роберт Багратуни", IdCountry = cRu.IdCountry };
        var pubLarian = new Publisher { Name = "Larian Studios", ContactPerson = "Свен Винке", IdCountry = cBe.IdCountry };
        db.Publishers.AddRange(pubCdpr, pubFrom, pubUbi, pubEa, pubBeth, pubMund, pubLarian);
        db.SaveChanges();

        // 8. Games (12 games)
        var games = new List<Game>
        {
            new() { Title = "Cyberpunk 2077: Ultimate Edition", Article = "GM-PC-001", Price = 3990m, AgeRating = "18+", StockQuantity = 24, IdGenre = gActionRpg.IdGenre, IdPlatform = plPc.IdPlatform, IdPublisher = pubCdpr.IdPublisher },
            new() { Title = "Ведьмак 3: Дикая Охота – Полное издание", Article = "GM-PS5-002", Price = 2490m, AgeRating = "18+", StockQuantity = 18, IdGenre = gActionRpg.IdGenre, IdPlatform = plPs5.IdPlatform, IdPublisher = pubCdpr.IdPublisher },
            new() { Title = "Elden Ring: Shadow of the Erdtree Edition", Article = "GM-PS5-003", Price = 4990m, AgeRating = "16+", StockQuantity = 15, IdGenre = gActionRpg.IdGenre, IdPlatform = plPs5.IdPlatform, IdPublisher = pubFrom.IdPublisher },
            new() { Title = "Atomic Heart: Золотое издание", Article = "GM-PC-004", Price = 3190m, AgeRating = "18+", StockQuantity = 30, IdGenre = gShooter.IdGenre, IdPlatform = plPc.IdPlatform, IdPublisher = pubMund.IdPublisher },
            new() { Title = "Baldur's Gate 3: Deluxe Edition", Article = "GM-PC-005", Price = 4490m, AgeRating = "18+", StockQuantity = 21, IdGenre = gCrpg.IdGenre, IdPlatform = plPc.IdPlatform, IdPublisher = pubLarian.IdPublisher },
            new() { Title = "DOOM Eternal: Deluxe Edition", Article = "GM-XBX-006", Price = 1990m, AgeRating = "18+", StockQuantity = 12, IdGenre = gShooter.IdGenre, IdPlatform = plXbox.IdPlatform, IdPublisher = pubBeth.IdPublisher },
            new() { Title = "Assassin's Creed Mirage", Article = "GM-PS5-007", Price = 3590m, AgeRating = "16+", StockQuantity = 9, IdGenre = gAdventure.IdGenre, IdPlatform = plPs5.IdPlatform, IdPublisher = pubUbi.IdPublisher },
            new() { Title = "EA SPORTS FC 25", Article = "GM-PS5-008", Price = 5490m, AgeRating = "0+", StockQuantity = 27, IdGenre = gSports.IdGenre, IdPlatform = plPs5.IdPlatform, IdPublisher = pubEa.IdPublisher },
            new() { Title = "Need for Speed Unbound", Article = "GM-XBX-009", Price = 2790m, AgeRating = "12+", StockQuantity = 3, IdGenre = gRacing.IdGenre, IdPlatform = plXbox.IdPlatform, IdPublisher = pubEa.IdPublisher },
            new() { Title = "Starfield: Constellation Edition", Article = "GM-PC-010", Price = 4290m, AgeRating = "16+", StockQuantity = 11, IdGenre = gActionRpg.IdGenre, IdPlatform = plPc.IdPlatform, IdPublisher = pubBeth.IdPublisher },
            new() { Title = "Mario + Rabbids Sparks of Hope", Article = "GM-NSW-011", Price = 3290m, AgeRating = "6+", StockQuantity = 8, IdGenre = gStrategy.IdGenre, IdPlatform = plSwitch.IdPlatform, IdPublisher = pubUbi.IdPublisher },
            new() { Title = "Armored Core VI: Fires of Rubicon", Article = "GM-PC-012", Price = 3690m, AgeRating = "12+", StockQuantity = 2, IdGenre = gShooter.IdGenre, IdPlatform = plPc.IdPlatform, IdPublisher = pubFrom.IdPublisher }
        };
        db.Games.AddRange(games);

        // 9. Employees
        string adminHash = SecurityService.HashPassword("admin123");
        string mgrHash = SecurityService.HashPassword("manager123");

        var empAdmin = new Employee { LastName = "Смирнов", FirstName = "Алексей", MiddleName = "Викторович", Email = "admin@gamestore.ru", PasswordHash = adminHash, IdRole = roleAdmin.IdRole };
        var empMgr1 = new Employee { LastName = "Козлова", FirstName = "Елена", MiddleName = "Сергеевна", Email = "manager@gamestore.ru", PasswordHash = mgrHash, IdRole = roleManager.IdRole };
        var empMgr2 = new Employee { LastName = "Петров", FirstName = "Дмитрий", MiddleName = "Андреевич", Email = "petrov@gamestore.ru", PasswordHash = mgrHash, IdRole = roleManager.IdRole };
        var empMgr3 = new Employee { LastName = "Волков", FirstName = "Игорь", MiddleName = "Олегович", Email = "volkov@gamestore.ru", PasswordHash = mgrHash, IdRole = roleSenior.IdRole };
        db.Employees.AddRange(empAdmin, empMgr1, empMgr2, empMgr3);

        // 10. Customers
        string cliHash = SecurityService.HashPassword("client123");
        var cust1 = new Customer { FullName = "Иванов Павел Сергеевич", BirthDate = new DateTime(1999, 5, 14), Email = "ivanov@mail.ru", Phone = "+7 (913) 820-45-12", PasswordHash = cliHash };
        var cust2 = new Customer { FullName = "Соколова Анна Дмитриевна", BirthDate = new DateTime(2002, 11, 3), Email = "sokolova@yandex.ru", Phone = "+7 (923) 411-78-90", PasswordHash = cliHash };
        var cust3 = new Customer { FullName = "Морозов Артём Николаевич", BirthDate = new DateTime(2004, 2, 21), Email = "morozov@gmail.com", Phone = "+7 (952) 184-33-67", PasswordHash = cliHash };
        var cust4 = new Customer { FullName = "Кузнецова Мария Игоревна", BirthDate = new DateTime(2001, 8, 19), Email = "kuznetsova@mail.ru", Phone = "+7 (903) 955-12-04", PasswordHash = cliHash };
        var cust5 = new Customer { FullName = "Лебедев Максим Денисович", BirthDate = new DateTime(1997, 12, 10), Email = "lebedev@inbox.ru", Phone = "+7 (960) 971-23-88", PasswordHash = cliHash };
        db.Customers.AddRange(cust1, cust2, cust3, cust4, cust5);
        db.SaveChanges();

        // 11. Orders
        var o1 = new Order { OrderNumber = "ORD-2026-0001", OrderDate = new DateTime(2026, 10, 15, 14, 20, 0), TotalAmount = 7180m, IdCustomer = cust1.IdCustomer, IdEmployee = empMgr1.IdEmployee, IdOrderStatus = stDone.IdOrderStatus, IdPaymentMethod = pmCard.IdPaymentMethod };
        var o2 = new Order { OrderNumber = "ORD-2026-0002", OrderDate = new DateTime(2026, 10, 28, 18, 5, 0), TotalAmount = 4990m, IdCustomer = cust2.IdCustomer, IdEmployee = empMgr1.IdEmployee, IdOrderStatus = stDone.IdOrderStatus, IdPaymentMethod = pmSbp.IdPaymentMethod };
        var o3 = new Order { OrderNumber = "ORD-2026-0003", OrderDate = new DateTime(2026, 11, 7, 11, 45, 0), TotalAmount = 6980m, IdCustomer = cust3.IdCustomer, IdEmployee = empMgr2.IdEmployee, IdOrderStatus = stDone.IdOrderStatus, IdPaymentMethod = pmCard.IdPaymentMethod };
        var o4 = new Order { OrderNumber = "ORD-2026-0004", OrderDate = new DateTime(2026, 11, 19, 16, 30, 0), TotalAmount = 5490m, IdCustomer = cust4.IdCustomer, IdEmployee = empMgr1.IdEmployee, IdOrderStatus = stShip.IdOrderStatus, IdPaymentMethod = pmSbp.IdPaymentMethod };
        var o5 = new Order { OrderNumber = "ORD-2026-0005", OrderDate = new DateTime(2026, 11, 29, 20, 10, 0), TotalAmount = 8470m, IdCustomer = cust1.IdCustomer, IdEmployee = empMgr2.IdEmployee, IdOrderStatus = stDone.IdOrderStatus, IdPaymentMethod = pmWallet.IdPaymentMethod };
        var o6 = new Order { OrderNumber = "ORD-2026-0006", OrderDate = new DateTime(2026, 12, 5, 13, 15, 0), TotalAmount = 3590m, IdCustomer = cust5.IdCustomer, IdEmployee = empMgr1.IdEmployee, IdOrderStatus = stProc.IdOrderStatus, IdPaymentMethod = pmCard.IdPaymentMethod };
        var o7 = new Order { OrderNumber = "ORD-2026-0007", OrderDate = new DateTime(2026, 12, 8, 17, 50, 0), TotalAmount = 6480m, IdCustomer = cust2.IdCustomer, IdEmployee = null, IdOrderStatus = stNew.IdOrderStatus, IdPaymentMethod = pmSbp.IdPaymentMethod };
        db.Orders.AddRange(o1, o2, o3, o4, o5, o6, o7);
        db.SaveChanges();

        // 12. Order Positions
        db.OrderPositions.AddRange(
            new OrderPosition { IdOrder = o1.IdOrder, IdGame = games[0].IdGame, Quantity = 1, Price = 3990m },
            new OrderPosition { IdOrder = o1.IdOrder, IdGame = games[3].IdGame, Quantity = 1, Price = 3190m },
            new OrderPosition { IdOrder = o2.IdOrder, IdGame = games[2].IdGame, Quantity = 1, Price = 4990m },
            new OrderPosition { IdOrder = o3.IdOrder, IdGame = games[1].IdGame, Quantity = 1, Price = 2490m },
            new OrderPosition { IdOrder = o3.IdOrder, IdGame = games[4].IdGame, Quantity = 1, Price = 4490m },
            new OrderPosition { IdOrder = o4.IdOrder, IdGame = games[7].IdGame, Quantity = 1, Price = 5490m },
            new OrderPosition { IdOrder = o5.IdOrder, IdGame = games[4].IdGame, Quantity = 1, Price = 4490m },
            new OrderPosition { IdOrder = o5.IdOrder, IdGame = games[5].IdGame, Quantity = 2, Price = 1990m },
            new OrderPosition { IdOrder = o6.IdOrder, IdGame = games[6].IdGame, Quantity = 1, Price = 3590m },
            new OrderPosition { IdOrder = o7.IdOrder, IdGame = games[3].IdGame, Quantity = 1, Price = 3190m },
            new OrderPosition { IdOrder = o7.IdOrder, IdGame = games[10].IdGame, Quantity = 1, Price = 3290m }
        );

        // 13. Reviews
        db.Reviews.AddRange(
            new Review { IdCustomer = cust1.IdCustomer, IdGame = games[0].IdGame, Rating = 5, ReviewText = "Потрясающая атмосфера Найт-Сити и отличное дополнение Phantom Liberty! Оптимизация на высоте.", ReviewDate = new DateTime(2026, 10, 18, 19, 40, 0) },
            new Review { IdCustomer = cust1.IdCustomer, IdGame = games[3].IdGame, Rating = 5, ReviewText = "Отличный отечественный шутер с уникальным визуальным стилем и саундтреком.", ReviewDate = new DateTime(2026, 10, 20, 21, 15, 0) },
            new Review { IdCustomer = cust2.IdCustomer, IdGame = games[2].IdGame, Rating = 5, ReviewText = "Шедевр от FromSoftware. Дополнение огромное, боссы сложные и запоминающиеся.", ReviewDate = new DateTime(2026, 11, 1, 15, 10, 0) },
            new Review { IdCustomer = cust3.IdCustomer, IdGame = games[4].IdGame, Rating = 5, ReviewText = "Лучшая партийная RPG десятилетия! Огромная вариативность диалогов и квестов.", ReviewDate = new DateTime(2026, 11, 12, 22, 5, 0) },
            new Review { IdCustomer = cust3.IdCustomer, IdGame = games[1].IdGame, Rating = 5, ReviewText = "Легендарная игра, на PS5 работает в 60 FPS с быстрыми загрузками.", ReviewDate = new DateTime(2026, 11, 14, 13, 50, 0) },
            new Review { IdCustomer = cust4.IdCustomer, IdGame = games[7].IdGame, Rating = 4, ReviewText = "Хороший футбольный симулятор, новый режим Rush очень увлекательный.", ReviewDate = new DateTime(2026, 11, 24, 18, 30, 0) },
            new Review { IdCustomer = cust1.IdCustomer, IdGame = games[5].IdGame, Rating = 4, ReviewText = "Ураганный экшен и отличный саундтрек, прошёл на одном дыхании.", ReviewDate = new DateTime(2026, 12, 2, 20, 0, 0) }
        );

        // 14. Reports
        db.Reports.AddRange(
            new ReportRecord { ReportType = "Отчет по продажам за октябрь 2026 г.", CreationDate = new DateTime(2026, 11, 1, 9, 30, 0), IdEmployee = empAdmin.IdEmployee },
            new ReportRecord { ReportType = "Отчет по популярности видеоигр (Топ-10)", CreationDate = new DateTime(2026, 11, 15, 14, 0, 0), IdEmployee = empAdmin.IdEmployee },
            new ReportRecord { ReportType = "Отчет по выручке за ноябрь 2026 г.", CreationDate = new DateTime(2026, 12, 1, 10, 15, 0), IdEmployee = empAdmin.IdEmployee },
            new ReportRecord { ReportType = "Отчет по обработанным заказам менеджера", CreationDate = new DateTime(2026, 12, 7, 16, 45, 0), IdEmployee = empMgr1.IdEmployee }
        );

        db.SaveChanges();
    }
}
