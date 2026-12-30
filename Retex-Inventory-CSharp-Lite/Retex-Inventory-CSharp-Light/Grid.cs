using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Retex
{
    internal partial class MainWindow
    {
        void ConfigureGrid()
        {
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            grid.DefaultCellStyle = new DataGridViewCellStyle {
                BackColor=Color.White, ForeColor=Ink, SelectionBackColor=Color.FromArgb(255,241,224),
                SelectionForeColor=Ink, Alignment=DataGridViewContentAlignment.MiddleCenter,
                WrapMode=DataGridViewTriState.True };
            grid.GridColor=Line;
            grid.EnableHeadersVisualStyles=false;
            var header=grid.ColumnHeadersDefaultCellStyle;
            header.Alignment=DataGridViewContentAlignment.MiddleCenter;
            header.SelectionBackColor=header.BackColor=Color.FromArgb(255,246,235);
            header.SelectionForeColor=header.ForeColor=Color.FromArgb(164,76,0);
            grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.CellDoubleClick += (s,e) => {
                if(e.RowIndex>=0 && Tab!=2) try { Run(Edit); } catch(Exception err){MessageBox.Show(err.Message);}
            };
            grid.CellFormatting += (s,e) => {
                if (Tab==0 && (e.ColumnIndex==2 || e.ColumnIndex==3) && e.Value is decimal) {
                    e.Value=((decimal)e.Value).ToString("0.###")+" "+grid.Rows[e.RowIndex].Cells[7].Value;
                    e.FormattingApplied=true;
                }
            };
            grid.CellPainting += PaintCell;
        }
        void PaintCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if(e.RowIndex<0 || Tab!=0 || (e.ColumnIndex!=0 && e.ColumnIndex!=4))return;
            e.Paint(e.ClipBounds,DataGridViewPaintParts.All);
            var g=e.Graphics;
            var state=g.Save();
            g.SetClip(e.ClipBounds,CombineMode.Intersect);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var rect=e.CellBounds;
            int cy=rect.Top+rect.Height/2;
            if(e.ColumnIndex==4){
                string status=Convert.ToString(e.Value);
                var color=status=="In stock"?Color.FromArgb(0,161,95):status=="Low stock"?Orange:Red;
                using(var brush=new SolidBrush(color)) g.FillEllipse(brush,rect.Right-P(24),cy-P(5),P(10),P(10));
            } else {
                g.TranslateTransform(rect.Left+P(13),cy-P(10));
                g.ScaleTransform(scale,scale);
                using(var pen=new Pen(Orange,1.6f)){
                    pen.LineJoin=LineJoin.Round;
                    g.DrawPolygon(pen,new Point[]{new Point(1,5),new Point(10,1),new Point(19,5),new Point(19,15),new Point(10,19),new Point(1,15)});
                    g.DrawLines(pen,new Point[]{new Point(1,5),new Point(10,9),new Point(19,5)});
                    g.DrawLine(pen,10,9,10,19);
                    g.DrawLine(pen,6,3,15,7);
                }
            }
            g.Restore(state);
            e.Handled=true;
        }
    }
}
