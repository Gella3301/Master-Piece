using Kursovaya.Entities;
using System;
using System.Collections.Generic;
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

namespace Kursovaya
{
    /// <summary>
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            CheckFirstLaunch();
        }

        /// <summary>
        /// Метод, который выносит все поля для заполнения , если приложение запущено вперые
        /// </summary>
        private void CheckFirstLaunch()
        {
            using (var db = new AppDbContext())
            {
                db.Database.EnsureCreated();
                if (db.Users.FirstOrDefault() == null)
                {
                    // Первый запуск — показываем Email, дальше будет только пароль , чтобы пользователь не устал вводить его каждый раз
                    pnlEmail.Visibility = Visibility.Visible;
                    lblSubtitle.Text = "Создайте аккаунт для первого входа";
                    btnLogin.Content = "Зарегистрироваться";
                }
            }
        }
        /// <summary>
        /// Логика кнопки входа
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string password = txtLoginPassword.Password;

            if (string.IsNullOrEmpty(password))
            {
                lblError.Text = "Введите пароль";
                lblError.Visibility = Visibility.Visible;
                return;
            }

           

            using (var db = new AppDbContext())
            {
                var user = db.Users.FirstOrDefault();

                if (user == null)
                {
                    // РЕГИСТРАЦИЯ
                    string email = txtLoginEmail.Text.Trim();

                    if (string.IsNullOrEmpty(email))
                    {
                        lblError.Text = "Введите Email";
                        lblError.Visibility = Visibility.Visible;
                        return;
                    }

                    var newUser = new User
                    {
                        username = email.Split('@')[0], // Имя по умолчанию от пароля
                        email = email,
                        password = password
                    };

                    db.Users.Add(newUser);
                    db.SaveChanges();

                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    // ВХОД
                    if (user.password == password)
                    {
                        this.DialogResult = true;
                        
                    }
                    else
                    {
                        lblError.Text = "Неверный пароль. Попробуйте снова.";
                        lblError.Visibility = Visibility.Visible;
                    }
                }
            }
        }
    

    }
}
