using System;
using System.Data;
using System.Windows.Forms;
using GradeApp.Core;

namespace GradeApp.Forms
{
    /// <summary>Экран оценок: просмотр всех оценок, выставление оценки, средний балл.</summary>
    public class GradesForm : Form
    {
        private readonly Database _db = new Database();
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };

        public GradesForm()
        {
            Text = "Оценки";
            Size = new System.Drawing.Size(760, 520);
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
            var btnSet = new Button { Text = "Выставить оценку", Width = 140 };
            btnSet.Click += (s, e) => SetGrade();
            var btnAvg = new Button { Text = "Средний балл", Width = 120 };
            btnAvg.Click += (s, e) =>
            {
                var dt = _db.GetAverageGrades();
                var sb = new System.Text.StringBuilder("Средний балл студентов:\n\n");
                foreach (DataRow r in dt.Rows)
                    sb.AppendLine(r["Student"] + ": " + Convert.ToDouble(r["AverageGrade"]).ToString("0.00"));
                MessageBox.Show(sb.ToString());
            };
            top.Controls.Add(btnSet);
            top.Controls.Add(btnAvg);
            Controls.Add(_grid);
            Controls.Add(top);
            Load += (s, e) =>
            {
                _grid.DataSource = _db.GetGradesFull();
                if (_grid.Columns.Contains("Id")) _grid.Columns["Id"].Visible = false;
            };
        }

        private void SetGrade()
        {
            var students = _db.GetStudents();
            var subjects = _db.GetSubjects();
            var cbSt = new ComboBox
            {
                Left = 120,
                Top = 15,
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = students,
                DisplayMember = "LastName",
                ValueMember = "Id"
            };
            var cbSub = new ComboBox
            {
                Left = 120,
                Top = 45,
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = subjects,
                DisplayMember = "Name",
                ValueMember = "Id"
            };
            var num = new NumericUpDown { Left = 120, Top = 75, Width = 80, Minimum = 2, Maximum = 5, Value = 5 };
            var dlg = new Form
            {
                Text = "Выставление оценки",
                Size = new System.Drawing.Size(360, 160),
                FormBorderStyle = FormBorderStyle.FixedDialog
            };
            dlg.Controls.Add(new Label { Text = "Студент:", Left = 20, Top = 18, AutoSize = true });
            dlg.Controls.Add(cbSt);
            dlg.Controls.Add(new Label { Text = "Предмет:", Left = 20, Top = 48, AutoSize = true });
            dlg.Controls.Add(cbSub);
            dlg.Controls.Add(new Label { Text = "Оценка:", Left = 20, Top = 78, AutoSize = true });
            dlg.Controls.Add(num);
            var ok = new Button { Text = "Сохранить", Left = 120, Top = 110, Width = 200 };
            ok.Click += (s, e) =>
            {
                try
                {
                    _db.SetGrade(Convert.ToInt32(cbSt.SelectedValue), Convert.ToInt32(cbSub.SelectedValue), (int)num.Value);
                    dlg.DialogResult = DialogResult.OK;
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            };
            dlg.Controls.Add(ok);
            dlg.AcceptButton = ok;
            if (dlg.ShowDialog() == DialogResult.OK)
                _grid.DataSource = _db.GetGradesFull();
        }
    }
}