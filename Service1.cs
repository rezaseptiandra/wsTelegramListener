using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace wsTelegramListener
{
    public partial class Service1 : ServiceBase
    {
        private TelegramListener _listener;
        private System.Timers.Timer _timer;
        private readonly object _lockObj = new object();
        private bool _running = false;
        List<string> appsList;
        string pathBlocker;
        public Service1()
        {
            InitializeComponent();
            //pathBlocker = getPathBlocker();
            //var token = "7097364103:AAG8axU15PzLkhEvs6WuW7_mx7TMU7cgWVQ";
            //_listener = new TelegramListener(token, "C:\\Logs\\TelegramBotService.txt");
            //_listener.Start();

            //_timer = new System.Timers.Timer(1000); // 1 detik
            //_timer.Elapsed += Timer_Elapsed;
            //_timer.AutoReset = true;
            //_timer.Start();

            //System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite);


        }


        protected override void OnStart(string[] args)
        {
            pathBlocker = getPathBlocker();
            var token = "7097364103:AAG8axU15PzLkhEvs6WuW7_mx7TMU7cgWVQ";
            _listener = new TelegramListener(token, "C:\\Logs\\TelegramBotService.txt");
            _listener.Start();

            _timer = new System.Timers.Timer(1000); // 1 detik
            _timer.Elapsed += Timer_Elapsed;
            _timer.AutoReset = true;
            _timer.Start();
        }

        protected override void OnStop()
        {
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Dispose();
                _listener = null;
            }
            _timer?.Stop();
            _timer?.Dispose();
        }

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


    }





}
