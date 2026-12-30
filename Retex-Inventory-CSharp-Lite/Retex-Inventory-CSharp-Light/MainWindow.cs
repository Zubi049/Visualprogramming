using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Reflection;

namespace Retex
{
    internal partial class MainWindow : Form
    {
        readonly Store store;
        Inventory Data
        {
            get
            {
                return store.Data;
            }
        }
        readonly ComboBox tabs = Editor.Choices(new[] { "Stock", "Menu & recipes", "History" });
        int Tab
        {
            get
            {
                return tabs.SelectedIndex;
            }
        }
        readonly ComboBox filter = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        readonly TextBox search = new TextBox { Width = 205 };
        string summaryText;
        readonly DataGridView grid = new DataGridView();
        bool busy;
        internal static Button ButtonFor(string text, Action run)
        {
            var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(0, 32), FlatStyle = FlatStyle.Flat, BackColor = Red, ForeColor = Color.White, UseMnemonic = false, Cursor = Cursors.Hand, Width = 38 };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate
            {
                try
                {
                    run();
                }
                catch (Exception e) { MessageBox.Show(e.Message, "Retex Inventory"); }
            };
            return b;
        }
        void Run(Action a)
        {
            a();
            Setup();
        }
        void Setup()
        {
            busy = true;
            string previous = filter.Text;
            filter.Items.Clear();
            filter.Items.Add(Tab==2?"All activities":"All statuses");
            if (Tab == 0)
                filter.Items.AddRange(new[] { "In stock", "Low stock", "Out of stock" });
            else if (Tab == 1)
                filter.Items.AddRange(new[] { "Available", "Unavailable" });
            else
                filter.Items.AddRange(Data.log.Select(e => e.type).Distinct().ToArray());
            filter.SelectedIndex = Math.Max(0, filter.Items.IndexOf(previous));
            busy = false;
            RefreshRows();
        }
        void Edit()
        {
            var key = Selected();
            if (Tab == 0)
                EditItem(Data.Find(key));
            else
                EditRecipe(Data.menu.Single(x => x.id == key));
        }
        string Selected()
        {
            Inventory.Require(grid.CurrentRow != null, "Select a row first.");
            return (string)grid.CurrentRow.Tag;
        }
        bool Confirm(string text)
        {
            return MessageBox.Show(this, text, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
        void AddRow(string key, string status, params object[] values)
        {
            if (filter.SelectedIndex > 0 && filter.Text != status)
                return;
            if (string.Join(" ", values).IndexOf(search.Text.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
                return;
            var row = grid.Rows[grid.Rows.Add(values)];
            row.Tag = key;
        }
        void RefreshRows()
        {
            if (busy)
                return;
            var s = Data.stock;
            summaryText = string.Format("{0} items     ·     {1} low stock     ·     {2} out of stock     ·     Stock value   Rs {3:N2}", s.Count, s.Count(x => x.Status == "Low stock"), s.Count(x => x.qty == 0), s.Sum(x => Math.Round(x.cost * x.qty, 0, MidpointRounding.AwayFromZero)) / 100);
            grid.Columns.Clear();
            string labels = Tab == 0 ? "Item name|Item category|Quantity|Reorder level|Status|SKU|Supplier|Unit|Cost (PKR)|Value (PKR)" : Tab == 1 ? "Menu item|Ingredients per serving|Price (PKR)|Servings left|Status" : "Date|Activity|Item|Stock change|Note|Sales (PKR)";
            foreach (string label in labels.Split('|'))
            {
                var col = grid.Columns[grid.Columns.Add(label, label)];
                col.MinimumWidth = P(108);
                if (Tab==0 && col.Index>=5) col.Visible=expanded;
                if (Tab==0 && col.Index==0) {
                    col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
                    col.DefaultCellStyle.Padding=new Padding(P(40),P(6),P(6),P(6));
                    col.FillWeight=125;
                    col.MinimumWidth=P(165);
                }
                if (Tab==0 && col.Index==4) col.MinimumWidth=P(144);
                if (label == "Ingredients per serving" || label == "Stock change")
                    col.FillWeight = 220;
            }
            if (Tab == 0)
            foreach (var x in s)
                AddRow(x.id, x.Status, x.name, x.category, x.qty, x.minQty, x.Status, x.code, x.supplier, x.unit, x.cost / 100m, Math.Round(x.cost * x.qty, 0, MidpointRounding.AwayFromZero) / 100m);
            if (Tab == 1)
            foreach (var r in Data.menu)
            {
                decimal n = Data.Available(r);
                string status = n > 0 ? "Available" : "Unavailable";
                AddRow(r.id, status, r.name, Data.Parts(r), r.priceMinor / 100m, n, status);
            }
            if (Tab == 2)
            foreach (var e in Data.log)
                AddRow(e.id, e.type, DateTime.Parse(e.date).ToLocalTime(), e.type + (e.voided ? " (voided)" : ""), e.name, string.Join(", ", e.changes.Select(p => p.name + " " + p.qty.ToString("+0.###;-0.###;0") + " " + p.unit)), e.note, e.amount / 100m);
            UpdateButtons();
        }
        static string Quote(object value)
        {
            string text = Convert.ToString(value);
            if (value is string && text.TrimStart().Length > 0 && "=+-@".Contains(text.TrimStart()[0]))
                text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
        void Export(bool csv)
        {
            using (var dlg = new SaveFileDialog { Filter = csv ? "CSV report|*.csv" : "Retex inventory backup|*.json", FileName = "Retex-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                string report = null;
                if (csv)
                {
                    var lines = grid.Rows.Cast<DataGridViewRow>().Select(row => string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => Quote(c.Value))));
                    report = string.Join(",", grid.Columns.Cast<DataGridViewColumn>().Select(c => Quote(c.HeaderText))) + "\r\n" + string.Join("\r\n", lines);
                }
                store.Export(dlg.FileName, report);
            }
        }
        void Restore()
        {
            using (var dlg = new OpenFileDialog { Filter = "Retex inventory backup|*.json" })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && Confirm("Replace all current inventory, recipes and history with this backup?"))
                    store.Restore(dlg.FileName);
            }
        }
    }
}
