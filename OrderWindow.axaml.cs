using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using stationery2.Context;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace stationery2;

public partial class OrderWindow : Window
{
    public OrderWindow()
    {
        InitializeComponent();
        SetupCostFilter();

        Opened += async (_, _) =>
        {
            await LoadOrdersAsync();
        };
    }
    private sealed class OrderDTO
    {
        public int OrderId { get; init; }

        public string ClientName { get; init; } = "";

        public DateOnly CreateDate { get; init; }

        public DateOnly? EndDate { get; init; }

        public string StatusName { get; init; } = "";

        public decimal Cost { get; init; }

        public string CostText => $"{Cost:0.00} руб.";

        public string CreateDateText => CreateDate.ToString("dd.MM.yyyy");

        public string EndDateText =>
            EndDate.HasValue
            ? EndDate.Value.ToString("dd.MM.yyyy")
            : "-";
    }

    private void SetupCostFilter()
    {
        CostFilterBox.ItemsSource = new List<string>
    {
        "Все диапазоны",
        "До 1000",
        "1000-5000",
        "Более 5000"
    };

        CostFilterBox.SelectedIndex = 0;
    }

    private async Task LoadOrdersAsync()
    {
        var search = (SearchBox.Text ?? "").Trim().ToLower();

        bool sortNewFirst = SortBox.SelectedIndex == 0;

        var selectedCost =
            CostFilterBox.SelectedItem?.ToString()
            ?? "Все диапазоны";

        await using var db = new Stationery2Context();

        var query = db.Orders
            .AsNoTracking()
            .Include(order => order.Client)
            .Include(order => order.Status)
            .AsQueryable();

        if (search.Length > 0)
        {
            query = query.Where(order =>

                order.OrderId.ToString().Contains(search) ||
                (order.Client != null &&
                 (
                    (order.Client.LastName + " " +
                     order.Client.FirstName + " " +
                     order.Client.Patronymic
                    ).ToLower().Contains(search)
                 ))
            );
        }
        if (selectedCost == "До 1000")
        {
            query = query.Where(order => order.Cost < 1000);
        }
        else if (selectedCost == "1000-5000")
        {
            query = query.Where(order =>
                order.Cost >= 1000 &&
                order.Cost <= 5000);
        }
        else if (selectedCost == "Более 5000")
        {
            query = query.Where(order => order.Cost > 5000);
        }
        query = sortNewFirst
        ? query.OrderByDescending(order => order.CreateDate)
        : query.OrderBy(order => order.CreateDate);

        var orders = await query.ToListAsync();

        var list = orders.Select(order => new OrderDTO
        {
            OrderId = order.OrderId,

            ClientName =
                $"{order.Client.LastName} " +
                $"{order.Client.FirstName} " +
                $"{order.Client.Patronymic}",

            CreateDate = order.CreateDate,

            EndDate = order.EndDate,

            StatusName = order.Status.StatusName,

            Cost = order.Cost

        }).ToList();

        OrdersList.ItemsSource = list;

    }
    private async void SearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadOrdersAsync();
    }

    private async void ComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        await LoadOrdersAsync();
    }
    private void Logout_Click(object? sender, RoutedEventArgs e)
    {
        var login = new MainWindow();
        login.Show();
        Close();
    }
}