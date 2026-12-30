using System;
using System.IO;
using System.Windows.Forms;

namespace Retex
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool test = args.Length > 0 && args[0] == "--test";
            try
            {
                if (test)
                {
                    Tests.Run(args.Length > 1 ? args[1] : null);
                    return 0;
                }
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RetexArenaInventory");
                using (var store = new Store(folder))
                    Application.Run(new MainWindow(store));
                return 0;
            }
            catch (Exception e)
            {
                if (test)
                    Console.Error.WriteLine(e);
                else
                    MessageBox.Show("Unable to open inventory. Close other copies of Retex and check the data folder.\n\n" + e.Message, "Retex");
                return 1;
            }
        }
    }
}
