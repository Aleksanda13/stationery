using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Media;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using stationery2.Context;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace stationery2
{
    public partial class MainWindow : Window
    {
        private UserSession _session;
        public string UserName => _session.FullName;
        public string RoleName => _session.RoleName;

        public MainWindow()
        {
            InitializeComponent();
            _session = UserSession.Guest();
            InitWindow();
        }

        public MainWindow(UserSession session)
        {
            InitializeComponent();
            _session = session;
            InitWindow();
        }

        private void InitWindow()
        {
            DataContext = this;
            SetupRoleAcsess();
            SetupDiscountFilter();
            Opened += async (_, _) =>
            {
                await LoadProductAsync();
            };
        }
        private void SetupRoleAcsess()
        {
            AddProductButton.IsVisible = _session.IsAdmin;
            StatisticButton.IsVisible = _session.IsAdmin;
            OrdertButton.IsVisible = _session.IsAdmin;
        }
        private sealed class ProductDTO
        {
            public int ProductId { get; set; }
            public string Article { get; init; } = "";
            public string ProductName { get; init; } = "";
            public string Description { get; init; } = "";
            public string ManufacturerName { get; init; } = "";
            public decimal Cost { get; init; }
            public int CurrentDiscount { get; init; }
            public string PhotoPath { get; init; } = "";

            public Bitmap? ProductImage { get; init; }
            public IBrush CardBackground => CurrentDiscount > 15
                ? new SolidColorBrush(Color.Parse("#7fff00"))
                : Brushes.White;
            public bool HasDiscount => CurrentDiscount > 0;
            public decimal FinalCost => Cost * (1 - CurrentDiscount / 100m);
            public string CostText => $"{Cost:0.00} руб.";
            public string FinalCostText => $"{FinalCost:0.00} руб.";
            public string DiscountText => $"-{CurrentDiscount} %";
        }

        private void SetupDiscountFilter()
        {
            DiscountBox.ItemsSource = new List<string>
            {
                "Все",
                "0-9,99%",
                "10-14,99%",
                "15% и более"
            };
            DiscountBox.SelectedIndex = 0;
        }
        

        private Bitmap? LoadImage(string? imagePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(imagePath))
                {
                    var path = System.IO.Path.Combine(
                        AppContext.BaseDirectory,
                        "Images",
                        "Products",
                        imagePath
                        );
                    if (File.Exists(path))
                    {
                        return new Bitmap(path);
                    }
                }
            }
            catch { }
            try
            {
                var fallback = System.IO.Path.Combine(
                        AppContext.BaseDirectory,
                        "Images",
                        "Products",
                        "picture.png"
                        );
                if (File.Exists(fallback))
                {
                    return new Bitmap(fallback);
                }
            }
            catch { }

            return null;
        }
        private async Task LoadProductAsync()
        {
            if (ProductList is null || SortBox is null || DiscountBox is null || CountBox is null || SearchBox is null)
            { return; }

            var search = (SearchBox.Text ?? "").Trim().ToLower();
            bool sortAscending = SortBox.SelectedIndex == 0;
            var selectedDiscount = DiscountBox.SelectedItem?.ToString() ?? "Все";

            await using var db = new Stationery2Context();

            var query = db.Products
                        .AsNoTracking()
                        .Include(product => product.Manufacturer)
                        .AsQueryable();

            if (search.Length > 0)
            {
                query = query.Where(product =>
                    (product.ProductName ?? "").ToLower().Contains(search) ||
                    (product.Manufacturer != null &&
                     (product.Manufacturer.ManufacturerName ?? "").ToLower().Contains(search))
                );
            }
            if (selectedDiscount == "0-9,99%")
            {
                query = query.Where(product =>
                (product.CurrentDiscount >= 0 && product.CurrentDiscount < 10));
            }
            if (selectedDiscount == "10-14,99%")
            {
                query = query.Where(product =>
                (product.CurrentDiscount >= 10 && product.CurrentDiscount < 15));
            }
            if (selectedDiscount == "15% и более")
            {
                query = query.Where(product =>
                (product.CurrentDiscount >= 15));
            }

            query = sortAscending
                ? query.OrderBy(product => product.Cost * (1 - product.CurrentDiscount / 100m))
                : query.OrderByDescending(product => product.Cost * (1 - product.CurrentDiscount / 100m));

            var products = await query.ToListAsync();
            var totalCount = await db.Products.CountAsync();

            var list = products.Select(product => new ProductDTO
            {
                ProductId = product.ProductId,
                Article = product.Article,
                ProductName = product.ProductName,
                Description = string.IsNullOrWhiteSpace(product.Description)
                              ? "a"
                              : product.Description,
                ManufacturerName = product.Manufacturer.ManufacturerName,
                Cost = product.Cost,
                CurrentDiscount = product.CurrentDiscount,
                PhotoPath = product.ImagePath ?? "",
                ProductImage = LoadImage(product.ImagePath),

            }).ToList();
            ProductList.ItemsSource = list;
            CountBox.Text = $"{list.Count()} из {totalCount}";
        }

        private async void TextBox_TextChanged(object? sender, TextChangedEventArgs e)
        {
            await LoadProductAsync();
        }

        private async void ComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            await LoadProductAsync();
        }

        private async void ProductList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (!_session.IsAdmin)
            { return; }
            var selected = ProductList.SelectedItem as ProductDTO;
            if (selected == null)
                return;
            var window = new AddEditProductWindow(selected.ProductId);
            await window.ShowDialog(this);
            ProductList.SelectedItem = null;
            await LoadProductAsync();
        }
        private async void AddProduct_Click(object? sender, RoutedEventArgs e)
        {
            var window = new AddEditProductWindow();
            await window.ShowDialog(this);
            await LoadProductAsync();
        }
        private void Statistic_Click(object? sender, RoutedEventArgs e)
        {
            var window = new StatisticWindow();
            window.Show();
            Close();
        }
        private void Order_Click(object? sender, RoutedEventArgs e)
        {
            var window = new OrderWindow();
            window.Show();
            Close();
        }
        private void Logout_Click(object? sender, RoutedEventArgs e)
        {
            var login = new LoginWindow();
            login.Show();
            Close();
        }
    }
}