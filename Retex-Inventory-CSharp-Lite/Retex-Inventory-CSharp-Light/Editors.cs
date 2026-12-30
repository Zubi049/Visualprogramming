using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Retex
{
    // Shared modal form with validation before closing.
    internal class Editor : Form
    {
        readonly FlowLayoutPanel fields = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14) };
        public Editor(string title)
        {
            Text = title;
            BackColor = Color.White;
            AutoScaleDimensions = new SizeF(96,96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10);
            ClientSize = new Size(510, 537);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            Controls.Add(fields);
        }
        public T Field<T>(string label, T control) where T : Control
        {
            if (label != "")
                fields.Controls.Add(new Label { Text = label, AutoSize = true });
            control.Width = 442;
            fields.Controls.Add(control);
            return control;
        }
        public TextBox Input(string label, string value = "")
        {
            return Field(label, new TextBox { Text = value, MaxLength = 100 });
        }
        public static NumericUpDown Number(decimal value, int digits)
        {
            return new NumericUpDown { DecimalPlaces = digits, Maximum = 1000000000000m, Value = value, ThousandsSeparator = true, Width = 115 };
        }
        public NumericUpDown Num(string label, decimal value = 0, int digits = 3)
        {
            return Field(label, Number(value, digits));
        }
        public static ComboBox Choices(IEnumerable<object> items)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
            c.Items.AddRange(items.ToArray());
            if (c.Items.Count > 0)
                c.SelectedIndex = 0;
            return c;
        }
        public bool Run(Form owner, Action submit)
        {
            using (this)
            {
                var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 55, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 4, 10, 4) };
                var save = MainWindow.ButtonFor("Save", delegate
                {
                    try
                    {
                        submit();
                        DialogResult = DialogResult.OK;
                    }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "Check entry"); }
                });
                var cancel = MainWindow.ButtonFor("Cancel", delegate
                {
                    DialogResult = DialogResult.Cancel;
                });
                cancel.BackColor = Color.White;
                cancel.ForeColor = Color.DimGray;
                bar.Controls.Add(save);
                bar.Controls.Add(cancel);
                Controls.Add(bar);
                AcceptButton = save;
                CancelButton = cancel;
                return ShowDialog(owner) == DialogResult.OK;
            }
        }
    }

    internal partial class MainWindow
    {
        void EditItem(Item old)
        {
            bool fresh = old == null;
            var x = old ?? new Item { id = Inventory.Key(), unit = "piece", category = "General" };
            var f = new Editor(fresh ? "Add stock item" : "Edit stock item");
            var name = f.Input("Item name", x.name);
            var code = f.Input("SKU / barcode", x.code);
            var category = f.Input("Category", x.category);
            var vendor = f.Input("Supplier", x.supplier);
            var unit = f.Input("Unit", x.unit);
            unit.ReadOnly = !fresh;
            var price = f.Num("Cost per unit (PKR)", x.cost / 100m, 2);
            var qty = f.Num(fresh ? "Opening quantity" : "On hand (use Move stock to change)", x.qty);
            qty.Enabled = fresh;
            var min = f.Num("Low stock at or below", x.minQty);
            f.Run(this, () => store.Update(d => d.SaveItem(new Item { id = x.id, name = name.Text.Trim(), code = code.Text.Trim(), category = category.Text.Trim(), supplier = vendor.Text.Trim(), unit = unit.Text.Trim(), qty = qty.Value, minQty = min.Value, cost = checked((long)Math.Round(price.Value * 100)) })));
        }
        void Adjust(Item x, int index)
        {
            var f = new Editor("Move stock · " + x.name);
            var type = f.Field("Movement", Editor.Choices(new[] { "Receive", "Issue", "Waste", "Set counted balance" }));
            type.SelectedIndex = index;
            var qty = f.Num("Quantity in " + x.unit + " · currently " + x.qty.ToString("0.###"));
            var note = f.Input("Reference or reason");
            f.Run(this, () => store.Update(d => d.Move(x.id, type.Text, qty.Value, note.Text.Trim())));
        }
        void EditRecipe(Recipe old)
        {
            Inventory.Require(Data.stock.Count > 0, "Add a stock item first.");
            var r = old ?? new Recipe { id = Inventory.Key(), recipe = new List<Ingredient>() };
            var f = new Editor("Menu & recipe");
            var name = f.Input("Menu name", r.name);
            var price = f.Num("Selling price (PKR)", r.priceMinor / 100m, 2);
            var list = f.Field("Stock used per serving · item and quantity", new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, MaximumSize = new Size(442, 0) });
            Action<Ingredient> add = p =>
            {
                var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
                var items = Editor.Choices(Data.stock);
                if (p != null)
                    items.SelectedItem = Data.Find(p.stockId);
                row.Controls.Add(items);
                row.Controls.Add(Editor.Number(p == null ? 1 : p.qty, 3));
                row.Controls.Add(ButtonFor("×", () => { list.Controls.Remove(row); row.Dispose(); }));
                list.Controls.Add(row);
            };
            if (old == null)
                add(null);
            else
            foreach (var part in r.recipe)
                add(part);
            f.Field("", ButtonFor("+ Add ingredient", () => add(null)));
            f.Run(this, () => store.Update(d =>
            {
                var parts = list.Controls.Cast<Control>().Select(row => new Ingredient { stockId = ((Item)((ComboBox)row.Controls[0]).SelectedItem).id, qty = ((NumericUpDown)row.Controls[1]).Value }).ToList();
                d.SaveRecipe(new Recipe { id = r.id, name = name.Text.Trim(), priceMinor = checked((long)Math.Round(price.Value * 100)), recipe = parts });
            }));
        }
        void Sell()
        {
            Inventory.Require(Data.menu.Count > 0, "Add a menu item and recipe first.");
            var f = new Editor("Record sale");
            var menu = f.Field("Menu item", Editor.Choices(Data.menu));
            if (Tab == 1 && grid.CurrentRow != null)
                menu.SelectedItem = Data.menu.First(x => x.id == Selected());
            var count = f.Num("Servings", 1, 0);
            count.Minimum = 1;
            count.Maximum = 100000000;
            var preview = f.Field("", new Label { Height = 48 });
            Action update = () =>
            {
                var r = (Recipe)menu.SelectedItem;
                preview.Text = Data.Available(r) + " available    ·    Total Rs " + (r.priceMinor * count.Value / 100m).ToString("N2");
            };
            menu.SelectedIndexChanged += delegate
            {
                update();
            };
            count.ValueChanged += delegate
            {
                update();
            };
            update();
            var note = f.Input("Reference");
            f.Run(this, () => store.Update(d => d.Sell(((Recipe)menu.SelectedItem).id, (int)count.Value, note.Text.Trim())));
        }
    }
}
