Retex Arena Cafe | C# Windows Forms inventory edition

RUN
Extract the whole archive. Open bin\Release\Retex Inventory.exe.
Keep Retex Inventory.exe.config beside it for per-monitor DPI support.
This unsigned build requires Windows with .NET Framework 4.8.
The interface is built directly in C# without a browser or web server.

BUILD
Open Retex.sln in Visual Studio with .NET desktop development and
the .NET Framework 4.8 targeting pack installed. Press F5.
Alternatively run Build.cmd on 64-bit Windows with the targeting pack.
No NuGet dependencies. Build.cmd rebuilds the Release executable.
Run Test.cmd after building. It uses an isolated temporary data folder.

CODE
Program.cs      Startup and data location
Inventory.cs    Data model, stock rules, JSON storage, backup and restore
MainWindow.cs   Table views, search, filtering, CSV reports and actions
Dashboard.cs    Adaptive layout, navigation and stock actions
Grid.cs         Native table, quantity display, icons and status markers
Editors.cs      Programmatic WinForms dialogs for items, recipes and sales
Tests.cs        Inventory, persistence and window smoke tests
logo.jpg and app.ico are embedded during compilation.

USAGE
Add stock in the Stock view. Enter costs in PKR per unit. Units are fixed
after creation. Select a row first. Inward receives stock. Transfer out issues stock.
Adjustment sets the counted balance. Wastage deducts damaged goods.
Reorder level changes the warning threshold. Show details reveals costs,
SKU, supplier and value. Open File for CSV export, backup or restore.
Menu & recipes links each product to quantities consumed per sale.
For a packaged item use one ingredient with quantity 1.
Record sale deducts stock. Void selected sale in History reverses it.
CSV exports the current filtered table. Backup saves the entire inventory.

This edition covers single-user local inventory and sales. The original
website, online bookings, staff authentication and cloud sync are separate.
It shares the previous desktop edition's local records. Back up before
switching editions and close the old program before starting this one.
%LOCALAPPDATA%\RetexArenaInventory\inventory.json
inventory.json.previous holds the preceding save only. Keep regular backups
elsewhere. Restore replaces the current records. Data files are unencrypted.

