using Microsoft.VisualBasic.ApplicationServices;
using NewsApp.Models;
using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System;
using System.Linq;

namespace NewsApp
{
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void RegisterUser_Click(object sender, RoutedEventArgs e)
        {
            string login = RegLogin.Text.Trim();
            string password = RegPassword.Password;
            string role = ((System.Windows.Controls.ComboBoxItem)RoleCombo.SelectedItem).Content.ToString();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Заполните все поля.");
                return;
            }

            using (var db = new AppDbContext())
            {
                if (db.Users.Any(u => u.Login == login))
                {
                    MessageBox.Show("Пользователь с таким логином уже существует.");
                    return;
                }

                var user = new NewsApp.Models.User
                {
                    Login = login,
                    Password = MainWindow.ComputeSha256(password),
                    Role = role
                };
                db.Users.Add(user);
                db.SaveChanges();

                MessageBox.Show("Регистрация успешна! Сейчас вы войдёте в систему.");

                var newsWindow = new NewsWindow(user);
                newsWindow.Show();
                this.Close();
            }
        }

        private void BackToLogin_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new MainWindow();
            loginWindow.Show();
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (Application.Current.Windows.Count == 0)
            {
                var loginWindow = new MainWindow();
                loginWindow.Show();
            }
        }
    }
}