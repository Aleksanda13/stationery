using stationery2.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace stationery2
{
    public class UserSession
    {
        public int UserId { get; }
        public int? RoleId { get; }
        public string RoleName { get; }
        public string FirstName { get; }
        public string LastName { get; }
        public string Patronymic { get; }
        public string FullName => $"{LastName} {FirstName} {Patronymic}";
        public string? Login { get; }
        public bool IsGuest { get; }
        public bool IsAdmin => RoleName == "Администратор";
        public bool IsManager => RoleName == "Менеджер";
        public bool IsClient => RoleName == "Клиент";

        public UserSession(User user)
        {
            UserId = user.UserId;
            RoleId = user.RoleId;
            RoleName = user.Role?.RoleName?.Trim() ?? "";
            LastName = user.LastName;
            FirstName = user.FirstName;
            Patronymic = user.Patronymic;

            Login = user.Login;

            IsGuest = false;
        }

        private UserSession()
        {
            UserId = 0;
            RoleId = null;
            RoleName = "Гость";
            LastName = "";
            FirstName = "Гость";
            Patronymic = "";
            Login = null;
            IsGuest = true;
        }

        public static UserSession Guest() => new UserSession();
    }
}
