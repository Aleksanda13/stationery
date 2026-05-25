using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using MsBox.Avalonia.Enums;
using MsBox.Avalonia;
using System;
using stationery2.Context;
using Microsoft.EntityFrameworkCore;

namespace stationery2;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void Login_Click(object? sender, RoutedEventArgs e)
    {
        var login = (LoginBox.Text ?? "").Trim();
        var password = PasswordBox.Text ?? "";

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            await MessageBoxManager
               .GetMessageBoxStandard("Ошибка", "Введите логин и пароль", ButtonEnum.Ok)
               .ShowAsync();
            return;
        }
        try
        {
            await using var db = new Stationery2Context();

            var user = await db.Users
                        .AsNoTracking()
                        .Include(user => user.Role)
                        .FirstOrDefaultAsync(user => user.Login == login && user.Password == password);

            if (user != null)
            {
                var session = new UserSession(user);
                var window = new MainWindow(session);
                window.Show();
                Close();
                return;
            }
            await MessageBoxManager
                .GetMessageBoxStandard("Ошибка", "Неверный логин или пароль", ButtonEnum.Ok)
                .ShowAsync();
            return;
        }
        catch (Exception ex)
        {
            await MessageBoxManager
                .GetMessageBoxStandard("Ошибка", "Ошибка входа" + ex.Message, ButtonEnum.Ok)
                .ShowAsync();
            return;
        }
    }

    private void Guest_Click(object? sender, RoutedEventArgs e)
    {
        var window = new MainWindow();
        window.Show();
        Close();
    }
}