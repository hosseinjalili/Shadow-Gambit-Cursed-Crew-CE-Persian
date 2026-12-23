using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;

internal static class Patch
{
    internal const string Build = "1.2.133.r40893";
    internal const string Game = "ShadowGambit_TCC.exe";
    internal const string Backup = @"SG_Farsi_Backup_1.2.133\Reviewed";
    const string IndexHash = "c4ffea95ed4764a9f54e5cde50af8d38490dd7cd623de416daccae3e4b80704d";

    class Entry {
        public string file, backup, before, after, actual, delta, hash, temp, rollback;
        public int size;
    }
    static string Hash(Stream stream) {
        using (var alg = SHA256.Create())
            return BitConverter.ToString(alg.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }
    static string Hash(string file) {
        using (var s = File.OpenRead(file)) return Hash(s);
    }
    static Stream Data(string id) {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(id);
        if (stream == null) throw new InvalidDataException("داده‌های بسته ناقص است.");
        return stream;
    }
    static void Check(bool ok, string error) {
        if (!ok) throw new InvalidDataException(error);
    }
    static void CheckGame() {
        var running = Process.GetProcessesByName("ShadowGambit_TCC");
        foreach (Process p in running) p.Dispose();
        Check(running.Length == 0, "ابتدا بازی را کامل ببندید و دوباره تلاش کنید.");
    }
    static void Verify(string path, string expected) {
        Check(File.Exists(path) && Hash(path)==expected, "فایل وجود ندارد یا با نسخهٔ مورد انتظار مطابقت ندارد.\n" + path);
    }
    static void CreatePersian(Entry e) {
        byte[] source = File.ReadAllBytes(e.backup);
        using (var s = Data(e.delta))
        using (var reader = new BinaryReader(s))
        using (var output = new FileStream(e.temp, FileMode.CreateNew, FileAccess.Write)) {
            Check(Hash(s)==e.hash, "داده‌های فارسی‌ساز آسیب دیده است.");
            s.Position=0;
            while (s.Position<s.Length) {
                int count=reader.ReadInt32();
                int length=Math.Abs(count);
                Check(length>0 && length<=e.size-output.Position, "اندازهٔ داده معتبر نیست.");
                if (count<0) {
                    var bytes=reader.ReadBytes(length);
                    Check(bytes.Length==length, "بخشی از داده‌ها ناقص است.");
                    output.Write(bytes,0,length);
                } else {
                    int offset=reader.ReadInt32();
                    output.Write(source,offset,length);
                }
            }
            Check(output.Position==e.size, "اندازهٔ فایل ساخته‌شده نادرست است.");
            output.Flush(true);
        }
    }

    static void SaveOriginal(Entry e) {
        if (!File.Exists(e.backup)) {
            Verify(e.file,e.before);
            Directory.CreateDirectory(Path.GetDirectoryName(e.backup));
            string temp=Path.Combine(Path.GetDirectoryName(e.backup),Path.GetRandomFileName());
            try {
                File.Copy(e.file,temp);
                Verify(temp,e.before);
                File.Move(temp,e.backup);
            } finally { Cleanup(temp); }
        }
        Verify(e.backup,e.before);
    }
    static void Cleanup(string path) {
        if (path!=null && File.Exists(path)) {
            try { File.Delete(path); } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
    }
    internal static string Run(string folder, bool install, Action<int,string> progress) {
        CheckGame();
        string root=Path.GetFullPath(folder);
        string version=Path.Combine(root,"MiVersion");
        Check(File.Exists(Path.Combine(root,Game)) && File.Exists(version),
            "پوشهٔ اصلی بازی را که فایل ShadowGambit_TCC.exe در آن قرار دارد انتخاب کنید.");
        Check(File.ReadAllText(version).StartsWith(Build+".",StringComparison.Ordinal),
            "این فارسی‌ساز برای نسخهٔ ویندوز "+Build+" ساخته شده است. نسخهٔ بازی شما متفاوت است.");
        string aa=Path.Combine(root,@"ShadowGambit_TCC_Data\StreamingAssets\aa");
        string[] lines;
        using (var s=Data("manifest.txt")) {
            Check(Hash(s)==IndexHash, "فهرست فایل‌های بسته آسیب دیده است.");
            s.Position=0;
            using (var reader=new StreamReader(s,Encoding.ASCII))
                lines=reader.ReadToEnd().TrimEnd('\n').Split('\n');
        }
        Check(lines.Length==78, "فهرست فایل‌های بسته ناقص است.");
        var todo=new List<Entry>();
        for (int i=0;i<lines.Length;i++) {
            progress(20*i/lines.Length,"بررسی نسخه و فایل‌های بازی");
            var p=lines[i].Split('|');
            string rel=p[0].Replace('/','\\');
            var e=new Entry {
                file=Path.Combine(aa,rel),backup=Path.Combine(root,Backup,rel),
                before=p[1],after=p[2],hash=p[3],size=int.Parse(p[4],CultureInfo.InvariantCulture),
                delta=i.ToString("D3",CultureInfo.InvariantCulture)+".delta"
            };
            Check(File.Exists(e.file), "فایل پیدا نشد. وجود هر دو افزونهٔ داستانی را بررسی کنید.\n"+rel);
            e.actual=Hash(e.file);
            Check(e.actual==e.before || e.actual==e.after,
                "این فایل با نسخهٔ آزمایش‌شده مطابقت ندارد. نسخهٔ بازی یا مودهای نصب‌شده را بررسی کنید.\n"+rel);
            if (e.actual==e.after || (install && File.Exists(e.backup))) Verify(e.backup,e.before);
            if (e.actual==(install ? e.after:e.before)) continue;
            string parent=Path.GetDirectoryName(e.file);
            e.temp=Path.Combine(parent,Path.GetRandomFileName());
            e.rollback=Path.Combine(parent,Path.GetRandomFileName());
            todo.Add(e);
        }
        if (todo.Count==0) return install ? "فارسی‌ساز از قبل فعال است." : "فایل‌های بازی از قبل انگلیسی هستند.";
        if (install) {
            for (int i=0;i<todo.Count;i++) {
                progress(20+20*i/todo.Count,"تهیه و بررسی نسخهٔ پشتیبان انگلیسی");
                SaveOriginal(todo[i]);
            }
        }
        var changed=new Stack<Entry>();
        try {
            for (int i=0;i<todo.Count;i++) {
                var e=todo[i];
                progress(40+35*i/todo.Count,install ? "ساخت فایل‌های فارسی" : "آماده‌سازی فایل‌های انگلیسی");
                if (install) CreatePersian(e); else File.Copy(e.backup,e.temp);
                Verify(e.temp, install ? e.after:e.before);
            }
            CheckGame();
            for (int i=0;i<todo.Count;i++) {
                var e=todo[i];
                progress(75+24*i/todo.Count,"جایگزینی و بررسی نهایی فایل‌ها");
                Verify(e.file,e.actual);
                File.Replace(e.temp,e.file,e.rollback);
                changed.Push(e);
                Verify(e.file,install ? e.after:e.before);
            }
        } catch (Exception ex) {
            var failed=new List<string>();
            foreach (var e in changed) {
                try {
                    Verify(e.rollback,e.actual);
                    File.Replace(e.rollback,e.file,null);
                    Verify(e.file,e.actual);
                } catch { failed.Add(e.file); }
            }
            if (failed.Count!=0) throw new IOException("بازگردانی خودکار کامل نشد. بازی را اجرا نکنید. نسخهٔ پشتیبان را نگه دارید.\n"+failed[0]+"\n"+ex.Message);
            throw new IOException("عملیات کامل نشد. فایل‌های بازی در وضعیت اولیه هستند.\n"+ex.Message);
        } finally {
            foreach (var e in todo) Cleanup(e.temp);
        }
        foreach (var e in changed) Cleanup(e.rollback);
        progress(100,"انجام شد");
        return install ? "نصب موفق بود. زبان متن بازی را روی English بگذارید و زیرنویس‌ها را فعال کنید."
                       : "فایل‌های انگلیسی و فونت اصلی بازی بازگردانده شدند.";
    }
}
