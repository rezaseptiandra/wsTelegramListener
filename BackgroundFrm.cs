using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace wsTelegramListener
{
    public partial class BackgroundFrm : Form
    {
        private TelegramListener _listener;
        private System.Timers.Timer _timer;
        private readonly object _lockObj = new object();
        private bool _running = false;
        List<string> appsList;
        string pathBlocker;


        // Deklarasi komponen Tray
        private NotifyIcon ikonTray;
        private ContextMenu menuTray; 
        private MenuItem _menuShow;
        private MenuItem _menuHide; 
        
        private bool _allowVisible = false;


        public BackgroundFrm()
        {
            InitializeComponent();


            ProxyHelper.SetProxy(true,"211.32.12.11:8399");

            return;
            // 1. Hilangkan tombol Minimize, Maximize, dan tombol X di pojok kanan atas
            this.ControlBox = false;

            // 1. Sembunyikan dari Taskbar bawah
            this.ShowInTaskbar = false;

            // 2. Siapkan Menu Klik Kanan (Context Menu)
            menuTray = new ContextMenu();

            _menuShow = new MenuItem("Show Dashboard", OnBukaLog);
            _menuHide = new MenuItem("Hide Dashboard", OnHideUiClicked);
            menuTray.MenuItems.Add(_menuShow);
            menuTray.MenuItems.Add(_menuHide);
            //menuTray.MenuItems.Add("-"); // Garis pemisah (Separator)
            //menuTray.MenuItems.Add("Matikan Bot", OnExit);

            // 3. Konfigurasi Ikon Tray
            ikonTray = new NotifyIcon();
            ikonTray.Text = "Telegram Bot Master"; // Teks saat mouse di-hover

            // PENTING: Harus diberi ikon agar muncul. Kita pakai ikon bawaan Windows dulu.
            ikonTray.Icon = SystemIcons.Application;

            ikonTray.ContextMenu = menuTray;


            ikonTray.Visible = true; // Tampilkan di pojok kanan bawah


            pathBlocker = getPathBlocker();
            var token = "7097364103:AAG8axU15PzLkhEvs6WuW7_mx7TMU7cgWVQ";
            _listener = new TelegramListener(token, "C:\\Logs\\TelegramBotService.txt");
            _listener.Start();

            _timer = new System.Timers.Timer(1000); // 1 detik
            _timer.Elapsed += Timer_Elapsed;
            _timer.AutoReset = true;
            _timer.Start();
        }



        //protected override void ()
        //{
        //    if (_listener != null)
        //    {
        //        _listener.Stop();
        //        _listener.Dispose();
        //        _listener = null;
        //    }
        //    _timer?.Stop();
        //    _timer?.Dispose();
        //}

        private void Timer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (_lockObj)
            {
                if (_running) return;
                _running = true;
            }

            try
            {

                appsList = readListApp();

                foreach (var app_ in appsList)
                {
                    string procName = app_;

                    var processes = Process.GetProcessesByName(procName);
                    if (processes.Length > 0)
                    {
                        try
                        {

                            UpdateSubstractSecond();
                            if (GetRemainingSecond() <= (5 * 60))
                            {

                                var proc = Process.GetProcessesByName("BillingBlockerRZ");
                                if (proc.Length == 0)
                                {
                                    Logging("Detected");
                                    Process.Start(pathBlocker);
                                    //SessionBypasser.JalankanKeLayarUser(pathBlocker); 
                                    Logging("Success open " + pathBlocker);
                                }

                            }

                            //EventLog.WriteEntry("MyService", $"Started {exePath}", EventLogEntryType.Information);
                            break;

                        }
                        catch (Exception ex)
                        {
                            EventLog.WriteEntry("MyService", $"Failed to start {pathBlocker}: {ex.Message}", EventLogEntryType.Error);
                            Logging("Error " + ex.Message);
                            break;
                        }
                    }
                    // kalau sudah ada → ignore
                }

            }
            finally
            {
                lock (_lockObj) { _running = false; }
            }
        }
        public List<string> readListApp()
        {
            var results = new List<string>();
            string connectionString = "Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp";

            // Gunakan string verbatim (@"...") agar query SQL mudah dibaca
            string query = @"select val from ListAPP;";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Menambahkan parameter dari input user

                    try
                    {

                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                // Assuming the column is string type
                                results.Add(reader.GetString(0));

                                // Or safer if type is uncertain:
                                // results.Add(reader[0].ToString());
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }



            return results;
        }
        public void UpdateSubstractSecond()
        {
            string connectionString = "Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp";

            // Gunakan string verbatim (@"...") agar query SQL mudah dibaca
            string query = @"IF NOT EXISTS (SELECT 1 FROM QuotaTimer WHERE CAST(DateQuota AS DATE) = CAST(GETDATE() AS DATE))
                                BEGIN
                                    INSERT INTO QuotaTimer 
                                    VALUES (GETDATE(),0,3); 
                                END            

                            UPDATE QuotaTimer SET 
                                Remaining = Remaining - 1                     
                                WHERE CAST(DateQuota AS DATE) = CAST(GETDATE() AS DATE);";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Menambahkan parameter dari input user

                    try
                    {
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }
        }

        //

        public void KillAppSafely(string procname)
        {
            var processes = Process.GetProcessesByName(procname);
            foreach (var proc in processes)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        // coba tutup dengan cara normal
                        if (proc.CloseMainWindow())
                        {
                            proc.WaitForExit(5000); // tunggu max 5 detik
                        }

                        // kalau masih hidup → paksa kill
                        if (!proc.HasExited)
                        {
                            proc.Kill();
                            proc.WaitForExit(5000);
                        }
                    }
                }
                catch (Exception ex)
                {
                }
            }
        }
        private int GetRemainingSecond()
        {
            var strQry = @"SELECT TOP 1 REMAINING FROM QuotaTimer WHERE CAST(DateQuota AS DATE) = CAST(GETDATE() AS DATE)
                            ";


            using (var conn = new SqlConnection("Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp"))
            using (var cmd = new SqlCommand(strQry, conn))
            {
                conn.Open();
                return (int)cmd.ExecuteScalar();
            }
        }
        private string getPathBlocker()
        {
            var strQry = @"select val from paramconfig where id = 'PATHBLOCKER'";


            using (var conn = new SqlConnection("Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp"))
            using (var cmd = new SqlCommand(strQry, conn))
            {
                conn.Open();
                return cmd.ExecuteScalar().ToString();
            }
        }

        void Logging(string LogMessage)
        {

            string connectionString = "Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp";

            // Gunakan string verbatim (@"...") agar query SQL mudah dibaca
            string guidID = Guid.NewGuid().ToString().Replace("-", "");
            string query = @"INSERT INTO LogWS VALUES('" + guidID + "','" + LogMessage + "');";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Menambahkan parameter dari input user

                    try
                    {
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }
        }

      

        //// 3. Trik Pro: Sembunyikan dari layar transisi Alt+Tab
        //protected override CreateParams CreateParams
        //{
        //    get
        //    {
        //        CreateParams cp = base.CreateParams;
        //        // Menambahkan flag WS_EX_TOOLWINDOW (0x00000080)
        //        // Ini membuat Windows menganggap form ini sebagai "Tool Window" 
        //        // sehingga otomatis dihilangkan dari menu Alt+Tab.
        //        cp.ExStyle |= 0x80;
        //        return cp;
        //    }
        //}

        //// 4. Kebal dari eksekusi Alt+F4 atau perintah Close lainnya
        //private void FormPemantau_FormClosing(object sender, FormClosingEventArgs e)
        //{
        //    // Jika yang mencoba menutup adalah User (bukan karena Windows sedang Shutdown)
        //    if (e.CloseReason == CloseReason.UserClosing)
        //    {
        //        e.Cancel = true; // Batalkan niat penutupan!
        //    }
        //}

        //protected override void SetVisibleCore(bool value)
        //{
        //    // Mengabaikan perintah 'value' dari OS dan selalu memaksa 'false'
        //    // Form akan berjalan di memori, tapi wujudnya 100% gaib.
        //    base.SetVisibleCore(false);
        //}


        // Fungsi saat menu "Matikan Bot" diklik
        private void OnExit(object sender, EventArgs e)
        {
            // Wajib disembunyikan dulu sebelum mati agar tidak jadi "Ghost Icon" di tray
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Dispose();
                _listener = null;
            }
            _timer?.Stop();
            _timer?.Dispose();
            ikonTray.Visible = false;
            KillAppSafely("BillingBlockerRZ");
            Application.Exit();
        }

        // Fungsi saat menu "Buka Folder Log" diklik
        private void OnBukaLog(object sender, EventArgs e)
        {
            _allowVisible = true;

            // Display the form and bring it to the front
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
            //this.ShowInTaskbar = true;

            UpdateMenuState();
        }

        private void OnHideUiClicked(object sender, EventArgs e)
        {
            _allowVisible = false;

            // Hide the form from screen and taskbar
            this.Hide();
            this.ShowInTaskbar = false;

            UpdateMenuState();
        }

        private void UpdateMenuState()
        {
            _menuShow.Enabled = !_allowVisible;
            _menuHide.Enabled = _allowVisible;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                //if (!_allowVisible)
                //{
                //    cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW
                //}

                cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        // Completely block or allow the OS to render the UI to the screen
        protected override void SetVisibleCore(bool value)
        {
            if (!_allowVisible)
            {
                base.SetVisibleCore(false);
            }
            else
            {
                base.SetVisibleCore(value);
            }
        }

        private void BackgroundFrm_Click(object sender, EventArgs e)
        {
            textBox1.Focus();
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }// --- Action: Detect Enter Key ---
        private void OnCommandInput_KeyDown(object sender, KeyEventArgs e)
        {
            // 1. Check if the pressed key is strictly the Enter key
            if (e.KeyCode == Keys.Enter)
            {
                // 2. CRITICAL: Suppress the default Windows "ding" error sound
                e.SuppressKeyPress = true;

                // 3. Extract the text and remove leading/trailing spaces
                string userInput = textBox1.Text.Trim();

                // 4. Ignore empty inputs to prevent accidental executions
                if (string.IsNullOrEmpty(userInput)) return;

                // 5. Execute your specific logic with the input
                if (userInput.ToLower() == "rezas")
                {
                    OnExitClicked(this, EventArgs.Empty);
                    return; // Stop further execution
                }

                // 6. Clear the TextBox to prepare for the next input
                textBox1.Clear();
            }
        }

        private void OnExitClicked(object sender, EventArgs e)
        {
            // 1. Clean up the system tray icon so it doesn't leave a "ghost"
            if (ikonTray != null)
            {
                ikonTray.Visible = false;
                ikonTray.Dispose();
            }

            // 2. Forcefully terminate the application and all its threads at the OS level
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Dispose();
                _listener = null;
            }
            _timer?.Stop();
            _timer?.Dispose();
            KillAppSafely("BillingBlockerRZ");
            Environment.Exit(0);
        }
    }
}



//    public FormPemantau()
//    {
//        InitializeComponent();

        
//    }

   
//}
