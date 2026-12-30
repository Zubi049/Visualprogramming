using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Retex
{
    internal static class Tests
    {
        static void Check(bool value)
        {
            if (!value)
                throw new Exception("Inventory test failed.");
        }
        public static void Run(string legacy)
        {
            string root = Path.Combine(Path.GetTempPath(), "RetexTest-" + Inventory.Key());
            string backup = Path.Combine(root, "backup.json");
            using (var s = new Store(root))
            {
                if (legacy != null)
                {
                    s.Export(backup);
                    s.Restore(legacy);
                    Check(s.Data.stock.Count > 0);
                    s.Restore(backup);
                }
                s.Update(d => d.SaveItem(new Item { id = "item", unit = "piece", name = "Bun", qty = 10, cost = 1250, minQty = 2 }));
                s.Update(d => d.Move("item", "Receive", 5, "supplier"));
                s.Update(d => d.Move("item", "Issue", 5, "counter"));
                s.Update(d => d.SaveRecipe(new Recipe { id = "recipe", name = "Burger", priceMinor = 25000, recipe = new System.Collections.Generic.List<Ingredient> { new Ingredient { stockId = "item", qty = 2 } } }));
                s.Update(d => d.Sell("recipe", 4, ""));
                Check(s.Data.stock[0].Status == "Low stock" && s.Data.log[0].amount == 100000);
                bool rejected = false;
                try
                {
                    s.Update(d => d.Sell("recipe", 2, ""));
                }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected && s.Data.stock[0].qty == 2);
                s.Export(backup);
                s.Update(d => d.Void(d.log[0].id));
                Check(s.Data.stock[0].qty == 10);
                s.Restore(backup);
                Check(s.Data.stock[0].qty == 2);
                s.Update(d => { d.menu[0].recipe[0].qty = 1; d.Void(d.log[0].id); });
            }
            using (var s = new Store(root))
            {
                Check(s.Data.stock[0].qty == 10 && s.Data.log[0].type == "Void");
                using (var window = new MainWindow(s))
                    window.CheckViews();
            }
            foreach (string file in Directory.GetFiles(root))
                File.Delete(file);
            Directory.Delete(root);
        }
    }
    internal partial class MainWindow
    {
        internal void CheckViews()
        {
            ShowInTaskbar = false;
            Opacity = 0;
            Show();
            Inventory.Require(!grid.Columns[5].Visible, "Expected compact stock view.");
            details.PerformClick();
            Inventory.Require(grid.Columns[5].Visible, "Details were not displayed.");
            search.Text = "no matching item";
            Inventory.Require(grid.Rows.Count == 0 && empty.Visible, "Search failed.");
            search.Clear();
            filter.SelectedIndex = 1;
            Inventory.Require(grid.Rows.Count == 1, "Status filter failed.");
            filter.SelectedIndex = 0;
            for (int i = 0; i < 3; i++)
            {
                tabs.SelectedIndex = i;
                Application.DoEvents();
                Inventory.Require(grid.Rows.Count > 0, "No data displayed.");
            }
            Close();
        }
    }
}
