using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
class PanelJC:Window{
 static string home=AppDomain.CurrentDomain.BaseDirectory,root=Path.GetDirectoryName(home.TrimEnd('\\')),ini=home+"Opciones.ini",visual=root+@"\JCBV-Better Visuals\JCBV.ini",asset=root+@"\TheForest_Data\globalgamemanagers";
 static bool Playing(){return new[]{"TheForest","TheForest32","TheForestVR","TheForestServer"}.Any(n=>Process.GetProcessesByName(n).Length!=0);}
 static string Hash(string p){using(var f=File.OpenRead(p))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 static string Border(){
 string h=Hash(asset);
 if(h=="C9D9BD83BB09BCBFBD260A17072802F28032F89BDEAA048EC7B1937EB90CF030")return "1";
 if(h=="CA21567D2DE89AF511699EB2A510F9CAE0996ECEF49D7D8E5BC032EBE8C768AB")return "0";
 throw new Exception("Versión de pantalla desconocida.");}
 string raw,fx;
 Dictionary<string,string> initial=new Dictionary<string,string>(),v=new Dictionary<string,string>();
 string[] pages={"Mods","Mundo","Imagen","Pantalla","Luz","Sombras"};
 static string[][] items={
 new[]{"JCBP|Rendimiento|JCBP   ·   Optimización del motor","Motor|Carga gráfica|Sombras, hierba, relieve y oleaje|0,1,2,3|Anterior,Equilibrado,FPS,Máximo","Perfil|Mejoras visuales|JCBV   ·   Luz y color|Vanilla,NaturalLite,NaturalEnhanced,Experimental|Original,Natural Lite,Natural +,Experimental","JCQOL|Comodidad|JCQOL   ·   Atajos y ayudas","JCMIC|Capacidad de mochila|JCMIC   ·   Límite por objeto|1,2,3,5|Original,×2,×3,×5","JCBS|Pantalla sin bordes|JCBS   ·   Usa pantalla completa"},
 new[]{"JCCR|Suministros en cuevas|Reaparición de objetos","JCL|Linterna|Autonomía ampliada|0,1,2|Original,Suave,Clara","JCRR|Regeneración|Árboles, savia y agua|0,1,2,3|Original,Normal,Alta,Máxima","JCBH|Construcción|Ajuste de planos con Alt y flechas","JCSM|Transferencia rápida|Mantén Ctrl para mover varios objetos","JCAS|Copias automáticas|En partida individual|0,10,15,30|No,10 min,15 min,30 min"},
 new[]{"Escalado|Escalado FSR 1|Resolución interna del mundo|0,1,2,3,4|Nativa,Calidad,Equilibrado,Rápido,Dinámico","TaaNitido|TAA nítido|Requiere TAA en el juego","OclusionLigera|Oclusión ligera|Sombras de contacto de Amplify","AireLimpio|Aire limpio|Reduce la bruma diurna","LuzSuave|Luz suave|Menos brillo al mirar al sol","LuzEnSombras|Luz en las sombras|Aclara los árboles de día"},
 new[]{"TeclaDebug|Diagnóstico|FPS y tiempos por cuadro|0,F5,F7,F8|No,F5,F7,F8","PermitirF10|Interpolación experimental|Habilita F10 en modo sin bordes","QuitarBloom|Eliminar resplandor|Desactiva el efecto bloom","QuitarDesenfoque|Eliminar desenfoque|Mantiene el detalle en movimiento","AlternarSombraLejana|Sombras lejanas|Reutiliza un cuadro con vista estable","ReutilizarLUT|Reutilizar tabla de color|Evita recalcular el color sin cambios"},
 new[]{"IntensidadSolar|Luz directa|Intensidad del sol en exteriores|0.90,0.94,0.97,1,1.03,1.06|90 %,94 %,97 %,100 %,103 %,106 %","Calidez|Calidez solar|Tono dorado en días despejados|0,0.35,0.65,1|Neutra,Suave,Cálida,Dorada","AjusteEV|Exposición|Compensación diurna en EV|-0.18,-0.12,-0.08,-0.04,0,0.04,0.08,0.12|-0.18,-0.12,-0.08,-0.04,0,+0.04,+0.08,+0.12","BrilloBruma|Brillo de la bruma|Luz en la niebla y halo solar|0.65,0.75,0.85,0.95,1|65 %,75 %,85 %,95 %,100 %","Saturacion|Saturación|Intensidad del color del entorno|0.91,0.96,1,1.04,1.07|91 %,96 %,100 %,104 %,107 %","Contraste|Contraste|Separación entre luces y sombras|0.96,0.98,1,1.02,1.04|96 %,98 %,100 %,102 %,104 %"},
 new[]{"FuerzaSombra|Intensidad de sombras|Sombras solares durante el día|0.60,0.75,0.82,0.88,0.94,1|60 %,75 %,82 %,88 %,94 %,100 %","AlcanceSombra|Alcance de sombras|Tope adicional al del perfil Motor|0,24,36,48,64,76,96,110|Automático,24 m,36 m,48 m,64 m,76 m,96 m,110 m","IntensidadAmbiente|Luz ambiental|Iluminación indirecta del bosque|0.90,0.95,1,1.03,1.06,1.08|90 %,95 %,100 %,103 %,106 %,108 %","Transmision|Luz en las hojas|Luz que atraviesa la vegetación|0.85,0.95,1,1.04,1.08,1.15|85 %,95 %,100 %,104 %,108 %,115 %","IntensidadNiebla|Dispersión de la niebla|Visible con Aire limpio desactivado|0.94,0.97,1,1.05,1.10|94 %,97 %,100 %,105 %,110 %","IntensidadNocturna|Luz nocturna|Aporte de la luna|0.90,0.95,1|90 %,95 %,100 %"}};
 static string Read(string s,string k){var m=Regex.Matches(s,@"(?im)^[ \t]*"+k+@"[ \t]*=[ \t]*([^\r\n]*)");if(m.Count==0){if(k=="Calidez"||k=="AlcanceSombra")return "0";if(k=="FuerzaSombra"||k=="BrilloBruma")return "1";throw new Exception("Falta "+k);}return m[m.Count-1].Groups[1].Value.Trim();}
 static string Change(string s,string k,string val){if(!Regex.IsMatch(s,@"(?im)^[ \t]*"+k+@"[ \t]*="))return s.TrimEnd()+Environment.NewLine+k+"="+val+Environment.NewLine;return Regex.Replace(s,@"(?im)^[ \t]*"+k+@"[ \t]*=[^\r\n]*",k+"="+val);}
 void LoadValues(){
 raw=File.ReadAllText(ini);fx=File.ReadAllText(visual);
 for(int i=0;i<items.Length;i++)foreach(string row in items[i]){
 string k=row.Split('|')[0];initial[k]=v[k]=k=="JCBS"?Border():Read(i>=2||k=="Perfil"||k=="Motor"?fx:raw,k);
 }}
 static void Write(string f,string s){
 string t=f+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(t,s,new UTF8Encoding(false));File.Replace(t,f,null);}
 void Manage(string k,string val){
 bool border=k=="JCBS";string file=border?root+@"\JCBS-Borderless Fullscreen\JCBS.ps1":home+"Gestionar.ps1";
 string args=border?(val=="1"?"Activar":"Desactivar"):"JCBP -Opcion "+val;
 var info=new ProcessStartInfo(Environment.SystemDirectory+@"\WindowsPowerShell\v1.0\powershell.exe","-NoProfile -NonInteractive -File \""+file+"\" -Accion "+args);
 info.UseShellExecute=false;info.CreateNoWindow=true;info.WorkingDirectory=home;info.RedirectStandardError=true;info.EnvironmentVariables["PSModulePath"]=Environment.SystemDirectory+@"\WindowsPowerShell\v1.0\Modules";
 using(var p=Process.Start(info)){string err=p.StandardError.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new Exception("No se pudo aplicar "+k+". "+err.Trim());}
 }
 void Save(){
 if(Playing())throw new Exception("Cierra el juego primero.");
 if(File.ReadAllText(ini)!=raw||File.ReadAllText(visual)!=fx||Border()!=initial["JCBS"])throw new Exception("Los ajustes cambiaron. Vuelve a abrir el panel.");
 string path=home+@"Respaldo\Panel\"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(path);
 File.Copy(ini,path+@"\Opciones.ini");File.Copy(visual,path+@"\JCBV.ini");
 string a=raw,b=fx;
 for(int i=0;i<items.Length;i++)foreach(string row in items[i]){
 string k=row.Split('|')[0];if(k=="JCBS"||v[k]==initial[k])continue;
 if(i>=2||k=="Perfil"||k=="Motor")b=Change(b,k,v[k]);else a=Change(a,k,v[k]);}
 bool bp=false,bs=false;
 try{
 if(v["JCBP"]!=initial["JCBP"]){Manage("JCBP",v["JCBP"]);bp=true;}
 if(v["JCBS"]!=initial["JCBS"]){Manage("JCBS",v["JCBS"]);bs=true;}
 if(Playing())throw new Exception("El juego está abierto.");
 if(b!=fx)Write(visual,b);if(a!=raw)Write(ini,a);
 }catch{if(!Playing()){
 if(bs)Manage("JCBS",initial["JCBS"]);if(bp)Manage("JCBP",initial["JCBP"]);
 if(File.ReadAllText(visual)!=fx)Write(visual,fx);if(File.ReadAllText(ini)!=raw)Write(ini,raw);}
 throw;}
 }
 Canvas canvas=new Canvas{Width=534,Height=608};
 int page;bool busy,waiting;DispatcherTimer timer=new DispatcherTimer();
 const string ink="#0F1B17",light="#F4F1DF",green="#B8DC9A",muted="#A6BBAE",plate="#192C25",gold="#EDC27A";
 static Brush B(string c){return (Brush)new BrushConverter().ConvertFromString(c);}
 T At<T>(T el,double x,double y)where T:FrameworkElement{Canvas.SetLeft(el,x);Canvas.SetTop(el,y);canvas.Children.Add(el);return el;}
 Border Box(int x,int y,int w,int h,string c,int radius=0){return At(new Border{Width=w,Height=h,Background=B(c),CornerRadius=new CornerRadius(radius)},x,y);}
 void Label(string s,int x,int y,int size,string c,bool bold=false){At(new TextBlock{Text=s,FontSize=size,Foreground=B(c),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal},x,y);}
 Button Btn(string s,int x,int y,int w,int h,string bg,string fg,Action click){
 var el=new Button{Content=s,Background=B(bg),Foreground=B(fg),FontSize=13,FontWeight=FontWeights.SemiBold,Width=w,Height=h,Cursor=Cursors.Hand};
 el.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='7'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate>");
 el.MouseEnter+=delegate{el.Opacity=.74;};el.MouseLeave+=delegate{el.Opacity=1;};el.Click+=delegate{click();};return At(el,x,y);}
 void Tree(double x,double y,double h,string color){
 At(new System.Windows.Shapes.Path{Data=Geometry.Parse("M 10,0 L 3,15 6,15 1,25 5,25 0,35 9,35 9,40 11,40 11,35 20,35 15,25 19,25 14,15 17,15 Z"),Fill=B(color),Stretch=Stretch.Fill,Height=h,Width=h*.56},x,y-h);}
 void Forest(){
 foreach(string line in "Perfil=NaturalEnhanced IntensidadSolar=0.94 IntensidadAmbiente=1.06 Saturacion=1.04 Contraste=1.02 Transmision=1.08 AjusteEV=-0.04 AireLimpio=0 LuzEnSombras=1 LuzSuave=1 IntensidadNiebla=0.94 QuitarBloom=1 Calidez=0.65 BrilloBruma=0.85 FuerzaSombra=0.88 AlcanceSombra=0".Split(' ')){
 var a=line.Split('=');v[a[0]]=a[1];}
 }
 void Paint(string msg=null){
 canvas.Children.Clear();Box(0,0,534,608,ink);Box(0,0,534,104,"#213C32");
 At(new System.Windows.Shapes.Ellipse{Width=57,Height=57,Fill=B(gold)},368,19);
 At(new System.Windows.Shapes.Path{Data=Geometry.Parse("M215,104 L318,53 362,77 421,43 534,89 534,104Z"),Fill=B("#466250")},0,0);
 for(int i=0;i<18;i++)Tree(247+i*16,104,22+(i*23)%38,"#2E4A3C");
 for(int i=0;i<14;i++)Tree(262+i*19,104,23+(i*17)%45,ink);
 Label("THE FOREST    /    JC",26,19,12,green,true);Label("Mis mods",24,37,32,light,true);
 Btn("×",487,11,34,30,ink,light,delegate{Close();});
 for(int i=0;i<pages.Length;i++){int j=i;Btn(pages[i],22+83*i,116,75,34,i==page?green:plate,i==page?ink:light,delegate{page=j;Paint();});}
 int y=166;
 foreach(string row in items[page]){
 var a=row.Split('|');string k=a[0];bool sw=a.Length==3;
 var opts=sw?new[]{"0","1"}:a[3].Split(',');var names=sw?new[]{"No","Sí"}:a[4].Split(',');
 int idx=Array.IndexOf(opts,v[k]);bool on=idx>0;
 Box(22,y,490,51,plate,7);Label(a[1],36,y+5,14,light,true);Label(a[2],36,y+26,12,muted);
 var key=Btn(sw?"":(idx<0?v[k]:names[idx])+"    ›",sw?445:376,y+10,sw?52:121,31,sw&&on?green:"#30483D",sw?ink:light,delegate{v[k]=opts[(idx+1)%opts.Length];Paint();});
 if(sw){var toggle=new Canvas{Width=44,Height=23};var circle=new System.Windows.Shapes.Ellipse{Height=21,Width=21,Fill=B(on?ink:light)};Canvas.SetLeft(circle,on?22:1);Canvas.SetTop(circle,1);toggle.Children.Add(circle);key.Content=toggle;}
 key.ToolTip=a[1]+" · "+(idx<0?v[k]:names[idx]);if(initial[k]!=v[k])Box(22,y+10,3,31,gold,1);
 y+=57;}
 int n=v.Count(x=>x.Value!=initial[x.Key]);bool open=Playing();
 string status=msg??(open?"Juego abierto. Aplica los cambios al salir.":n==0?"Sin cambios pendientes.":n+" cambio(s) para el próximo inicio.");
 if(msg==null&&page==0&&v["JCBP"]=="0")status="Activa Rendimiento para usar el perfil de carga gráfica.";
 if(msg==null&&page>=2&&v["Perfil"]=="Vanilla")status="Activa Mejoras visuales en Mods para usar estos efectos.";
 if(msg==null&&page==5&&(v["JCBP"]=="0"||v["Motor"]=="0"))status="Para las sombras activa Rendimiento y un perfil Motor.";
 if(msg==null&&page==4&&v["AireLimpio"]=="1")status="Desactiva Aire limpio en Imagen para recuperar la bruma.";
 if(page>=4)Btn("Perfil Bosque",164,548,150,39,plate,green,delegate{Forest();Paint();});
 Label(status,24,516,13,muted);Btn("Deshacer",22,548,132,39,plate,light,delegate{v=new Dictionary<string,string>(initial);Paint();});
 Btn(open?"Aplicar al salir":"Aplicar cambios",324,548,188,39,n>0?green:"#43574B",n>0?ink:muted,delegate{if(n>0)Apply();});
 }
 void Apply(){
 if(int.Parse(v["JCMIC"])<int.Parse(initial["JCMIC"])&&MessageBox.Show("Guarda los objetos sobrantes en un soporte antes de reducir la mochila. ¿Continuar?","Capacidad de mochila",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
 busy=true;canvas.IsEnabled=false;
 if(Playing()){waiting=true;WindowState=WindowState.Minimized;timer.Start();}else StartSave();}
 void StartSave(){
 waiting=false;timer.Stop();Paint("Aplicando cambios…");
 ThreadPool.QueueUserWorkItem(delegate{
 string msg="Cambios aplicados. Listos para el próximo inicio.";
 try{Save();}catch(Exception e){msg=e.Message;}
 Dispatcher.BeginInvoke(new Action(delegate{busy=false;canvas.IsEnabled=true;try{LoadValues();}catch{Close();return;}Paint(msg);WindowState=WindowState.Normal;Activate();}));
 });}
 public PanelJC(){
 LoadValues();Title="JC Mods · The Forest";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
 WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B(ink);
 double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-20)/608,(SystemParameters.WorkArea.Width-20)/534));Width=534*scale;Height=608*scale;
 Content=new Viewbox{Child=canvas};FontFamily=new FontFamily("Segoe UI");
 MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){if(e.GetPosition(canvas).Y<104)DragMove();};
 KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape||e.Key==Key.F6)Close();};
 Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){if(busy&&!waiting)e.Cancel=true;};
 timer.Interval=TimeSpan.FromSeconds(1);timer.Tick+=delegate{if(!Playing())StartSave();};
 StateChanged+=delegate{if(waiting&&WindowState==WindowState.Normal){timer.Stop();waiting=busy=false;canvas.IsEnabled=true;Paint("Espera cancelada. Tus cambios siguen en el panel.");}};
 Paint();}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [STAThread]static int Main(string[] args){
 try{
 bool first;using(var mutex=new Mutex(true,"Local\\JCModsForestPanel",out first)){
 if(!first){foreach(var p in Process.GetProcessesByName("PanelJC"))if(p.MainWindowHandle!=IntPtr.Zero){ShowWindow(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);}return 0;}
 var app=new Application();var panel=new PanelJC();

 app.Run(panel);return 0;}
 }catch(Exception ex){if(args.Length==0)MessageBox.Show(ex.Message,"JC Mods");else File.WriteAllText(home+"error-panel.log",ex.ToString());return 1;}}
}
