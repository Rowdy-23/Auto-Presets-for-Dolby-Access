// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Skin {
    internal static bool Night=true;
    internal static Color ColorOf(int n) { return Color.FromArgb(255,(n>>16)&255,(n>>8)&255,n&255); }
    internal static Color Pair(int dark,int light){ return ColorOf(Night?dark:light); }
    internal static Color Bg {get{return Pair(0x10141c,0xf2f5f9);}}
    internal static Color Panel {get{return Pair(0x191f2a,0xffffff);}}
    internal static Color Raised {get{return Pair(0x232b39,0xeaf0f6);}}
    internal static Color Line {get{return Pair(0x303948,0xd6deea);}}
    internal static Color Ink {get{return Pair(0xf2f6fb,0x152237);}}
    internal static Color Muted {get{return Pair(0xaab7cc,0x50617b);}}
    internal static Color Accent {get{return Pair(0x5be1bf,0x006c5c);}}
    internal static Color OnAccent {get{return Pair(0x072820,0xffffff);}}
    internal static Color Selected {get{return Pair(0x1c393b,0xdbf5ef);}}
    internal static Color SpatialMark(int i){return i==1?Accent:i==2?Mark(1):Muted;}
    internal static Color Mark(int p){
        switch(p){case 0:return Pair(0xc2a6ff,0x6734aa);case 1:return Pair(0x83c7ff,0x125d98);
          case 2:return Pair(0x60e5b3,0x006742);case 3:return Pair(0xffbf7a,0x9c5005);
          default:return Pair(0xefa9d3,0x952568);}
    }
    internal static bool Dark(string mode){
        if(mode!="system")return mode!="light";
        try{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0))==0;}
        catch{return true;}
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int val,int len);
    internal static void Caption(IntPtr h){
        int on=Night?1:0; DwmSetWindowAttribute(h,20,ref on,4);
        var c=Bg;int bgr=c.R+(c.G<<8)+(c.B<<16);DwmSetWindowAttribute(h,35,ref bgr,4);
    }
    internal static void Round(Graphics g,Rectangle r,int rad,Color fill,Color stroke){
        int d=rad*2;r.Width--;r.Height--;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=new GraphicsPath()){
            p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();
            using(var b=new SolidBrush(fill))g.FillPath(b,p);
            if(stroke!=Color.Empty)using(var pen=new Pen(stroke))g.DrawPath(pen,p);
        }
    }
    internal static void Text(Graphics g,string s,Font f,Rectangle r,Color c,bool center=false){
        TextRenderer.DrawText(g,s,f,r,c,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    internal static void Symbol(Graphics g,string s,int x,int y,Color c,float size=12){
        using(var f=new Font("Segoe MDL2 Assets",size)) Text(g,s,f,new Rectangle(x-15,y-15,30,30),c,true);
    }
    internal static void Menu(ToolStripDropDown menu){
        menu.Renderer=new MenuRenderer();
        menu.BackColor=Panel;menu.ForeColor=Ink;
        foreach(ToolStripItem item in menu.Items){
            item.BackColor=Panel;item.ForeColor=Ink;
            var child=item as ToolStripDropDownItem;
            if(child!=null&&child.HasDropDownItems)Menu(child.DropDown);
        }
    }
    sealed class MenuRenderer:ToolStripProfessionalRenderer {
        internal MenuRenderer():base(new MenuColors()){RoundedEdges=false;}
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,e.TextRectangle,
                e.Item.Enabled?Ink:Muted,e.TextFormat|TextFormatFlags.NoPrefix);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
            e.ArrowColor=e.Item.Enabled?Ink:Muted;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
            var r=e.ImageRectangle;
            int x=r.Left+r.Width/2,y=r.Top+r.Height/2;
            var saved=e.Graphics.Save();
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(e.Item.Enabled?Accent:Muted,2))
                e.Graphics.DrawLines(p,new[]{new Point(x-5,y),new Point(x-1,y+4),new Point(x+6,y-4)});
            e.Graphics.Restore(saved);
        }
    }
    class MenuColors:ProfessionalColorTable {
        public override Color ToolStripDropDownBackground{get{return Panel;}}
        public override Color ImageMarginGradientBegin{get{return Panel;}}
        public override Color ImageMarginGradientMiddle{get{return Panel;}}
        public override Color ImageMarginGradientEnd{get{return Panel;}}
        public override Color MenuBorder{get{return Line;}}
        public override Color MenuItemSelected{get{return Selected;}}
        public override Color MenuItemBorder{get{return Accent;}}
        public override Color SeparatorDark{get{return Line;}}
        public override Color SeparatorLight{get{return Panel;}}
        public override Color CheckBackground{get{return Selected;}}
        public override Color CheckSelectedBackground{get{return Selected;}}
    }
}
enum ToolAction {None, Browse, Manual, Remove, Update, Pause, Resume}
class ActionButton:Button {
    public ToolAction ActionKind;
    bool pressed;
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);pressed=false;Invalidate();}
    void PaintTool(Graphics g){
        bool over=Enabled&&hover;
        Color accent;
        string symbol;
        switch(ActionKind){
          case ToolAction.Pause: symbol="\uE769";accent=Skin.Mark(3);break;
          case ToolAction.Resume: symbol="\uE768";accent=Skin.Accent;break;
          case ToolAction.Browse: symbol="\uE8E5";accent=Skin.Accent;break;
          case ToolAction.Manual: symbol="\uE70F";accent=Skin.Muted;break;
          case ToolAction.Remove: symbol="\uE74D";accent=Skin.Pair(0xFF939C,0xB5263E);break;
          default: symbol="\uE72C";accent=Skin.Mark(1);break;
        }
        if(!Enabled)accent=Skin.Muted;
        Color ink=ActionKind==ToolAction.Manual&&Enabled?Skin.Ink:accent;
        bool muted=ActionKind==ToolAction.Manual;
        Skin.Round(g,ClientRectangle,10,Skin.Panel,Skin.Line);
        Skin.Round(g,ClientRectangle,10,Color.FromArgb(over?(pressed?62:38):muted?0:18,accent),
          Focused||over?accent:muted?Skin.Line:Color.FromArgb(86,accent));
        int width=Math.Min(Width-38,TextRenderer.MeasureText(Text,Font).Width+2);
        int left=(Width-width-24)/2,dy=pressed&&over?1:0;
        Skin.Symbol(g,symbol,left+8,Height/2+dy,accent,12);
        Skin.Text(g,Text,Font,new Rectangle(left+24,dy,width,Height),ink,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-10,Height-10),ink,Skin.Panel);
    }
    internal bool PresetTab;
    void PaintPreset(Graphics g){
        Color ink=!Enabled?Skin.Muted:Primary?Skin.Accent:hover?Skin.Ink:Skin.Muted;
        if(Primary||hover&&Enabled)
            Skin.Round(g,ClientRectangle,9,Primary?Skin.Selected:Skin.Raised,Color.Empty);
        int offset=Glyph.Length==0?0:22;
        if(offset!=0){
            int left=(Width-offset-TextRenderer.MeasureText(Text,Font).Width)/2;
            Skin.Symbol(g,Glyph,left+9,Height/2,ink,11);
        }
        Skin.Text(g,Text,Font,new Rectangle(offset,0,Width-offset,Height),ink,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(3,3,Width-6,Height-6),ink,Skin.Bg);
    }
    public bool Primary,Chosen;
    public string Glyph="";
    bool hover;
    public ActionButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Parent.BackColor);
        if(PresetTab){PaintPreset(g);return;}
        if(ActionKind!=ToolAction.None){PaintTool(g);return;}
        Color fill=Primary?Skin.Accent:Chosen?Skin.Selected:hover?Skin.Raised:Skin.Panel;
        Color ink=Primary?Skin.OnAccent:Chosen?Skin.Accent:Skin.Ink;
        Skin.Round(g,ClientRectangle,8,fill,Focused||Chosen||hover?Skin.Accent:Skin.Line);
        if(Glyph.Length>0)Skin.Symbol(g,Glyph,Width/2,Height/2,ink);
        else Skin.Text(g,Text,Font,ClientRectangle,ink,true);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-10,Height-10),ink,fill);
    }
}
class SwitchBox:CheckBox{
    public string Symbol;
    bool over;
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
    public SwitchBox(){Cursor=Cursors.Hand;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Skin.Panel);
        if(Symbol!=null){
            if(over)Skin.Round(g,ClientRectangle,8,Skin.Raised,Color.Empty);
            Skin.Symbol(g,Symbol,16,Height/2,Checked?Skin.Accent:Skin.Muted,11);
            Skin.Text(g,Text,Font,new Rectangle(30,0,Width-72,Height),Skin.Ink);
            int left=Width-38,top=(Height-18)/2;
            Skin.Round(g,new Rectangle(left,top,33,19),9,Checked?Skin.Accent:Skin.Pair(0x485368,0x99a6b6),Color.Empty);
            using(var dot=new SolidBrush(Checked?Skin.OnAccent:Color.White))g.FillEllipse(dot,left+(Checked?17:3),top+3,12,12);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Skin.Ink,Skin.Panel);
            return;
        }
        int x=Width-44,y=(Height-22)/2;
        Skin.Round(g,new Rectangle(x,y,40,22),10,Checked?Skin.Accent:Skin.Pair(0x485368,0x99a6b6),Color.Empty);
        using(var b=new SolidBrush(Checked?Skin.OnAccent:Color.White))g.FillEllipse(b,x+(Checked?21:3),y+3,15,15);
        Skin.Text(g,Text,Font,new Rectangle(0,0,x-7,Height),Skin.Ink);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Skin.Ink,Skin.Panel);
    }
}
class LocalePicker:ComboBox{
    public LocalePicker(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Skin.Panel);
        Skin.Symbol(g,"\uE774",15,Height/2,Skin.Muted,11);
        Skin.Text(g,Text,Font,new Rectangle(31,0,Width-54,Height),Skin.Ink);
        Skin.Symbol(g,"\uE70D",Width-12,Height/2,Skin.Muted,9);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Skin.Ink,Skin.Panel);
    }
}
class Stepper:TextBox{
    public int Value {
        get{int n;return int.TryParse(Text,out n)?Math.Max(0,Math.Min(n,60)):0;}
        set{Text=Math.Max(0,Math.Min(value,60)).ToString();}
    }
    public Stepper(){MaxLength=2;ShortcutsEnabled=true;}
    public void UpButton(){Value++;}
    public void DownButton(){Value--;}
    protected override void OnLeave(EventArgs e){Value=Value;base.OnLeave(e);}
    protected override void OnKeyPress(KeyPressEventArgs e){
        if(!char.IsDigit(e.KeyChar)&&!char.IsControl(e.KeyChar))e.Handled=true;
        base.OnKeyPress(e);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){
            Value+=e.KeyCode==Keys.Up?1:-1;e.SuppressKeyPress=true;
        }
        base.OnKeyDown(e);
    }
}
class RulesTable:DataGridView{
    public RulesTable(){DoubleBuffered=true;}
    [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h,string theme,string classes);
    internal void Restyle(){
        BackgroundColor=Skin.Panel;GridColor=Skin.Panel;
        ColumnHeadersDefaultCellStyle.BackColor=ColumnHeadersDefaultCellStyle.SelectionBackColor=Skin.Raised;
        ColumnHeadersDefaultCellStyle.ForeColor=ColumnHeadersDefaultCellStyle.SelectionForeColor=Skin.Muted;
        DefaultCellStyle.BackColor=Skin.Panel;DefaultCellStyle.ForeColor=Skin.Ink;
        DefaultCellStyle.SelectionBackColor=Skin.Selected;DefaultCellStyle.SelectionForeColor=Skin.Ink;
        if(IsHandleCreated)foreach(Control c in Controls)if(c is ScrollBar)SetWindowTheme(c.Handle,Skin.Night?"DarkMode_Explorer":"Explorer",null);
        Invalidate();
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Restyle();}
    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e){
        base.OnCellPainting(e);if(e.RowIndex<0||e.ColumnIndex<0)return;
        var r=e.CellBounds; var g=e.Graphics;
        var state=g.Save();
        try {
        g.SetClip(r,CombineMode.Intersect);
        g.SmoothingMode=SmoothingMode.None;
        g.PixelOffsetMode=PixelOffsetMode.Default;
        using(var b=new SolidBrush((e.State&DataGridViewElementStates.Selected)!=0?Skin.Selected:Skin.Panel))g.FillRectangle(b,r);
        var ink=Skin.Ink;
        if(e.ColumnIndex==3){
            var guide=GameGuide.For(Rows[e.RowIndex]);
            Color accent=guide==null?Skin.Muted:guide.Ink;
            int y=r.Top+r.Height/2;
            var badge=new Rectangle(r.Left+8,y-14,r.Width-16,28);
            bool confirmed=guide!=null&&guide.level=="official";
            var color=confirmed?Skin.Pair(0x60E5B3,0x006647):accent;
            if(guide!=null)Skin.Round(g,badge,8,Color.FromArgb(confirmed?40:25,color),Color.FromArgb(confirmed?100:52,color));
            string icon=guide==null?"\uE9CE":confirmed?"\uE73E":guide.level=="hrtf"?"\uE7F6":"\uE716";
            Skin.Symbol(g,icon,badge.Left+16,y,color,11);
            using(var label=new Font("Segoe UI",9.25f,guide==null?FontStyle.Regular:FontStyle.Bold))
                Skin.Text(g,T.GuideBadge(guide),label,new Rectangle(badge.Left+29,badge.Top,badge.Width-47,badge.Height),color);
            Skin.Symbol(g,"\uE76C",badge.Right-12,y,color,8);
            if(Focused&&CurrentCell==Rows[e.RowIndex].Cells[3])ControlPaint.DrawFocusRectangle(g,badge,color,Skin.Panel);
        }else if(e.ColumnIndex==0){
            int id=Convert.ToInt32(Rows[e.RowIndex].Cells[1].Value);
            string icon=id==0?"\uE7FC":id==1?"\uE714":id==2?"\uE8D6":id==3?"\uE720":"\uECAA";
            Skin.Symbol(g,icon,r.Left+25,r.Top+r.Height/2,Skin.Mark(id),11);
            Skin.Text(g,Titles.Name(Pilot.Normalize(Convert.ToString(e.Value)),Rows[e.RowIndex].Cells[0].Tag as string),Font,new Rectangle(r.X+44,r.Y,r.Width-54,r.Height),ink);
        }else{
            int i=e.Value is int?(int)e.Value:0;
            var c=e.ColumnIndex==2?Skin.SpatialMark(i):Skin.Mark(i);string s=Convert.ToString(e.FormattedValue);
            int width=Math.Min(r.Width-46,TextRenderer.MeasureText(s,Font).Width+36);
            var chip=new Rectangle(r.Left+14,r.Top+(r.Height-26)/2,width,26);
            if(width>30){
                Skin.Round(g,chip,8,Color.FromArgb(26,c),Color.Empty);
                using(var b=new SolidBrush(c))g.FillEllipse(b,chip.X+10,chip.Y+10,6,6);
                Skin.Text(g,s,Font,new Rectangle(chip.X+20,chip.Y,width-22,26),c);
            }
            Skin.Symbol(g,"\uE70D",r.Right-23,r.Top+r.Height/2,Skin.Muted,9);
        }
        // Rounded chips enable antialiasing. Never leak it into the next cell.
        g.SmoothingMode=SmoothingMode.None;
        if(Skin.Night)using(var b=new SolidBrush(Skin.Line))g.FillRectangle(b,r.Left,r.Bottom-1,r.Width,1);
        } finally {g.Restore(state);}
        e.Handled=true;
    }
}

sealed class SoundIndicator : Control {
    readonly string title,glyph;
    bool? active;
    public SoundIndicator(int x,string name,string symbol){
        title=name;glyph=symbol;
        Bounds=new Rectangle(x,90,832,56);
        Font=new Font("Segoe UI",12,FontStyle.Bold);
        AccessibleRole=AccessibleRole.StaticText;
        DoubleBuffered=true;TabStop=false;
    }
    public void ShowState(bool? enabled,string state){
        if(active==enabled&&Text==state)return;
        active=enabled;Text=state;
        AccessibleName=title+" "+Text;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Skin.Bg);
        Color ink=active==true?Skin.Accent:active==false?Skin.Muted:Skin.Mark(3);
        Skin.Round(g,ClientRectangle,12,active==true?Skin.Selected:Skin.Panel,Color.FromArgb(105,ink));
        using(var icon=new Font("Segoe MDL2 Assets",16))Skin.Text(g,glyph,icon,new Rectangle(6,5,46,46),ink,true);
        Skin.Text(g,title,Font,new Rectangle(52,0,Width-260,56),Skin.Ink);
        int width=Math.Min(178,Math.Max(98,TextRenderer.MeasureText(Text,Font).Width+46));
        int x=Width-width-14;
        Skin.Round(g,new Rectangle(x,10,width,36),18,active==true?ink:Skin.Raised,Color.Empty);
        var fg=active==true?Skin.OnAccent:ink;
        using(var b=new SolidBrush(fg))g.FillEllipse(b,x+15,23,10,10);
        Skin.Text(g,Text,Font,new Rectangle(x+27,10,width-36,36),fg,true);
    }
}
