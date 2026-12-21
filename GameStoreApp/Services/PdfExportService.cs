using System;
using System.Collections.Generic;
using System.Linq;
using GameStoreApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GameStoreApp.Services;

public static class PdfExportService
{
    static PdfExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static void GenerateOrderReceiptPdf(Order order, List<OrderPosition> positions, string filePath)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(11).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("GAME STORE — ИНТЕРНЕТ-МАГАЗИН ВИДЕОИГР")
                                .FontSize(16).Bold().FontColor(Colors.Indigo.Darken3);
                            c.Item().Text("Программная система RU.TUSUR.2442082 • Кафедра АОИ ТУСУР")
                                .FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                        row.ConstantItem(180).AlignRight().Column(c =>
                        {
                            c.Item().Text($"ЧЕК ЗАКАЗА").FontSize(14).Bold().FontColor(Colors.Indigo.Medium);
                            c.Item().Text($"№ {order.OrderNumber}").FontSize(12).SemiBold();
                        });
                    });

                    col.Item().PaddingTop(10).LineHorizontal(1.5f).LineColor(Colors.Indigo.Lighten3);
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(14);

                    // Order Metadata Block
                    col.Item().Background(Colors.Grey.Lighten4).Padding(14).Column(info =>
                    {
                        info.Spacing(4);
                        info.Item().Text(t =>
                        {
                            t.Span("Дата и время оформления: ").SemiBold();
                            t.Span(order.OrderDate.ToString("dd.MM.yyyy HH:mm"));
                        });
                        info.Item().Text(t =>
                        {
                            t.Span("Покупатель: ").SemiBold();
                            t.Span(order.Customer != null ? $"{order.Customer.FullName} ({order.Customer.Email}, {order.Customer.Phone})" : "Клиент");
                        });
                        info.Item().Text(t =>
                        {
                            t.Span("Способ оплаты: ").SemiBold();
                            t.Span(order.PaymentMethod?.MethodName ?? "Банковская карта");
                        });
                        info.Item().Text(t =>
                        {
                            t.Span("Статус заказа: ").SemiBold();
                            t.Span(order.OrderStatus?.StatusName ?? "Новый").FontColor(Colors.Indigo.Darken2).SemiBold();
                        });
                        info.Item().Text(t =>
                        {
                            t.Span("Ответственный менеджер: ").SemiBold();
                            t.Span(order.Employee != null ? order.Employee.FullName : "Автоматическая обработка");
                        });
                    });

                    col.Item().Text("Спецификация приобретённых товаров").FontSize(13).Bold();

                    // Positions Table
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(32);
                            columns.ConstantColumn(80);
                            columns.RelativeColumn();
                            columns.ConstantColumn(95);
                            columns.ConstantColumn(50);
                            columns.ConstantColumn(95);
                        });

                        table.Header(header =>
                        {
                            IContainer HeaderStyle(IContainer c) => c.Background(Colors.Indigo.Darken3).Padding(6);

                            header.Cell().Element(HeaderStyle).AlignCenter().Text("№").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("Артикул").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("Наименование игры / Платформа").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).AlignRight().Text("Цена").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).AlignCenter().Text("Кол-во").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).AlignRight().Text("Сумма").FontColor(Colors.White).Bold();
                        });

                        int index = 1;
                        foreach (var pos in positions)
                        {
                            string bg = index % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                            IContainer CellStyle(IContainer c) => c.Background(bg).BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6);

                            string title = pos.Game != null
                                ? $"{pos.Game.Title} ({pos.Game.Platform?.Name ?? "PC"})"
                                : $"Товар #{pos.IdGame}";

                            table.Cell().Element(CellStyle).AlignCenter().Text(index.ToString());
                            table.Cell().Element(CellStyle).Text(pos.Game?.Article ?? "—").FontSize(9.5f);
                            table.Cell().Element(CellStyle).Text(title);
                            table.Cell().Element(CellStyle).AlignRight().Text($"{pos.Price:N2} ₽");
                            table.Cell().Element(CellStyle).AlignCenter().Text(pos.Quantity.ToString());
                            table.Cell().Element(CellStyle).AlignRight().Text($"{pos.LineTotal:N2} ₽").SemiBold();
                            index++;
                        }
                    });

                    // Total Block
                    col.Item().AlignRight().Width(250).Background(Colors.Indigo.Lighten5).Padding(12).Column(tot =>
                    {
                        tot.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Количество единиц:").FontSize(10);
                            r.ConstantItem(80).AlignRight().Text($"{positions.Sum(p => p.Quantity)} шт.").FontSize(10);
                        });
                        tot.Item().PaddingTop(4).Row(r =>
                        {
                            r.RelativeItem().Text("ИТОГО К ОПЛАТЕ:").Bold().FontSize(12).FontColor(Colors.Indigo.Darken3);
                            r.ConstantItem(100).AlignRight().Text($"{order.TotalAmount:N2} ₽").Bold().FontSize(12).FontColor(Colors.Indigo.Darken3);
                        });
                    });

                    col.Item().PaddingTop(14).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Text(
                        "Электронный кассовый документ сформирован автоматически в программной системе «Интернет-магазин видеоигр». " +
                        "Благодарим за покупку! Лицензионные ключи и сопроводительная документация доступны в личном кабинете клиента.")
                        .FontSize(9).FontColor(Colors.Grey.Darken2);
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("ПС «Интернет-магазин видеоигр» • Документ сформирован: ");
                    x.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));
                });
            });
        }).GeneratePdf(filePath);
    }

    public static void GenerateAnalyticsReportPdf(
        string reportTitle,
        string periodText,
        string authorName,
        int totalOrders,
        int totalCopies,
        decimal totalRevenue,
        List<PopularGameReportRow> popularGames,
        List<SalesByDayRow> salesByDay,
        string filePath)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10.5f).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Text("ПС «ИНТЕРНЕТ-МАГАЗИН ВИДЕОИГР» — АНАЛИТИЧЕСКИЙ ОТЧЁТ")
                        .FontSize(15).Bold().FontColor(Colors.Indigo.Darken3);
                    col.Item().Text($"{reportTitle} • Период: {periodText} • Сформировал: {authorName}")
                        .FontSize(9.5f).FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Colors.Indigo.Lighten3);
                });

                page.Content().PaddingVertical(14).Column(col =>
                {
                    col.Spacing(14);

                    // Summary KPIs
                    col.Item().Row(row =>
                    {
                        row.Spacing(10);
                        row.RelativeItem().Background(Colors.Indigo.Lighten5).Padding(10).Column(c =>
                        {
                            c.Item().Text("Общая выручка").FontSize(9).FontColor(Colors.Grey.Darken2);
                            c.Item().Text($"{totalRevenue:N2} ₽").FontSize(14).Bold().FontColor(Colors.Indigo.Darken3);
                        });
                        row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                        {
                            c.Item().Text("Оформлено заказов").FontSize(9).FontColor(Colors.Grey.Darken2);
                            c.Item().Text($"{totalOrders}").FontSize(14).Bold();
                        });
                        row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                        {
                            c.Item().Text("Продано копий игр").FontSize(9).FontColor(Colors.Grey.Darken2);
                            c.Item().Text($"{totalCopies} шт.").FontSize(14).Bold();
                        });
                    });

                    col.Item().Text("1. Топ продаваемых видеоигр за период").FontSize(12).Bold();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(28);
                            columns.RelativeColumn();
                            columns.ConstantColumn(85);
                            columns.ConstantColumn(85);
                            columns.ConstantColumn(55);
                            columns.ConstantColumn(90);
                        });

                        table.Header(h =>
                        {
                            IContainer HStyle(IContainer c) => c.Background(Colors.Indigo.Darken3).Padding(5);
                            h.Cell().Element(HStyle).AlignCenter().Text("#").FontColor(Colors.White).Bold();
                            h.Cell().Element(HStyle).Text("Игра").FontColor(Colors.White).Bold();
                            h.Cell().Element(HStyle).Text("Жанр").FontColor(Colors.White).Bold();
                            h.Cell().Element(HStyle).Text("Платформа").FontColor(Colors.White).Bold();
                            h.Cell().Element(HStyle).AlignCenter().Text("Продано").FontColor(Colors.White).Bold();
                            h.Cell().Element(HStyle).AlignRight().Text("Выручка").FontColor(Colors.White).Bold();
                        });

                        foreach (var g in popularGames)
                        {
                            IContainer CStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                            table.Cell().Element(CStyle).AlignCenter().Text(g.Rank.ToString());
                            table.Cell().Element(CStyle).Text(g.Title);
                            table.Cell().Element(CStyle).Text(g.GenreName).FontSize(9);
                            table.Cell().Element(CStyle).Text(g.PlatformName).FontSize(9);
                            table.Cell().Element(CStyle).AlignCenter().Text($"{g.CopiesSold} шт.");
                            table.Cell().Element(CStyle).AlignRight().Text(g.RevenueFormatted).SemiBold();
                        }
                    });

                    if (salesByDay.Any())
                    {
                        col.Item().PaddingTop(6).Text("2. Динамика продаж по датам").FontSize(12).Bold();
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.ConstantColumn(100);
                                columns.ConstantColumn(100);
                                columns.ConstantColumn(120);
                            });

                            table.Header(h =>
                            {
                                IContainer HStyle(IContainer c) => c.Background(Colors.Grey.Darken3).Padding(5);
                                h.Cell().Element(HStyle).Text("Дата").FontColor(Colors.White).Bold();
                                h.Cell().Element(HStyle).AlignCenter().Text("Заказов").FontColor(Colors.White).Bold();
                                h.Cell().Element(HStyle).AlignCenter().Text("Копий игр").FontColor(Colors.White).Bold();
                                h.Cell().Element(HStyle).AlignRight().Text("Выручка").FontColor(Colors.White).Bold();
                            });

                            foreach (var d in salesByDay)
                            {
                                IContainer CStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                                table.Cell().Element(CStyle).Text(d.DateLabel);
                                table.Cell().Element(CStyle).AlignCenter().Text(d.OrdersCount.ToString());
                                table.Cell().Element(CStyle).AlignCenter().Text(d.CopiesSold.ToString());
                                table.Cell().Element(CStyle).AlignRight().Text(d.RevenueFormatted).SemiBold();
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Стр. ");
                    t.CurrentPageNumber();
                    t.Span(" из ");
                    t.TotalPages();
                    t.Span($" • Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");
                });
            });
        }).GeneratePdf(filePath);
    }
}
