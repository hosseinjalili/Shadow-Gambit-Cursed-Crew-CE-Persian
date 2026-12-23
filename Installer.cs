using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyTitle("Shadow Gambit | Persian Patch")]
[assembly: System.Reflection.AssemblyDescription("فارسی‌ساز غیررسمی شدو گمبیت")]
internal sealed class Installer : Form {
    readonly TextBox path = new TextBox();
    readonly ProgressBar bar = new ProgressBar();
    readonly Label state = new Label();
    readonly Button browse = new Button(), install = new Button(), restore = new Button();
    bool busy;
    readonly Color ink=Color.FromArgb(11,35,38), sea=Color.FromArgb(22,61,65),
        gold=Color.FromArgb(255,209,127), paper=Color.FromArgb(243,242,223);
    T Place<T>(T c,int x,int y,int w,int h,string text) where T:Control {
        c.SetBounds(x,y,w,h);
        c.Text=text;
        Controls.Add(c);
        return c;
    }
    void MakeButton(Button b,int x,int y,int w,string caption,Color bg,Color fg) {
        b.FlatStyle=FlatStyle.Flat;
        b.FlatAppearance.BorderSize=0;
        b.BackColor=bg;
        b.ForeColor=fg;
        b.Cursor=Cursors.Hand;
        b.Font=new Font(Font,FontStyle.Bold);
        Place(b,x,y,w,42,caption);
    }
    Label Line(int y,int h,string text) {
        Label l=Place(new Label(),26,y,568,h,text);
        l.TextAlign=ContentAlignment.MiddleRight;
        l.RightToLeft=RightToLeft.Yes;
        return l;
    }
    Installer() {
        Text="Shadow Gambit  |  فارسی‌ساز";
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        BackColor=ink;
        ForeColor=paper;
        Font=new Font("Tahoma",10.5f);
        ClientSize=new Size(620,395);
        var title=Line(16,45,"فارسی‌ساز  |  Shadow Gambit");
        title.Font=new Font("Tahoma",17f,FontStyle.Bold);
        title.ForeColor=gold;
        Line(61,28,"نسخهٔ ویندوز  "+Patch.Build+"    •    زیرنویس، راهنما و داستان خدمه");
        Line(100,27,"بازی را ببندید و فایل اجرایی آن را انتخاب کنید.");
        MakeButton(browse,26,135,138,"انتخاب بازی",sea,paper);
        browse.Click+=delegate {
            using (var dlg=new OpenFileDialog()) {
                dlg.Title="فایل اصلی بازی را انتخاب کنید";
                dlg.Filter="Shadow Gambit|ShadowGambit_TCC.exe";
                if (Directory.Exists(path.Text)) dlg.InitialDirectory=path.Text;
                if (dlg.ShowDialog(this)==DialogResult.OK)
                    path.Text=Path.GetDirectoryName(dlg.FileName);
            }
        };
        Place(path,176,143,418,30,"");
        path.Font=new Font("Segoe UI",10.5f);
        string here=AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(here,Patch.Game))) path.Text=here;
        else {
            var parent=new DirectoryInfo(here).Parent;
            if (parent!=null && File.Exists(Path.Combine(parent.FullName,Patch.Game))) path.Text=parent.FullName;
        }
        Line(182,46,"پیش از نصب، از فایل‌های اصلی در پوشهٔ بازی پشتیبان می‌گیریم. این پوشه را برای بازگردانی انگلیسی نگه دارید.");
        MakeButton(install,318,242,276,"نصب فارسی",gold,ink);
        MakeButton(restore,26,242,276,"بازگردانی انگلیسی",sea,paper);
        install.Click+=delegate { Start(true); };
        restore.Click+=delegate { Start(false); };
        Place(bar,26,307,568,9,"");
        Place(state,26,325,568,52,"آمادهٔ بررسی فایل‌ها");
        state.RightToLeft=RightToLeft.Yes;
        state.TextAlign=ContentAlignment.TopRight;
        FormClosing+=delegate(object sender, FormClosingEventArgs e) { if (busy) e.Cancel=true; };
    }
    void Start(bool fa) {
        if (busy) return;
        var folder=path.Text.Trim().Trim('"');
        if (folder=="") { browse.PerformClick(); folder=path.Text.Trim().Trim('"'); }
        if (folder=="") return;
        busy=true;
        install.Enabled=restore.Enabled=browse.Enabled=path.Enabled=false;
        new Thread(new ThreadStart(delegate {
            string result;
            bool failed=false;
            try {
                result=Patch.Run(folder,fa,delegate(int n,string msg){
                    BeginInvoke(new Action(delegate {bar.Value=n;state.Text=msg;}));
                });
            } catch(Exception e) {result=e.Message;failed=true;}
            BeginInvoke(new Action(delegate {
                bar.Value=failed?0:100;
                state.Text=failed?"عملیات متوقف شد. جزئیات را در پیام خطا بخوانید.":result;
                busy=false;
                install.Enabled=restore.Enabled=browse.Enabled=path.Enabled=true;
                if (failed) MessageBox.Show(this,result,"خطا",MessageBoxButtons.OK,MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1,MessageBoxOptions.RtlReading|MessageBoxOptions.RightAlign);
            }));
        })).Start();
    }
    [STAThread]
    static int Main(string[] args) {
        using (var gate=new Mutex(false,@"Local\ShadowGambitPersian133")) {
            try {
                if (!gate.WaitOne(0)) {
                    if (args.Length==0) MessageBox.Show("فارسی‌ساز از قبل باز است.");
                    return 2;
                }
            } catch(AbandonedMutexException) {}
            try {
                if (args.Length!=0) {
                    if (args.Length!=2 || (args[0]!="--install" && args[0]!="--restore")) return 2;
                    try {Patch.Run(args[1],args[0]=="--install",(n,t)=>{});return 0;}
                    catch (Exception ex) {Console.Error.WriteLine(ex.Message);return 1;}
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Installer());
                return 0;
            } finally { gate.ReleaseMutex(); }
        }
    }
}
