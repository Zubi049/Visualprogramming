using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;

namespace Retex
{
    // Field names and integer paisa amounts match the original desktop backup format.
    public class Item
    {
        public string id, name, code, category, supplier, unit;
        public decimal qty, minQty;
        public long cost;
        [ScriptIgnore]
        public string Status
        {
            get
            {
                return qty == 0 ? "Out of stock" : qty <= minQty ? "Low stock" : "In stock";
            }
        }
        public override string ToString()
        {
            return name + " (" + unit + ")";
        }
    }
    public class Ingredient
    {
        public string stockId; public decimal qty;
    }
    public class Recipe
    {
        public string id, name;
        public long priceMinor;
        public List<Ingredient> recipe;
        public override string ToString()
        {
            return name + " · Rs " + (priceMinor / 100m).ToString("N2");
        }
    }
    public class Movement : Ingredient
    {
        public string name, unit;
    }
    public class Entry
    {
        public string id, date, name, type, note;
        public long amount;
        public bool voided;
        public List<Movement> changes;
    }
    public class Inventory
    {
        public int version;
        public List<Item> stock;
        public List<Recipe> menu;
        public List<Entry> log;
        public static Inventory Empty()
        {
            return new Inventory { version = 1, stock = new List<Item>(), menu = new List<Recipe>(), log = new List<Entry>() };
        }
        public static string Key()
        {
            return Guid.NewGuid().ToString("D");
        }
        public static void Require(bool valid, string reason)
        {
            if (!valid)
                throw new InvalidDataException(reason);
        }
        public Item Find(string key)
        {
            return stock.Single(x => x.id == key);
        }
        public string Parts(Recipe r)
        {
            return string.Join(", ", r.recipe.Select(p => p.qty.ToString("0.###") + " " + Find(p.stockId).unit + " " + Find(p.stockId).name));
        }
        public decimal Available(Recipe r)
        {
            return r.recipe.Min(p => Math.Floor(Find(p.stockId).qty / p.qty));
        }
        static bool Quantity(decimal q)
        {
            return q >= 0 && q <= 1000000000000m && Math.Round(q, 3) == q;
        }
        static bool Text(string s)
        {
            return !string.IsNullOrWhiteSpace(s);
        }
        public void Validate()
        {
            Require(version == 1 && stock != null && menu != null && log != null, "Select a Retex inventory backup.");
            var keys = new HashSet<string>();
            foreach (var key in stock.Select(x => x.id).Concat(menu.Select(x => x.id)).Concat(log.Select(x => x.id)))
                Require(Text(key) && keys.Add(key), "Duplicate or missing ID.");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in stock)
            {
                Require(Text(x.name) && names.Add(x.name), "Enter a unique stock name.");
                Require(string.IsNullOrEmpty(x.code) || codes.Add(x.code), "SKU already exists.");
                Require(Text(x.unit) && Quantity(x.qty) && Quantity(x.minQty) && x.cost >= 0 && x.cost <= 1000000000000L, "Check the unit, quantity and price.");
            }
            names.Clear();
            foreach (var x in menu)
            {
                Require(Text(x.name) && names.Add(x.name), "Enter a unique menu name.");
                Require(x.priceMinor >= 0 && x.priceMinor <= 1000000000000L && x.recipe != null && x.recipe.Count > 0, "Enter a valid price and at least one ingredient.");
                Require(x.recipe.Select(p => p.stockId).Distinct().Count() == x.recipe.Count, "Use each ingredient only once.");
                foreach (var p in x.recipe)
                    Require(stock.Any(i => i.id == p.stockId) && p.qty > 0 && Quantity(p.qty), "Check recipe quantities and stock items.");
            }
            foreach (var e in log)
            {
                DateTime date;
                Require(Text(e.name) && Text(e.type) && DateTime.TryParse(e.date, out date) && e.changes != null, "Invalid history entry.");
                foreach (var p in e.changes)
                {
                    Require(Text(p.name) && Text(p.unit) && Quantity(Math.Abs(p.qty)), "Invalid stock movement.");
                    if (e.type == "Sale" && !e.voided)
                        Require(p.qty < 0 && stock.Any(i => i.id == p.stockId), "Invalid sale reference.");
                }
            }
        }
        void Record(string type, string name, string note = "", long amount = 0, params Movement[] changes)
        {
            log.Insert(0, new Entry { id = Key(), date = DateTime.UtcNow.ToString("o"), name = name, type = type, note = note, amount = amount, changes = changes.ToList() });
        }
        Movement Change(Item x, decimal delta)
        {
            Require(x.qty + delta >= 0, "Insufficient stock for " + x.name);
            x.qty += delta;
            return new Movement { stockId = x.id, qty = delta, name = x.name, unit = x.unit };
        }
        public void SaveItem(Item x)
        {
            int n = stock.FindIndex(i => i.id == x.id);
            if (n < 0)
            {
                decimal opening = x.qty;
                x.qty = 0;
                stock.Add(x);
                Record("Opening", x.name, "", 0, Change(x, opening));
            }
            else
            {
                Require(stock[n].unit == x.unit && stock[n].qty == x.qty, "Use Move stock to adjust quantities.");
                stock[n] = x;
                Record("Edit", x.name);
            }
        }
        public void Move(string key, string type, decimal n, string note)
        {
            var x = Find(key);
            Require(n >= 0, "Enter a nonnegative quantity.");
            decimal delta = type == "Receive" ? n : type == "Set counted balance" ? n - x.qty : -n;
            Require(delta != 0, "Quantity has not changed.");
            Record(type, x.name, note, 0, Change(x, delta));
        }
        public void SaveRecipe(Recipe x)
        {
            int n = menu.FindIndex(i => i.id == x.id);
            if (n < 0)
                menu.Add(x);
            else
                menu[n] = x;
            Record("Recipe", x.name, Parts(x));
        }
        public void Sell(string key, int count, string note)
        {
            var r = menu.Single(x => x.id == key);
            Require(count > 0 && count <= Available(r), "Insufficient stock or invalid serving count.");
            long total = checked(r.priceMinor * count);
            Record("Sale", count + " × " + r.name, note, total, r.recipe.Select(p => Change(Find(p.stockId), -p.qty * count)).ToArray());
        }
        public void Void(string key)
        {
            var e = log.Single(x => x.id == key);
            Require(e.type == "Sale" && !e.voided, "Choose a sale that has not been voided.");
            // Reverse the actual deductions even when the recipe has since changed.
            Record("Void", e.name, "Reversed sale from " + e.date, -e.amount, e.changes.Select(p => Change(Find(p.stockId), -p.qty)).ToArray());
            e.voided = true;
        }
        public void Delete(string key)
        {
            var r = menu.FirstOrDefault(x => x.id == key);
            if (r != null)
            {
                menu.Remove(r);
                Record("Delete", r.name);
                return;
            }
            var x1 = Find(key);
            Require(x1.qty == 0 && !menu.Any(x => x.recipe.Any(p => p.stockId == key)) && !log.Any(e => e.type == "Sale" && !e.voided && e.changes.Any(p => p.stockId == key)), "Only empty items without recipes or active sales can be deleted.");
            stock.Remove(x1);
            Record("Delete", x1.name);
        }
    }

    public sealed class Store : IDisposable
    {
        readonly string path;
        readonly FileStream guard;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public Inventory Data
        {
            get; private set;
        }
        public Store(string folder)
        {
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "inventory.json");
            guard = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try
            {
                Data = File.Exists(path) ? Read(path) : Inventory.Empty();
            }
            catch { Dispose(); throw; }
        }
        Inventory Read(string file)
        {
            var data = json.Deserialize<Inventory>(File.ReadAllText(file));
            data.Validate();
            return data;
        }
        // Apply operations to a separate copy. Publish only after the replacement succeeds.
        public void Update(Action<Inventory> action)
        {
            var copy = json.Deserialize<Inventory>(json.Serialize(Data));
            action(copy);
            Commit(copy);
        }
        void Commit(Inventory data)
        {
            data.Validate();
            string tmp = path + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(data));
            using (var file = File.Create(tmp))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(tmp, path, path + ".previous");
            else
                File.Move(tmp, path);
            Data = data;
        }
        public void Restore(string file)
        {
            Commit(Read(file));
        }
        public void Export(string file, string csv = null)
        {
            Inventory.Require(!string.Equals(Path.GetFullPath(file), path, StringComparison.OrdinalIgnoreCase), "Choose a different file.");
            File.WriteAllText(file, csv ?? json.Serialize(Data), Encoding.UTF8);
        }
        public void Dispose()
        {
            guard.Dispose();
        }
    }
}
