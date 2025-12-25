using System.Diagnostics;

namespace Apptonewversion
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            this.Icon = Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath);
        }
        public void Copy(string source,string destination,ref long copied,ref bool Done)
        {
            Done=false;
            byte[] buffer = new byte[4096];

            using var src = File.OpenRead(source);
            if (File.Exists(destination))
            {
                File.Delete(destination);
            }
            using var dst = File.Create(destination);

            int read;
            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
            {
                dst.Write(buffer, 0, read);
                copied += read;
            }
            Done = true;
        }
        bool IsFileLocked(string filePath)
        {
            try
            {
                using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    // If we get here, file is not locked
                    return false;
                }
            }
            catch (IOException)
            {
                // File is locked
                return true;
            }
        }
        bool IsFileLockedForWrite(string filePath)
        {
            try
            {
                using (var stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    // Able to open for write → file not locked
                    return false;
                }
            }
            catch (IOException)
            {
                // File is locked → still in use
                return true;
            }
        }
        public void RunProcess(string yPath)
        {
            var psi = new ProcessStartInfo
            {
                FileName = yPath,
                WorkingDirectory = Path.GetDirectoryName(yPath)
            };
            Process.Start(psi);
        }
        long Totalbytes = 100000000000;
        long loadedbytes = 0;
        string DataPath = "";
        string MSG = "";
        int err = -1;
        private void Form1_Load(object sender, EventArgs e)
        {
            var prevPath = Directory.GetCurrentDirectory();
            prevPath = Directory.GetParent(prevPath) + "/";
            DataPath = File.ReadAllText($"{prevPath}DataPath.txt");
            if (DataPath.Length > 0) DataPath = DataPath.Replace("\\", "/").Trim('/') + "/";
            var vs = File.ReadAllLines($"{DataPath}Latest version.txt");
            var v = Convert.ToDouble(vs[0]);
            var vpath = vs[1];
            Task.Run(() =>
            {
            bool islocked = IsFileLockedForWrite($"{prevPath}Maps Maker.dll");
                //isRunning = true;
                while (islocked)
                {
                    islocked = IsFileLockedForWrite($"{prevPath}Maps Maker.dll");
                    MSG = "Please close the app to start the update !";
                    err = 1;
                    Thread.Sleep(100);
                    //isRunning = true;
                }
                MSG = $"Update to Version {v} has been started";
                err = 0;
                try
                {
                    //First load all data
                    var dirc = DataPath + vpath;
                    var files=Directory.GetFiles(dirc);
                    Totalbytes = 0;
                    for (int i = 0; i < files.Length; i++)
                    {
                        Totalbytes += new FileInfo(files[i]).Length;
                    }
                    string dstexe = "";
                    for (int i = 0; i < files.Length; i++) 
                    {
                        var file=files[i].Replace('\\','/');
                        var destination = file.Split('/').Last();
                        var dst= prevPath+destination;
                        if (dst.ToLower().EndsWith(".exe"))
                        {
                            dstexe = dst;
                        }
                        long last = loadedbytes + 0;
                        var sz= new FileInfo(files[i]).Length;
                        bool Done=false;
                        Task.Run(() => Copy(file, dst, ref loadedbytes, ref Done));
                        while (!Done)
                        {
                            Thread.Sleep(1);
                            MSG = $"[{v}] Copying file {destination} {loadedbytes-last}/{sz} Total {loadedbytes}/{Totalbytes}";
                        }
                        MSG = $"[{v}] Copying file {destination} {loadedbytes - last}/{sz} Total {loadedbytes}/{Totalbytes}";
                        Thread.Sleep(10);
                    }
                    MSG = $"Update to Version {v} is Complete!";
                    err = -3;
                    if (dstexe.Length >0)
                        RunProcess(dstexe);
                    Thread.Sleep(5000);
                    Application.Exit();
                }
                catch (Exception ex)
                {
                    MSG = $"Update has failed Error: {ex}";
                    err = 1;
                }
            });
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (Totalbytes >= loadedbytes)
            {
                progressBar1.Maximum=(int)(Totalbytes/10000)+1;
                progressBar1.Value=(int)(loadedbytes/10000)+1;
                label1.Text = MSG;
                label1.ForeColor = (err > 0) ? Color.Red : Color.Orange;
                if (err < -2)
                {
                    label1.ForeColor = Color.DarkGreen;
                }
            }
        }
    }
}
