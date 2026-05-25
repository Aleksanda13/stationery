using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using stationery2.Context;
using System.Threading.Tasks;
using System;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace stationery2;

public partial class StatisticWindow : Window
{
    public StatisticWindow()
    {
        InitializeComponent();
        Opened += async (_, _) =>
        {
            await LoadStatisticsAsync();
        };
    }

    private async Task LoadStatisticsAsync()
    {
        try
        {
            await using var db = new Stationery2Context();

            var totalOrders = await db.Orders.CountAsync();

            var completedOrders = await db.Orders
                .Include(order => order.Status)
                .Where(order => order.Status != null &&
                                order.Status.StatusName == "Завершен")
                .CountAsync();

            var totalCost = totalOrders > 0
                ? await db.Orders.SumAsync(order => order.Cost)
                : 0;

            var averageCost = totalOrders > 0
                ? await db.Orders.AverageAsync(order => order.Cost)
                : 0;

            TotalOrdersText.Text = $"Всего заказов: {totalOrders}";
            CompletedOrdersText.Text = $"Завершённые заказы: {completedOrders}";
            TotalCostText.Text = $"Общая стоимость заказов: {totalCost:0.00} руб.";
            AverageCostText.Text = $"Средняя сумма заказа: {averageCost:0.00} руб.";
        }
        catch (Exception ex)
        {
            TotalOrdersText.Text = "Ошибка загрузки статистики";
        }
    }
}