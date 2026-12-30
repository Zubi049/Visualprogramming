using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

namespace Retex
{
    internal partial class MainWindow
    {
        static readonly Color Red = Color.FromArgb(194, 37, 43);
        static readonly Color Orange = Color.FromArgb(235, 128, 19);
        static readonly Color Ink = Color.FromArgb(33, 32, 35);
        static readonly Color Line = Color.FromArgb(226, 224, 221);
        readonly Button[] nav = new Button[3];
        readonly Button[] moves = new Button[5];
        readonly Label cue = new Label { Text = "Search by item name, SKU or supplier", AutoSize = false, ForeColor = Color.DimGray, BackColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.IBeam };
        readonly Button add, edit, delete, file, sale, details;
        readonly ContextMenuStrip files = new ContextMenuStrip();
        readonly Label empty = new Label { TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.DimGray };
        bool expanded;
        float scale;
        int P(int n) { return (int)Math.Round(n * scale); }
        Font Face(int px, bool bold = false) { return new Font("Segoe UI", P(px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds(P(x), P(y), P(x+w)-P(x), P(y+h)-P(y));
        }
        Button Command(string title, Action run, bool filled = false)
        {
            Button b = ButtonFor(title, run);
            b.AutoSize = false;
            b.MinimumSize = Size.Empty;
            if (!filled)
            {
                b.BackColor = Color.White;
                b.ForeColor = Ink;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(255,242,232);
            }
            Controls.Add(b);
            return b;
        }
        public MainWindow(Store database)
        {
            store = database;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Retex Arena Cafe  |  Inventory Management System";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            DoubleBuffered = true;
            ResizeRedraw = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            ForeColor = Ink;
            string[] sections = { "Inventory", "Menu & recipes", "History" };
            for (int i = 0; i < nav.Length; i++)
            {
                int index = i;
                nav[i] = Command(sections[i], () => tabs.SelectedIndex = index);
            }
            sale = Command("Record sale", () => Run(Sell), true);
            file = Command("File  â–¾", () => files.Show(file, new Point(0, file.Height)));
            FileCommand("Export CSV", () => Export(true));
            FileCommand("Save backup", () => Export(false));
            FileCommand("Restore backup", () => Run(Restore));
            files.ItemClicked += (s,e) => files.Hide();
            add = Command("+  Add item", () => Run(() => { if(Tab == 0) EditItem(null); else EditRecipe(null); }), true);
            edit = Command("Edit", () => Run(Edit));
            delete = Command("Delete", () => Run(() => {
                string key = Selected();
                if (Confirm("Delete the selected entry?")) store.Update(d => d.Delete(key));
            }));
            details = Command("Show details", () => { expanded = !expanded; RefreshRows(); });
            string[] names = { "Inward", "Transfer out", "Adjustment", "Wastage", "Reorder level" };
            int[] order = { 0, 1, 3, 2 };
            for (int i=0; i<5; i++)
            {
                int index=i;
                moves[i] = Command(names[i], () => Run(() => {
                    if (Tab == 2) {
                        string key = Selected();
                        if (Confirm("Reverse this sale and return its stock?")) store.Update(d => d.Void(key));
                    }
                    else if (index==4) Reorder(Data.Find(Selected()));
                    else Adjust(Data.Find(Selected()), order[index]);
                }), true);
            }
            search.BorderStyle=BorderStyle.None;
            search.AccessibleName="Search records";
            filter.AccessibleName="Filter by status";
            filter.FlatStyle=FlatStyle.Flat;
            cue.Click += delegate { search.Focus(); };
            search.GotFocus += delegate { cue.Visible=false; Arrange(); };
            search.LostFocus += delegate { cue.Visible=search.TextLength==0; Arrange(); };
            Controls.AddRange(new Control[]{ grid, search, cue, filter, empty });
            cue.BringToFront();
            cue.VisibleChanged += delegate { if(scale>0) Arrange(); };
            empty.BringToFront();
            ConfigureGrid();
            tabs.SelectedIndexChanged += delegate { busy=true; search.Clear(); filter.SelectedIndex=-1; Setup(); };
            search.TextChanged += delegate { cue.Visible=!search.Focused && search.TextLength==0; RefreshRows(); };
            filter.SelectedIndexChanged += delegate { RefreshRows(); };
            FormClosed += delegate { files.Dispose(); tabs.Dispose(); };
            SetScale(Fit(DeviceDpi));
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            Size=new Size(Math.Min(area.Width,P(1250)),Math.Min(area.Height,P(770)));
            Resize += delegate { Arrange(); };
            DpiChanged += (s,e) => { BeginInvoke(new Action(() => { SetScale(Fit(e.DeviceDpiNew)); RefreshRows(); })); };
            Setup();
        }
        void FileCommand(string title,Action action)
        {
            files.Items.Add(title,null,(s,e) => {
                try { action(); } catch(Exception err) { MessageBox.Show(this,err.Message,Text); }
            });
        }
        void Reorder(Item x)
        {
            var dialog = new Editor("Reorder level Â· "+x.name);
            var qty = dialog.Num("Low stock at or below (" + x.unit + ")", x.minQty);
            dialog.Run(this, () => store.Update(d => {
                var item = d.Find(x.id);
                item.minQty = qty.Value;
                d.SaveItem(item);
            }));
        }
        float Fit(int dpi)
        {
            var area=Screen.FromControl(this).WorkingArea;
            return Math.Min(dpi/96f, Math.Min((area.Width-20)/850f,(area.Height-48)/490f));
        }
        void SetScale(float factor)
        {
            scale=factor;
            MinimumSize = new Size(P(850),P(490));
            Font=Face(15);
            files.Font=Font;
            foreach(var b in Controls.OfType<Button>()) b.Font=Face(14,true);
            grid.ColumnHeadersDefaultCellStyle.Font=Face(15,true);
            grid.ColumnHeadersHeight=P(42);
            grid.RowTemplate.MinimumHeight=P(41);
            grid.DefaultCellStyle.Padding=new Padding(P(7),P(7),P(7),P(7));
            Arrange();
        }
        void Arrange()
        {
            if(scale<=0)return;
            int w=(int)(ClientSize.Width/scale), h=(int)(ClientSize.Height/scale);
            int left=w<1000?18:32, right=w-left;
            Place(nav[0],left,9,94,38);
            Place(nav[1],left+100,9,138,38);
            Place(nav[2],left+244,9,82,38);
            Place(file,right-198,10,72,35);
            Place(sale,right-116,10,116,35);
            Place(add,right-132,78,132,39);
            int width=Math.Min(124,(right-left-200)/5);
            for(int i=0;i<5;i++)
                Place(moves[i],right-(5-i)*width,147,width-1,36);
            if(Tab==2)Place(moves[0],right-180,147,180,36);
            Place(edit,right-284,79,62,36);
            Place(delete,right-220,79,78,36);
            Place(search,left+54,207,cue.Visible?1:right-left-272,25);
            search.Top=P(218)-search.Height/2;
            Place(cue,left+54,202,right-left-272,32);
            Place(filter,right-176,205,166,28);
            filter.Top=P(218)-filter.Height/2;
            Place(grid,left,248,right-left,Math.Max(110,h-305));
            Place(empty,left+5,303,right-left-10,Math.Max(42,h-375));
            Place(details,right-135,h-48,135,35);
            Invalidate();
        }
        void UpdateButtons()
        {
            for(int i=0;i<3;i++)nav[i].ForeColor=i==Tab?Red:Ink;
            for(int i=0;i<5;i++)moves[i].Visible=Tab==0||(i==0&&Tab==2);
            moves[0].Text=Tab==2?"Void selected sale":"Inward";
            add.Visible=edit.Visible=delete.Visible=Tab!=2;
            add.Text=Tab==0?"+  Add item":"+  Add recipe";
            details.Visible=Tab==0;
            details.Text=expanded?"Compact view":"Show details";
            details.ForeColor=Red;
            cue.Text=Tab==0?"Search by item name, SKU or supplier":Tab==1?"Search menu or ingredients":"Search activity history";
            bool any=grid.RowCount!=0;
            edit.Enabled=delete.Enabled=any;
            empty.Visible=!any;
            empty.Text=search.TextLength>0||filter.SelectedIndex>0?"No matching records. Try a different search or filter.":
                Tab==0?"No items yet. Choose + Add item to enter your opening stock.":Tab==1?"Choose + Add recipe to link ingredients to a menu item.":"Your stock movements and sales will appear here.";
            Arrange();
        }
        void LabelAt(Graphics g,string text,int x,int y,int w,int h,int size,Color color,bool bold=false)
        {
            using(var f=Face(size,bold))
                TextRenderer.DrawText(g,text,f,new Rectangle(P(x),P(y),P(w),P(h)),color,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(scale<=0)return;
            var g=e.Graphics;
            int w=(int)(ClientSize.Width/scale), h=(int)(ClientSize.Height/scale);
            int l=w<1000?18:32,r=w-l;
            using(var pen=new Pen(Line)) {
                g.DrawLine(pen,0,P(54),Width,P(54));
                g.DrawLine(pen,P(l),P(h-56),P(r),P(h-56));
                g.DrawRectangle(pen,P(r-188),P(196),P(188),P(44));
                pen.Color=search.Focused?Red:Line;
                g.DrawRectangle(pen,P(l),P(196),P(r-l-198),P(44));
                g.DrawLine(pen,P(l+43),P(204),P(l+43),P(232));
            }
            using(var red=new SolidBrush(Red)){
                g.FillRectangle(red,nav[Tab].Left,P(51),nav[Tab].Width,P(3));
                g.FillRectangle(red,0,ClientSize.Height-P(5),Width,P(5));
            }
            var state=g.Save();
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var gold=new SolidBrush(Orange))
            using(var red=new SolidBrush(Red))
            using(var p=new Pen(Red,2)){
                g.FillPie(gold,l+2,84,38,36,180,180);
                g.FillEllipse(red,l+18,77,6,6);
                g.FillRectangle(red,l,104,42,4);
                g.DrawArc(Pens.White,l+7,89,28,26,195,52);
                g.DrawEllipse(p,l+12,209,14,14);
                g.DrawLine(p,l+24,221,l+31,228);
                g.DrawLine(p,l,147,l+151,147);
                g.DrawArc(p,l+133,147,36,36,-90,180);
                g.DrawLine(p,l+151,183,l,183);
                g.FillRectangle(gold,l,146,5,38);
            }
            g.Restore(state);
            string title=Tab==0?"Inventory":Tab==1?"Menu":"Activity";
            int fs=w<910?23:w<1030?25:33;
            int tw;
            using(var font=Face(fs,true))tw=(int)Math.Ceiling(TextRenderer.MeasureText(g,title,font,Size.Empty,TextFormatFlags.NoPadding).Width/scale);
            LabelAt(g,title,l+55,65,tw+5,46,fs,Orange,true);
            LabelAt(g,Tab==0?"Management System":Tab==1?"& recipes":"history",l+64+tw,65,w-l*2-350-tw,46,fs,Ink,true);
            LabelAt(g,"Retex Arena Cafe",l+56,109,300,23,14,Color.DimGray);
            LabelAt(g,Tab==0?"Available items":Tab==1?"Menu items":"Records",l+15,147,108,36,14,Ink,true);
            int count=Tab==0?Data.stock.Count(x=>x.qty>0):Tab==1?Data.menu.Count:Data.log.Count;
            LabelAt(g,count.ToString(),l+125,147,40,36,count>999?12:15,Red,true);
            LabelAt(g,summaryText,l,h-52,r-l-140,42,14,Color.FromArgb(75,73,70));
        }
    }
}
