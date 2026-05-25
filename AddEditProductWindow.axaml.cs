using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Platform;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using stationery2.Models;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System;
using stationery2.Context;
using Microsoft.EntityFrameworkCore;

namespace stationery2;

public partial class AddEditProductWindow : Window
{
    private int? _productId;
    private string? _selectedImagePath;
    private string? _savedImageName;

    public AddEditProductWindow()
    {
        InitializeComponent();
        Init(null);
    }

    public AddEditProductWindow(int productId)
    {
        InitializeComponent();
        Init(productId);
    }

    private void Init(int? productId)
    {
        _productId = productId;

        Opened += async (_, _) =>
        {
            await LoadData();

            if (_productId.HasValue)
            {
                TitleText.Text = "Редактированиее";

                ProductIdLabel.IsVisible = true;
                ProductIdBox.IsVisible = true;
                DeleteButton.IsVisible = true;

                await LoadProduct(_productId.Value);
            }
            else
            {
                TitleText.Text = "Новый товар";

                PreviewImage.Source = LoadImage(null);

                QuantityBox.Text = "0";
                MaxDiscountBox.Text = "0";
                CurrentDiscountBox.Text = "0";
            }
        };
    }

    private async Task LoadData()
    {
        await using var db = new Stationery2Context();

        CategoryBox.ItemsSource = await db.Categories.ToListAsync();
        UnitBox.ItemsSource = await db.Units.ToListAsync();
        ManufacturerBox.ItemsSource = await db.Manufacturers.ToListAsync();
        SupplierBox.ItemsSource = await db.Suppliers.ToListAsync();

        CategoryBox.SelectedIndex = 0;
        UnitBox.SelectedIndex = 0;
        ManufacturerBox.SelectedIndex = 0;
        SupplierBox.SelectedIndex = 0;
    }

    private async Task LoadProduct(int id)
    {
        await using var db = new Stationery2Context();

        var p = await db.Products.FirstAsync(x => x.ProductId == id);

        ProductIdBox.Text = p.ProductId.ToString();
        ArticleBox.Text = p.Article;
        NameBox.Text = p.ProductName;
        CostBox.Text = p.Cost.ToString();
        QuantityBox.Text = p.QuantityInStock.ToString();
        MaxDiscountBox.Text = p.MaxDiscount.ToString();
        CurrentDiscountBox.Text = p.CurrentDiscount.ToString();
        DescriptionBox.Text = p.Description;


        _savedImageName = p.ImagePath;
        ImageNameText.Text = p.ImagePath ?? "пикча";

        PreviewImage.Source = LoadImage(p.ImagePath);

        CategoryBox.SelectedItem = CategoryBox.Items.Cast<Category>()
            .FirstOrDefault(x => x.CategoryId == p.CategoryId);

        UnitBox.SelectedItem = UnitBox.Items.Cast<Unit>()
            .FirstOrDefault(x => x.UnitId == p.UnitId);

        ManufacturerBox.SelectedItem = ManufacturerBox.Items.Cast<Manufacturer>()
            .FirstOrDefault(x => x.ManufacturerId == p.ManufacturerId);

        SupplierBox.SelectedItem = SupplierBox.Items.Cast<Supplier>()
            .FirstOrDefault(x => x.SupplierId == p.SupplierId);
    }

       private async void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ArticleBox.Text) ||
            string.IsNullOrWhiteSpace(NameBox.Text))
        {
            await ShowError("Введите артикул и имя товара");
            return;
        }

        if (CategoryBox.SelectedItem == null ||
            UnitBox.SelectedItem == null ||
            ManufacturerBox.SelectedItem == null ||
            SupplierBox.SelectedItem == null)
        {
            await ShowError("Выберите все");
            return;
        }

        if (!decimal.TryParse(CostBox.Text, out var cost))
        {
            await ShowError("Введите корректную цену.");
            return;
        }

        if (!int.TryParse(QuantityBox.Text, out var quantity))
        {
            await ShowError("Введите корректное количество.");
            return;
        }

        if (!int.TryParse(MaxDiscountBox.Text, out var maxDiscount))
        {
            await ShowError("Введите корректную максимальную скидку.");
            return;
        }

        if (!int.TryParse(CurrentDiscountBox.Text, out var currentDiscount))
        {
            await ShowError("Введите корректную текущую скидку.");
            return;
        }

        if (cost < 0)
        {
            await ShowError("Цена не может быть отрицательной.");
            return;
        }

        if (quantity < 0)
        {
            await ShowError("Количество не может быть отрицательным.");
            return;
        }

        if (maxDiscount < 0 || maxDiscount > 100)
        {
            await ShowError("Максимальная скидка должна быть в диапазоне от 0 до 100.");
            return;
        }

        if (currentDiscount < 0 || currentDiscount > 100)
        {
            await ShowError("Текущая скидка должна быть в диапазоне от 0 до 100");
            return;
        }

        if (currentDiscount > maxDiscount)
        {
            await ShowError("Текущая скидка не может быть больше максимальной.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(_selectedImagePath))
        {
            var ext = Path.GetExtension(_selectedImagePath).ToLower();

            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
            {
                await ShowError("Допустимы только изображения форматов .png, .jpg и .jpeg.");
                return;
            }
        }

        try
        {
            await using var db = new Stationery2Context();

            string imageName = _savedImageName;

            if (!string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                imageName = await SaveImageAsync(_selectedImagePath);
            }

            Product p;

            if (_productId.HasValue)
            {
                p = await db.Products.FirstAsync(x => x.ProductId == _productId.Value);
            }
            else
            {
                p = new Product();
                db.Products.Add(p);
            }

            p.Article = ArticleBox.Text.Trim();
            p.ProductName = NameBox.Text.Trim();
            p.CategoryId = ((Category)CategoryBox.SelectedItem).CategoryId;
            p.UnitId = ((Unit)UnitBox.SelectedItem).UnitId;
            p.ManufacturerId = ((Manufacturer)ManufacturerBox.SelectedItem).ManufacturerId;
            p.SupplierId = ((Supplier)SupplierBox.SelectedItem).SupplierId;
            p.Cost = cost;
            p.QuantityInStock = quantity;
            p.MaxDiscount = maxDiscount;
            p.CurrentDiscount = currentDiscount;
            p.Description = DescriptionBox.Text?.Trim();
            p.ImagePath = imageName;

            await db.SaveChangesAsync();

            Close();
        }
        catch (Exception ex)
        {
            await ShowError("Ошибка сохранения\n" + ex.Message);
        }
    }

    private async Task ShowError(string text)
    {
        await MessageBoxManager
            .GetMessageBoxStandard("Îøèáêà", text, ButtonEnum.Ok)
            .ShowAsync();
    }

    private async void Delete_Click(object? sender, RoutedEventArgs e)
    {
        if (!_productId.HasValue) return;

        await using var db = new Stationery2Context();

        var p = await db.Products.FirstAsync(x => x.ProductId == _productId.Value);
        db.Products.Remove(p);

        await db.SaveChangesAsync();

        Close();
    }

    private Bitmap? LoadImage(string? imagePath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                var path = Path.Combine(
                    AppContext.BaseDirectory,
                    "Images",
                    "Product",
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
            var fallback = Path.Combine(
                    AppContext.BaseDirectory,
                    "Images",
                    "Product",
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

    private async void ChooseImage_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выберите изображение",
            AllowMultiple = false,
        });
        var file = files.FirstOrDefault();
        if (file == null) { return; }

        _selectedImagePath = file.Path.LocalPath;
        PreviewImage.Source = new Bitmap(_selectedImagePath);
    }

    private async Task<string> SaveImageAsync(string source)
    {
        var folder = Path.Combine(
            AppContext.BaseDirectory,
            "Images",
            "Products");
        Directory.CreateDirectory(folder);

        var filename = $"{Guid.NewGuid()}{Path.GetExtension(source)}";
        var destination = Path.Combine(folder, filename);
        await using var input = File.OpenRead(source);
        await using var output = File.Create(destination);

        await input.CopyToAsync(output);
        return filename;
    }
    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}