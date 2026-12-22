using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Linq;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;
using Windows.Storage.Streams;
class Canvas:Panel,IMessageFilter{
Bitmap img;
public Bitmap Image{get{return img;}set{img=value;Invalidate();}}
public double z=1,x,y;
public Label percent=new Label{AutoSize=true,Padding=new Padding(6),Text="自适应"};
bool fit=true,pan;Point last;
public Canvas(){DoubleBuffered=true;ResizeRedraw=true;Application.AddMessageFilter(this);}
protected override void Dispose(bool disposing){if(disposing)Application.RemoveMessageFilter(this);base.Dispose(disposing);}
public bool PreFilterMessage(ref Message m){
if(m.Msg!=0x20A||img==null||!Visible||Form.ActiveForm!=FindForm())return false;
Point p=PointToClient(Cursor.Position);if(!ClientRectangle.Contains(p))return false;
if(Control.MouseButtons==MouseButtons.None)ScaleAt(Math.Pow(1.2,((short)(m.WParam.ToInt64()>>16))/120.0),p);return true;}
public void Fit(){fit=true;if(img==null||Width<1||Height<1)return;z=Math.Min((double)Width/img.Width,(double)Height/img.Height);Limit();}
void Limit(){if(img==null)return;
x=Width>=img.Width*z?(Width-img.Width*z)/2:Math.Max(Width-img.Width*z,Math.Min(0,x));
y=Height>=img.Height*z?(Height-img.Height*z)/2:Math.Max(Height-img.Height*z,Math.Min(0,y));
percent.Text=z.ToString("0.#%");Invalidate();}
public void Zoom(double f){ScaleAt(f,new Point(Width/2,Height/2));}
public void ScaleAt(double f,Point p){if(img==null)return;fit=false;double old=z;z=Math.Min(32,Math.Max(.001,z*f));x=p.X-(p.X-x)*z/old;y=p.Y-(p.Y-y)*z/old;Limit();}
protected override void OnResize(EventArgs e){base.OnResize(e);if(fit)Fit();else Limit();}
protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Right||e.Button==MouseButtons.Middle){pan=true;last=e.Location;Cursor=Cursors.Hand;}base.OnMouseDown(e);}
protected override void OnMouseMove(MouseEventArgs e){if(pan){x+=e.X-last.X;y+=e.Y-last.Y;last=e.Location;Limit();}base.OnMouseMove(e);}
protected override void OnMouseUp(MouseEventArgs e){pan=false;Cursor=Cursors.Default;base.OnMouseUp(e);}
protected override void OnPaint(PaintEventArgs e){if(img!=null)e.Graphics.DrawImage(img,new RectangleF((float)x,(float)y,(float)(img.Width*z),(float)(img.Height*z)));base.OnPaint(e);}
}
class BannerEditor:Form{
Bitmap src,dst;
Canvas view=new Canvas{Dock=DockStyle.Fill,BackColor=Color.FromArgb(24,33,46)};
TextBox title=new TextBox{Width=470};
Label state=new Label{AutoSize=true,Padding=new Padding(6)};
TrackBar size=new TrackBar{Minimum=50,Maximum=130,Value=100,TickFrequency=20,Width=110},glow=new TrackBar{Maximum=10,Value=5,Width=100};
NumericUpDown angle=new NumericUpDown{Minimum=-30,Maximum=30,DecimalPlaces=1,Increment=.1M,Width=72};
int cx,cy,w,h,version;
double k;
bool setting,drag;
Point start,end;
Button Btn(string s,Action f){var b=new Button{Text=s,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=Color.Teal,ForeColor=Color.White};b.Click+=(a,e)=>f();return b;}
BannerEditor(){
Text="智能会标   /   爱吃狗     ·     LED 与通用标牌   v1.3.1";Width=1180;Height=820;MinimumSize=new Size(830,580);Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;
var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=128,Padding=new Padding(9),AutoScroll=true};
var compare=Btn("按住看原图",()=>{});compare.MouseDown+=(a,e)=>view.Image=src;compare.MouseUp+=(a,e)=>view.Image=dst??src;
bar.Controls.AddRange(new Control[]{Btn("打开照片",()=>{using(var d=new OpenFileDialog{Filter="照片|*.jpg;*.jpeg;*.png;*.bmp"})if(d.ShowDialog()==DialogResult.OK)Open(d.FileName);}),title,compare,Btn("导出图片",Save),Btn("重新定位",()=>{if(src!=null)Find();})});
bar.SetFlowBreak(bar.Controls[4],true);
foreach(var p in new Control[]{size,glow,angle}){bar.Controls.Add(new Label{Text=p==size?"字号 %":p==glow?"辉光":"倾角 °",AutoSize=true,Padding=new Padding(5)});bar.Controls.Add(p);}
bar.Controls.Add(state);state.Text="拖入照片自动定位，也可沿整行红字拖框（留少量余边）";
var strip=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,Padding=new Padding(8,3,0,0),AutoScroll=true};
strip.Controls.AddRange(new Control[]{Btn("－ 缩小",()=>view.Zoom(1/1.2)),view.percent,Btn("＋ 放大",()=>view.Zoom(1.2)),Btn("适应窗口",view.Fit),new Label{AutoSize=true,Padding=new Padding(6),Text="滚轮缩放   ·   右键平移   ·   左键框选"}});
Controls.Add(view);Setup(strip);LedTools();Controls.Add(strip);Controls.Add(bar);AllowDrop=true;DragEnter+=(a,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};DragDrop+=(a,e)=>Open(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
title.TextChanged+=(a,e)=>Render();size.ValueChanged+=(a,e)=>Render();glow.ValueChanged+=(a,e)=>Render();angle.ValueChanged+=(a,e)=>Render();
view.MouseDown+=(a,e)=>{if(e.Button==MouseButtons.Left&&src!=null){if(sign.Checked){Mark(e.Location);return;}drag=true;start=end=e.Location;}};
view.MouseMove+=(a,e)=>{if(grab>=0){pts[grab]=Local(e.Location);view.Invalidate();}if(drag){end=e.Location;view.Invalidate();}};
view.Paint+=(a,e)=>{Outline(e.Graphics);if(drag)e.Graphics.DrawRectangle(Pens.Cyan,Math.Min(start.X,end.X),Math.Min(start.Y,end.Y),Math.Abs(start.X-end.X),Math.Abs(start.Y-end.Y));};
view.MouseUp+=(a,e)=>{if(!drag||e.Button!=MouseButtons.Left)return;drag=false;view.Invalidate();double z=view.z;
if(Math.Abs(start.X-end.X)<25||Math.Abs(start.Y-end.Y)<6)return;
cx=(int)Math.Round(((start.X+end.X)*.5-view.x)/z);cy=(int)Math.Round(((start.Y+end.Y)*.5-view.y)/z);
w=(int)(Math.Abs(start.X-end.X)/z);h=(int)(Math.Abs(start.Y-end.Y)/z);if(w<6||h<4||cx-w/2<0||cx+w/2>=src.Width||cy-h/2<0||cy+h/2>=src.Height){Find();return;}Ready((double)angle.Value);};
}
void Open(string path){try{using(var im=Image.FromFile(path)){var b=new Bitmap(im);if(src!=null)src.Dispose();src=b;}view.Image=src;view.Fit();Find();}catch{MessageBox.Show("无法读取，请使用 JPG 或 PNG");}}
void WritePhoto(string path){
string ext=System.IO.Path.GetExtension(path).ToLowerInvariant();
if(ext==".png"){dst.Save(path,ImageFormat.Png);return;}
if(ext!=".jpg"&&ext!=".jpeg")throw new Exception("请选择 PNG 或 JPG 扩展名");
using(var opts=new EncoderParameters(1)){
opts.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,95L);
dst.Save(path,ImageCodecInfo.GetImageEncoders().First(c=>c.MimeType=="image/jpeg"),opts);}
}
void Save(){if(dst==null||title.Text.Trim()==""){MessageBox.Show("请先定位并输入会标");return;}using(var d=new SaveFileDialog{Filter="PNG 无损图片|*.png|JPG 高质量图片|*.jpg;*.jpeg",FileName="会标预览",AddExtension=true})if(d.ShowDialog()==DialogResult.OK)try{WritePhoto(d.FileName);}catch(Exception ex){MessageBox.Show(ex.Message);}}
bool Red(Color c){return c.R>165&&c.R-c.G>90&&c.R-c.B>85;}
void Find(){if(sign.Checked){ResetSign();return;}
original.Clear();version++;setting=true;title.Clear();view.Image=src;if(dst!=null)dst.Dispose();dst=null;w=0;angle.Value=0;setting=false;
int W=src.Width,H=src.Height,step=Math.Max(1,W/1250),best=0;
for(int y=0;y<H*.82;y+=step){
int n=0,left=0,last=-W;
for(int x=0;x<W;x+=step){
if(!Red(src.GetPixel(x,y)))continue;
if(x-last>W/18){left=x;n=0;}last=x;n++;
int score=(x-left)*Math.Min(n*step,W/6);if(score>best){int dark=0;for(int p=left;p<x;p+=Math.Max(1,(x-left)/18))if(Pixel(p,y-W/80).R<105||Pixel(p,y+W/80).R<105)dark++;if(dark<10)continue;}
if(x-left>W/7&&score>best){best=score;cx=(left+x)/2;cy=y;w=x-left;}}}
if(w==0){state.Text="请在照片上拖框选中红字";return;}
double slope=0;
for(int pass=0;pass<2;pass++){
double X=0,Y=0,XX=0,XY=0,YY=0,N=0;int l=W,r=0;
for(int x=Math.Max(0,cx-w/2-W/22);x<Math.Min(W,cx+w/2+W/22);x++)
for(int j=-W/(pass==0?38:56);j<=W/(pass==0?38:56);j++){
int y=cy+j+(int)(slope*(x-cx));if(y<0||y>=H||!Red(src.GetPixel(x,y)))continue;
l=Math.Min(l,x);r=Math.Max(r,x);N++;X+=x;Y+=y;XX+=x*x;XY+=x*y;YY+=y*y;}
if(N<5||r<=l){w=0;state.Text="请手动框选";return;}
X/=N;Y/=N;slope=(XY/N-X*Y)/(XX/N-X*X);
cx=(l+r)/2;cy=(int)Math.Round(Y+slope*(cx-X));h=Math.Max(10,(int)(3.7*Math.Sqrt(Math.Abs(YY/N-Y*Y-slope*(XY/N-X*Y)))));w=r-l+h/2;}
Ready(Math.Atan(slope)*180/Math.PI);}
async System.Threading.Tasks.Task<T> WaitOp<T>(Windows.Foundation.IAsyncOperation<T> op){while(op.Status==Windows.Foundation.AsyncStatus.Started)await System.Threading.Tasks.Task.Delay(25);return op.GetResults();} async void Ready(double deg){
original.Clear();field=null;int id=++version;setting=true;angle.Value=(decimal)Math.Max(-30,Math.Min(30,deg));title.Clear();setting=false;view.Image=src;if(dst!=null)dst.Dispose();dst=null;
Analyze(false);state.Text="正在识别，可直接输入新会标";
try{
var engine=OcrEngine.TryCreateFromLanguage(new Language("zh-Hans"));if(engine==null)throw new Exception();
using(var b=new Bitmap(Math.Min(3600,w*3),Math.Min(800,h*3)))
using(var ms=new System.IO.MemoryStream()){
for(int x=0;x<b.Width;x++)for(int y=0;y<b.Height;y++){int u=x*w/b.Width-w/2,v=y*h/b.Height-h/2+(int)((double)angle.Value*Math.PI/180*u);var c=Pixel(cx+u,cy+v);b.SetPixel(x,y,Red(c)?Color.Black:Color.White);}
b.Save(ms,ImageFormat.Png);ms.Position=0;
using(var stream=(IRandomAccessStream)typeof(System.IO.WindowsRuntimeStreamExtensions).GetMethod("AsRandomAccessStream").Invoke(null,new object[]{ms})){
var decoder=await WaitOp(BitmapDecoder.CreateAsync(stream));
using(var sb=await WaitOp(decoder.GetSoftwareBitmapAsync())){
var result=await WaitOp(engine.RecognizeAsync(sb));if(id!=version||title.Text!="")return;
var s=result.Text.Replace(" ","").Trim();if(s=="")throw new Exception();original.Text=s;Analyze(false);title.Text=s;state.Text="请核对识别结果，可直接改字";}}}}
catch{if(id==version)state.Text="已定位，请输入文字（OCR 需系统中文识别包）";}
}
Color Pixel(int x,int y){return src.GetPixel(Math.Max(0,Math.Min(src.Width-1,x)),Math.Max(0,Math.Min(src.Height-1,y)));}

CheckBox sign=new CheckBox{Text="通用标牌",Appearance=Appearance.Button,AutoSize=true};
FlowLayoutPanel panel=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Visible=false};
PointF[] pts=new PointF[4];int count,grab=-1,pick;
Color paper=Color.DarkRed,ink=Color.White;
Font face=new Font("Microsoft YaHei",24,FontStyle.Bold);
NumericUpDown spacing=new NumericUpDown{Minimum=-20,Maximum=150,Width=63,Increment=5};
CheckBox blend=new CheckBox{Checked=true,Text="边缘渐变",AutoSize=true};
Button bg,fg;
void Setup(FlowLayoutPanel strip){
strip.Controls.Add(sign);strip.Controls.SetChildIndex(sign,0);
bg=Btn("底色",()=>Choose(true));fg=Btn("字色",()=>Choose(false));
panel.Controls.AddRange(new Control[]{Btn("重选四角",ResetSign),Btn("吸取底色",()=>Sample(1)),bg,Btn("吸取字色",()=>Sample(2)),fg,blend,Btn("字体",()=>{using(var d=new FontDialog{Font=face,ShowEffects=false,FontMustExist=true})if(d.ShowDialog()==DialogResult.OK){face=d.Font;Render();}}),new Label{Text="字距 %",AutoSize=true,Padding=new Padding(4)},spacing});
var line=new FlowLayoutPanel{Dock=DockStyle.Top,Height=53,AutoScroll=true,Visible=false,WrapContents=false};line.Controls.Add(panel);Controls.Add(line);
sign.CheckedChanged+=(o,e)=>{line.Visible=panel.Visible=sign.Checked;glow.Enabled=angle.Enabled=!sign.Checked;setting=true;title.Clear();setting=false;ResetSign();if(!sign.Checked){state.Text="红字 LED 模式";if(src!=null)Find();}};
spacing.ValueChanged+=(o,e)=>Render();blend.CheckedChanged+=(o,e)=>Render();
view.MouseUp+=(o,e)=>{if(grab>=0){grab=-1;Render();}};
Colors();
}
void Colors(){bg.BackColor=paper;fg.BackColor=ink;foreach(Button b in new[]{bg,fg})b.ForeColor=b.BackColor.GetBrightness()>.55?Color.Black:Color.White;}
void Choose(bool back){using(var d=new ColorDialog{FullOpen=true,Color=back?paper:ink})if(d.ShowDialog()==DialogResult.OK){if(back){paper=d.Color;blend.Checked=false;}else ink=d.Color;Colors();Render();}}
void Sample(int n){pick=n;state.Text="在原图上点击取色";view.Image=src;view.Cursor=Cursors.Cross;}
void ClearPreview(){view.Image=src;if(dst!=null)dst.Dispose();dst=null;view.Invalidate();}
void ResetSign(){version++;drag=false;count=pick=0;grab=-1;view.Cursor=Cursors.Default;ClearPreview();state.Text="依次点文字区左上、右上、右下、左下，留少量干净底边";}
PointF ScreenPt(PointF p){return new PointF((float)(p.X*view.z+view.x),(float)(p.Y*view.z+view.y));}
PointF Local(Point p){return new PointF((float)Math.Max(0,Math.Min(src.Width-1,(p.X-view.x)/view.z)),(float)Math.Max(0,Math.Min(src.Height-1,(p.Y-view.y)/view.z)));}
void Mark(Point p){
PointF q=Local(p);
if(pick!=0){Color c=Pixel((int)q.X,(int)q.Y);if(pick==1){paper=c;blend.Checked=false;}else ink=c;pick=0;view.Cursor=Cursors.Default;Colors();Render();return;}
for(int i=0;i<count;i++){var s=ScreenPt(pts[i]);if(Math.Abs(s.X-p.X)<9&&Math.Abs(s.Y-p.Y)<9){grab=i;return;}}
if(count<4){pts[count++]=q;Render();}}
void Outline(Graphics g){
if(!sign.Checked||pick!=0||view.Image==src&&dst!=null)return;
var points=pts.Take(count).Select(ScreenPt).ToArray();
if(count>1)g.DrawLines(Pens.Cyan,points);if(count==4)g.DrawLine(Pens.Cyan,points[3],points[0]);
foreach(var p in points){g.FillEllipse(Brushes.Teal,p.X-5,p.Y-5,10,10);g.DrawEllipse(Pens.White,p.X-5,p.Y-5,10,10);}}
double Len(PointF a,PointF b){return Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Y-b.Y,2));}
Color Mix(Color a,Color b,double t){return Color.FromArgb(Clamp(a.R+(b.R-a.R)*t+.5),Clamp(a.G+(b.G-a.G)*t+.5),Clamp(a.B+(b.B-a.B)*t+.5));}
void Board(){
ClearPreview();
if(count<4){state.Text="请点"+new[]{"左上","右上","右下","左下"}[count]+"角，边缘留干净底色";return;}
for(int i=0;i<4;i++){var p=pts[i];var q=pts[(i+1)%4];var r=pts[(i+2)%4];if((q.X-p.X)*(r.Y-q.Y)-(q.Y-p.Y)*(r.X-q.X)<12){state.Text="请按顺时针拖动调整四角";return;}}
string s=title.Text.Trim();if(s==""){state.Text="请输入新文字，可拖动四角微调";return;}
var a=pts[0];var b=pts[1];var c=pts[2];var d=pts[3];
double dx=b.X-c.X,dy=b.Y-c.Y,ex=d.X-c.X,ey=d.Y-c.Y,fx=a.X-b.X+c.X-d.X,fy=a.Y-b.Y+c.Y-d.Y,det=dx*ey-ex*dy;
double G=(fx*ey-ex*fy)/det,J=(dx*fy-fx*dy)/det;
double A=b.X*(1+G)-a.X,B=d.X*(1+J)-a.X,C=b.Y*(1+G)-a.Y,D=d.Y*(1+J)-a.Y;
int W=Math.Max(12,Math.Min(4096,(int)(Len(a,b)+Len(c,d)))),H=Math.Max(8,Math.Min(2048,(int)(Len(a,d)+Len(b,c))));
using(var mask=new Bitmap(W,H)){
using(var g=Graphics.FromImage(mask)){
g.Clear(Color.Black);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
float gap=(float)spacing.Value/100,fs=Math.Max(1,Math.Min(H*.74f*size.Value/100,W*.95f/(s.Length+gap*(s.Length-1))));
using(var f=new Font(face.FontFamily,fs,face.Style,GraphicsUnit.Pixel))
using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
for(int i=0;i<s.Length;i++)g.DrawString(s[i].ToString(),f,Brushes.White,W*.5f+(i-(s.Length-1)*.5f)*fs*(1+gap),H*.5f,fmt);}
dst=(Bitmap)src.Clone();
int x0=(int)pts.Min(p=>p.X),x1=(int)pts.Max(p=>p.X),y0=(int)pts.Min(p=>p.Y),y1=(int)pts.Max(p=>p.Y);
Color[] top=new Color[W],bottom=new Color[W];
if(blend.Checked)for(int i=0;i<W;i++){double t=(double)i/W;

top[i]=Pixel((int)Math.Round((a.X+t*A)/(1+t*G)),(int)Math.Round((a.Y+t*C)/(1+t*G)));
bottom[i]=Pixel((int)Math.Round((a.X+t*A+B)/(1+t*G+J)),(int)Math.Round((a.Y+t*C+D)/(1+t*G+J)));}
for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
double m=A-x*G,n=B-x*J,r=C-y*G,l=D-y*J,den=m*l-n*r;
if(Math.Abs(den)<1e-8)continue;
double u=((x-a.X)*l-(y-a.Y)*n)/den,v=((y-a.Y)*m-(x-a.X)*r)/den;
if(u<0||u>=1||v<0||v>=1)continue;
int i=(int)(u*W),j=(int)(v*H);
Color baseColor=blend.Checked?Mix(top[i],bottom[i],v):paper;
dst.SetPixel(x,y,Mix(baseColor,ink,mask.GetPixel(i,j).R/255.0));}}
view.Image=dst;state.Text="拖动四角微调，辅助线不会导出";
}
TextBox original=new TextBox{Width=270};
ComboBox fonts=new ComboBox{Width=145,DropDownStyle=ComboBoxStyle.DropDownList};
CheckBox heavy=new CheckBox{Text="加粗",AutoSize=true};
NumericUpDown Light(int a,int b,int v){return new NumericUpDown{Minimum=a,Maximum=b,Value=v,Width=65};}
NumericUpDown power,soft,grain,gap,dots;
Color lamp=Color.FromArgb(255,75,64);
double[] field;
Button swatch;
Label Cap(string s){return new Label{Text=s,AutoSize=true,Padding=new Padding(3,5,0,0)};}
void LedTools(){
var row=new FlowLayoutPanel{Dock=DockStyle.Top,Height=96,Padding=new Padding(9,3,0,0),AutoScroll=true,BackColor=Color.AliceBlue};
sign.CheckedChanged+=(a,e)=>row.Visible=!sign.Checked;
foreach(string n in new[]{"Microsoft YaHei","SimHei","SimSun","FangSong","KaiTi","DengXian","Microsoft YaHei Light","Microsoft JhengHei","Arial","Segoe UI","Consolas"}){
using(var f=new Font(n,12))if(!fonts.Items.Contains(f.Name))fonts.Items.Add(f.Name);}
fonts.SelectedIndex=0;fonts.SelectedIndexChanged+=(a,e)=>Render();heavy.CheckedChanged+=(a,e)=>Render();
swatch=Btn("灯色",()=>{using(var d=new ColorDialog{Color=lamp,FullOpen=true})if(d.ShowDialog()==DialogResult.OK){lamp=d.Color;swatch.BackColor=lamp;Render();}});swatch.BackColor=lamp;
row.Controls.AddRange(new Control[]{Cap("原文"),original,Btn("匹配原图",()=>Analyze(true)),fonts,heavy,swatch});
row.SetFlowBreak(swatch,true);
power=Light(25,200,100);soft=Light(0,100,15);grain=Light(0,40,4);gap=Light(-25,100,8);dots=Light(0,12,3);
int ix=0;foreach(var n in new[]{power,soft,grain,gap,dots}){row.Controls.Add(Cap(new[]{"亮度 %","柔化","颗粒","字距 %","点距 px"}[ix++]));row.Controls.Add(n);n.ValueChanged+=(a,e)=>Render();}
row.Controls.Add(Cap("点距 0 关闭点阵"));Controls.Add(row);}
Bitmap Letters(string s,int W,int H,string name,bool bold,double ratio,double space){
Bitmap bm=new Bitmap(W,H);
using(var g=Graphics.FromImage(bm)){
g.Clear(Color.Black);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
float fs=(float)Math.Max(1,Math.Min(H*ratio,(W-2)/Math.Max(1,s.Length+(s.Length-1)*space)));
using(var f=new Font(name,fs,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
for(int i=0;i<s.Length;i++)g.DrawString(s[i].ToString(),f,Brushes.White,W*.5f+(i-(s.Length-1)*.5f)*fs*(float)(1+space),H*.5f,fmt);}
return bm;}
double[] Shape(Bitmap img,int n){
int l=img.Width,t=img.Height,r=-1,b=-1;
for(int x=0;x<img.Width;x++)for(int y=0;y<img.Height;y++)if(img.GetPixel(x,y).R>80){l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(t,y);b=Math.Max(b,y);}
if(r<l)return null;
using(var m=new Bitmap(n,24)){
using(var g=Graphics.FromImage(m))g.DrawImage(img,new Rectangle(0,0,n,24),new Rectangle(l,t,r-l+1,b-t+1),GraphicsUnit.Pixel);
var v=new double[n*24];double sum=0;
for(int i=0;i<v.Length;i++){v[i]=m.GetPixel(i%n,i/n).R;sum+=v[i]*v[i];}
sum=Math.Sqrt(sum+1);for(int i=0;i<v.Length;i++)v[i]/=sum;return v;}}
void Analyze(bool draw){
if(src==null||w<5||h<4||sign.Checked){state.Text="请先框选 LED 红字";return;}
setting=true;try{
int W=Math.Min(1600,w),H=Math.Min(120,h),N=0,mid=0,dim=0;double rr=0,gg=0,bb=0,noise=0;
double slope=Math.Tan((double)angle.Value*Math.PI/180);
var bins=new double[12];var nums=new int[12];
using(var refmask=new Bitmap(W,H)){
for(int i=0;i<W;i++){
int x=cx+i*w/W-w/2,y=cy+(int)Math.Round((x-cx)*slope);
noise+=Math.Abs(Pixel(x,y-h*2/3).R-Pixel(x+1,y-h*2/3).R);
for(int j=0;j<H;j++){
var c=Pixel(x,y+j*h/H-h/2);int v=c.R-Math.Max(c.G,c.B);
if(v>40&&c.R>90)dim++;
if(c.R>150&&v>55){int bin=i*12/W;bins[bin]+=c.R+c.G*.6;nums[bin]++;N++;rr+=c.R;gg+=c.G;bb+=c.B;
int val=Clamp((c.R-140)*2.4);refmask.SetPixel(i,j,Color.FromArgb(val,val,val));if(c.R<210)mid++;}
}}
if(N<8){state.Text="红字样本不足，请手动调整";return;}
lamp=Color.FromArgb(Clamp(rr/N+23),Clamp(gg/N+10),Clamp(bb/N+10));swatch.BackColor=lamp;
field=new double[12];for(int i=0;i<12;i++)field[i]=nums[i]<3?1:Math.Max(.78,Math.Min(1.2,bins[i]/nums[i]*N/(rr+gg*.6)));
power.Value=100;grain.Value=Math.Min(24,(int)(noise/W*1.25));soft.Value=Math.Min(65,mid*100/N);glow.Value=Math.Min(10,Math.Max(1,(dim-N)*5/N+2));
string s=original.Text.Trim();state.Text="已匹配灯色、明暗、辉光与颗粒，填原文可比对字体";
if(s.Length>0&&s.Length<=100){
int n=Math.Min(1000,s.Length*20);var target=Shape(refmask,n);double best=0;
if(target!=null)for(int i=0;i<fonts.Items.Count;i++)for(int b=0;b<2;b++)foreach(int sp in new[]{0,10,22}){
using(var trial=Letters(s,s.Length*44,48,(string)fonts.Items[i],b==1,.76,sp*.01)){
var v=Shape(trial,n);if(v==null)continue;double score=0;for(int q=0;q<v.Length;q++)score+=target[q]*v[q];
if(score>best){best=score;fonts.SelectedIndex=i;heavy.Checked=b==1;gap.Value=sp;}}}
if(best>0)state.Text="候选字体："+fonts.Text+"，可手动调整";}}
}finally{setting=false;if(draw){string msg=state.Text;Render();state.Text=msg;}}}
double Mean(double[,] sum,int i,int j,int r){
int a=Math.Max(0,i-r),b=Math.Max(0,j-r),c=Math.Min(sum.GetLength(0)-1,i+r+1),d=Math.Min(sum.GetLength(1)-1,j+r+1);
return (sum[c,d]-sum[c,b]-sum[a,d]+sum[a,b])/((c-a)*(d-b));}
void Render(){if(sign.Checked){if(!setting)Board();return;}
if(setting||src==null||w<2)return;
if(dst!=null)dst.Dispose();dst=null;
string s=title.Text.Trim();if(s==""){view.Image=src;return;}
dst=(Bitmap)src.Clone();k=Math.Tan((double)angle.Value*Math.PI/180);
int H=Math.Min(h*3/2,src.Height),W=w;
using(var mask=Letters(s,W,H,fonts.Text,heavy.Checked,.90*h/H*size.Value/100,(double)gap.Value/100)){
double[,] a=new double[W,H],sum=new double[W+1,H+1];
for(int i=0;i<W;i++)for(int j=0;j<H;j++){a[i,j]=mask.GetPixel(i,j).R/255.0;sum[i+1,j+1]=a[i,j]+sum[i,j+1]+sum[i+1,j]-sum[i,j];}
var rng=new Random(137);
double softness=(double)soft.Value/100;int period=(int)dots.Value;int rad=Math.Min(10,Math.Max(2,h/7));
for(int i=0;i<W;i++)for(int j=0;j<H;j++){
int x=cx+i-W/2,y=cy+j-H/2+(int)Math.Round(k*(x-cx));
if(x<0||y<0||x>=src.Width||y>=src.Height)continue;
int mid=y-j+H/2;
var c=Pixel(x,y);var t=Pixel(x,mid-H/2);var b=Pixel(x,mid+H/2);
double v=(double)j/H,edge=Math.Min(1,Math.Min(Math.Min(i,W-i-1),Math.Min(j,H-j-1))/(double)rad);
double mix=Math.Max(0,Math.Min(edge,(c.R-c.G-22)/48.0));
double halo=Mean(sum,i,j,rad)*glow.Value*43;
double core=a[i,j]*(1-softness)+softness*Mean(sum,i,j,Math.Max(1,h/25));
if(period>1&&(i%period==0||j%period==0))core*=.84;
double p=Math.Max(0,Math.Min(11,12.0*i/W-.5));int f=(int)p;
double light=(double)power.Value/100*(field==null?1:field[f]*(1-p+f)+field[Math.Min(11,f+1)]*(p-f));
double jitter=(rng.NextDouble()+rng.NextDouble()-1)*(double)grain.Value*(core+mix);
var baseC=Mix(c,Mix(t,b,v),mix);
dst.SetPixel(x,y,Color.FromArgb(Clamp(baseC.R+light*(core*(lamp.R-baseC.R)+halo)+jitter),Clamp(baseC.G+light*(core*(lamp.G-baseC.G)+halo*.045)+jitter),Clamp(baseC.B+light*(core*(lamp.B-baseC.B)+halo*.025)+jitter)));}}view.Image=dst;view.Invalidate();state.Text="预览中，可拖框重选";
}
int Clamp(double n){return Math.Min(255,Math.Max(0,(int)n));}
[STAThread]static void Main(string[] args){
Application.EnableVisualStyles();var app=new BannerEditor();
Application.Run(app);}}




