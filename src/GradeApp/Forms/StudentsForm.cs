using System;
using System.Data;
using System.Windows.Forms;
using GradeApp.Core;

namespace GradeApp.Forms
{
    /// <summary>Экран списка студентов: CRUD-операции через модуль доступа к данным.</summary>
    public class StudentsForm : Form
    {
        private readonly Database _db = new Database();
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };
        private readonly ComboBox _cbGroup = new ComboBox { Left = 90, Top = 8, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };

        public StudentsForm(string role)
        {
            Text = "Учёт успеваемости — студенты (" + role + ")";
            Size = new System.Drawing.Size(760, 520);
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
            top.Controls.Add(new Label { Text = "Группа:", AutoSize = true, Padding = new System.Windows.Forms.Padding(0, 8, 0, 0) });
            top.Controls.Add(_cbGroup);
            var btnAll = new Button { Text = "Все", Width = 60 };
            btnAll.Click += (s, e) => { _cbGroup.SelectedIndex = -1; LoadStudents(null); };
            var btnAdd = new Button { Text = "Добавить", Width = 100 };
            btnAdd.Click += (s, e) => EditStudent(null);
            var btnEdit = new Button { Text = "Изменить", Width = 100 };
            btnEdit.Click += (s, e) => EditStudent(GetSelectedId());
            var btnDelete = new Button { Text = "Удалить", Width = 90 };
            btnDelete.Click += (s, e) => DeleteSelected();
            var btnGrades = new Button { Text = "Оценки", Width = 90 };
            btnGrades.Click += (s, e) => new GradesForm().ShowDialog();
            top.Controls.AddRange(new Control[] { btnAll, btnAdd, btnEdit, btnDelete, btnGrades });

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) =>
            {
                _cbGroup.DataSource = _db.GetGroups();
                _cbGroup.DisplayMember = "Name";
                _cbGroup.ValueMember = "Id";
                _cbGroup.SelectedIndexChanged += (o, a) =>
                    LoadStudents(_cbGroup.SelectedIndex >= 0 ? (int?)Convert.ToInt32(_cbGroup.SelectedValue) : null);
                LoadStudents(null);
            };
        }

        private void LoadStudents(int? groupId)
        {
            _grid.DataSource = _db.GetStudents(groupId);
            if (_grid.Columns.Contains("Id")) _grid.Columns["Id"].Visible = false;
            if (_grid.Columns.Contains("GroupId")) _grid.Columns["GroupId"].Visible = false;
        }

        private int? GetSelectedId()
        {
            if (_grid.CurrentRow == null) return null;
            var cell = _grid.CurrentRow.Cells["Id"];
            return cell.Value == null || cell.Value == DBNull.Value ? (int?)null : Convert.ToInt32(cell.Value);
        }

        private void EditStudent(int? id)
        {
            DataRow row = null;
            if (id.HasValue)
                foreach (DataRow r in _db.GetStudents().Rows)
                    if (Convert.ToInt32(r["Id"]) == id.Value) { row = r; break; }
            if (id.HasValue && row == null) return;

            var groups = _db.GetGroups();
            var cb = new ComboBox
            {
                Left = 120,
                Top = 70,
                Width = 160,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = groups,
                DisplayMember = "Name",
                ValueMember = "Id"
            };
            var ln = new TextBox { Left = 120, Top = 15, Width = 160 };
            var fn = new TextBox { Left = 120, Top = 42, Width = 160 };
            var bd = new DateTimePicker { Left = 120, Top = 100, Width = 160 };
            if (row != null)
            {
                ln.Text = row["LastName"].ToString();
                fn.Text = row["FirstName"].ToString();
                bd.Value = (DateTime)row["BirthDate"];
                cb.SelectedValue = Convert.ToInt32(row["GroupId"]);
            }
            var dlg = new Form
            {
                Text = id.HasValue ? "Изменение студента" : "Новый студент",
                Size = new System.Drawing.Size(330, 180),
                FormBorderStyle = FormBorderStyle.FixedDialog
            };
            dlg.Controls.Add(new Label { Text = "Фамилия:", Left = 20, Top = 18, AutoSize = true });
            dlg.Controls.Add(ln);
            dlg.Controls.Add(new Label { Text = "Имя:", Left = 20, Top = 45, AutoSize = true });
            dlg.Controls.Add(fn);
            dlg.Controls.Add(new Label { Text = "Группа:", Left = 20, Top = 73, AutoSize = true });
            dlg.Controls.Add(cb);
            dlg.Controls.Add(new Label { Text = "Дата рожд.:", Left = 20, Top = 103, AutoSize = true });
            dlg.Controls.Add(bd);
            var ok = new Button { Text = "Сохранить", Left = 120, Top = 130, Width = 160 };
            ok.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(ln.Text) || string.IsNullOrWhiteSpace(fn.Text))
                { MessageBox.Show("Заполните ФИО."); return; }
                try
                {
                    int gid = Convert.ToInt32(cb.SelectedValue);
                    if (id.HasValue) _db.UpdateStudent(id.Value, gid, ln.Text.Trim(), fn.Text.Trim(), bd.Value.Date);
                    else _db.AddStudent(gid, ln.Text.Trim(), fn.Text.Trim(), bd.Value.Date);
                    dlg.DialogResult = DialogResult.OK;
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            };
            dlg.Controls.Add(ok);
            dlg.AcceptButton = ok;
            if (dlg.ShowDialog() == DialogResult.OK)
                LoadStudents(_cbGroup.SelectedIndex >= 0 ? (int?)Convert.ToInt32(_cbGroup.SelectedValue) : null);
        }

        private void DeleteSelected()
        {
            int? id = GetSelectedId();
            if (!id.HasValue) return;
            if (MessageBox.Show("Удалить студента и его оценки?", "Подтверждение",
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            _db.DeleteStudent(id.Value);
            LoadStudents(null);
        }
    }
}