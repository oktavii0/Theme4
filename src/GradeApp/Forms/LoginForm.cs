using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using GradeApp.Core;

namespace GradeApp.Forms
{
    /// <summary>Экран входа: проверка логина и пароля через DAL.</summary>
    public class LoginForm : Form
    {
        private readonly TextBox _txtLogin = new TextBox { Left = 130, Top = 20, Width = 180 };
        private readonly TextBox _txtPassword = new TextBox { Left = 130, Top = 55, Width = 180, UseSystemPasswordChar = true };
        private readonly Database _db = new Database();

        public LoginForm()
        {
            Text = "Вход — Учёт успеваемости";
            Size = new System.Drawing.Size(360, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(new Label { Text = "Логин:", Left = 30, Top = 23, AutoSize = true });
            Controls.Add(_txtLogin);
            Controls.Add(new Label { Text = "Пароль:", Left = 30, Top = 58, AutoSize = true });
            Controls.Add(_txtPassword);
            var btn = new Button { Text = "Войти", Left = 130, Top = 95, Width = 180 };
            btn.Click += (s, e) => Login();
            AcceptButton = btn;
            Controls.Add(btn);
        }

        private void Login()
        {
            try
            {
                var user = _db.Authenticate(_txtLogin.Text.Trim(), _txtPassword.Text);
                if (user == null)
                {
                    MessageBox.Show("Неверный логин или пароль.", "Ошибка входа",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Hide();
                MessageBox.Show("Добро пожаловать, " + user.FullName + " (" + user.Role + ")");
                var main = new StudentsForm(user.Role);
                main.ShowDialog();
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных.\n" +
                    "Проверьте, что SQL Server запущен и строка подключения в App.config верна.\n\n" +
                    "Техническая информация: " + ex.Message,
                    "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Непредвиденная ошибка: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}