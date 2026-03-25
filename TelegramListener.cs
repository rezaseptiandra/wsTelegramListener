using System;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Reflection.Emit;
using System.Security.Policy;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace wsTelegramListener
{
    public class TelegramListener : IDisposable
    {
        private readonly string _token;
        private readonly string _logFile;
        private ITelegramBotClient _botClient;
        private CancellationTokenSource _cts;
        private bool _isRunning;

        public TelegramListener(string token, string logFilePath = "TelegramBotLog.txt")
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new ArgumentException("Token must be provided", nameof(token));

            _token = token;
            _logFile = logFilePath;
            _isRunning = false;
        }

        /// <summary>
        /// Start receiving updates. Safe to call from OnStart or Main.
        /// </summary>
        public void Start()
        {
            if (_isRunning) return;

            _cts = new CancellationTokenSource();
            _botClient = new TelegramBotClient(_token);

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>() // semua jenis update
            };

            // StartReceiving runs polling in background
            _botClient.StartReceiving(
                HandleUpdateAsync,
                HandleErrorAsync,
                receiverOptions,
                _cts.Token
            );

            // Fire-and-forget: get bot info and log
            Task.Run(async () =>
            {
                try
                {
                    var me = await _botClient.GetMe();
                    Log($"Bot started: {me.Username} (id: {me.Id})");
                }
                catch (Exception ex)
                {
                    Log("Failed to get bot info: " + ex);
                }
            });

            _isRunning = true;
        }

        /// <summary>
        /// Stop receiving updates. Safe to call from OnStop or before exit.
        /// </summary>
        public void Stop()
        {
            if (!_isRunning) return;

            try
            {
                _cts.Cancel();
            }
            catch (Exception ex)
            {
                Log("Error cancelling token: " + ex);
            }

            _isRunning = false;
            Log("Bot stopped.");
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (update == null) return;
            if (update.Message == null) return;

            var message = update.Message;
            if (message.Text == null) return;

            var chatId = message.Chat.Id;
            var text = message.Text;
            string reply = "";
            Log($"Received from {chatId}: {text}");

            try
            {
                if (message.Text.Trim().ToLower() == "t")
                {

                    var _remaining = TimeSpan.FromSeconds(GetRemainingSecond());                    
                    reply = _remaining.ToString(@"hh\:mm\:ss");
                }
                else if (text.Trim().ToLower().Substring(0, 4) == "addm")
                {
                    string inpt = Regex.Replace(text.Trim().ToLower(), @"[^\d]", "");
                    if (!string.IsNullOrEmpty(inpt))
                    {
                        UpdateQuota(Convert.ToInt16(inpt), true,true);
                        var _remaining = TimeSpan.FromSeconds(GetRemainingSecond());
                        reply = _remaining.ToString(@"hh\:mm\:ss");
                    }
                    else
                    {
                        reply = "input salah";
                    }


                }
                else if (text.Trim().ToLower().Substring(0, 4) == "addq")
                {
                    string inpt = Regex.Replace(text.Trim().ToLower(), @"[^\d]", "");
                    if (!string.IsNullOrEmpty(inpt))
                    {
                        UpdateQuota(Convert.ToInt16(inpt), false, true);
                        var _remaining = TimeSpan.FromSeconds(GetRemainingSecond());
                        reply = _remaining.ToString(@"hh\:mm\:ss");
                    }
                    else
                    {
                        reply = "input salah";
                    }


                }
                else if(text.Trim().ToLower().Substring(0, 4)=="setm")
                {
                    string inpt = Regex.Replace(text.Trim().ToLower(), @"[^\d]", "");
                    if (!string.IsNullOrEmpty(inpt)) {
                        UpdateQuota(Convert.ToInt16(inpt),true);
                        var _remaining = TimeSpan.FromSeconds(GetRemainingSecond());
                        reply = _remaining.ToString(@"hh\:mm\:ss");
                    }
                    else
                    {
                        reply = "input salah";
                    }
                   

                }
                else if (text.Trim().ToLower().Substring(0, 4) == "setq")
                {
                    string inpt = Regex.Replace(text.Trim().ToLower(), @"[^\d]", "");
                    if (!string.IsNullOrEmpty(inpt))
                    {
                        UpdateQuota(Convert.ToInt16(inpt));
                        var _remaining = TimeSpan.FromSeconds(GetRemainingSecond());
                        reply = _remaining.ToString(@"hh\:mm\:ss");
                    }
                    else
                    {
                        reply = "input salah";
                    }
                }   
            }
            catch { }

            try
            {
                // Versi 22.x: SendMessage (tanpa Async suffix)
                await botClient.SendMessage(
                  chatId: chatId,
                  text: "t - untuk melihat sisa timer\n" +
                        "addm <spasi> <angka dalam menit> untuk add sisa menit\n" +
                        "add1 <spasi> <angka dalam quota> untuk add sisa quota\n" +
                        "setm <spasi> <angka dalam menit> untuk set sisa menit\n" +
                        "setq <spasi> <angka kuota> untuk set kuota credit \n ------------- \n\n"+ reply,
                  cancellationToken: cancellationToken
              );

            }
            catch (Exception ex)
            {
                Log("Error sending message: " + ex);
            }
        }


        private void netOffOn(bool OnOff)
        {
            var proxy = new WebProxy("http://127.0.0.1:8080", true);

            proxy.BypassList = new string[]
            {
                ".*telegram\\.org",
                ".*telegram\\.com",
                ".*t\\.me",
                ".*telegram-cdn\\.org"
            };

            proxy.BypassProxyOnLocal = false;

            proxy.Credentials = CredentialCache.DefaultCredentials;

            WebRequest.DefaultWebProxy = proxy;


        }
        private Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            string errorMessage;
            var apiEx = exception as ApiRequestException;
            if (apiEx != null)
            {
                errorMessage = "Telegram API Error: [" + apiEx.ErrorCode + "] " + apiEx.Message;
            }
            else
            {
                errorMessage = exception.ToString();
            }

            Log(errorMessage);
            return Task.CompletedTask;
        }

        private void Log(string message)
        {
            try
            {
                var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + message + Environment.NewLine;
                //File.AppendAllText(_logFile, line);
            }
            catch
            {
                // jangan lempar exception dari logger agar tidak mematikan listener
            }
        }

        public void Dispose()
        {
            try
            {
                Stop();
            }
            catch { }

            if (_cts != null)
            {
                _cts.Dispose();
                _cts = null;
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
        public void UpdateQuota(int inputUserValue,bool inMinutes = false, bool isAdd = false)
        {
            string connectionString = "Data Source=DESKTOP-BBG3BAT\\SQLEXPRESS;" +
                "Initial Catalog=MYDB;" +
                "Integrated Security=True;" +
                "Encrypt=True;" +
                "TrustServerCertificate=True;" +
                "Application Name=MyApp";

            // Gunakan string verbatim (@"...") agar query SQL mudah dibaca
            string query;

            if (inMinutes)
            {
                query = @"DECLARE @strParamDuration AS VARCHAR(200);        
                    SET @strParamDuration = '1';" ;


            }
            else
            {
                query = @"DECLARE @strParamDuration AS VARCHAR(200);        
                    SELECT @strParamDuration = val FROM ParamConfig WHERE Id = '1QUOTADURATION';";
            }

            string paramqryminutes = isAdd ? (inMinutes? "Remaining + (@INPUTuser * 60 * CAST(@strParamDuration AS INT))": "Remaining") :  "(60 * CAST(@strParamDuration AS INT))";
            string paramqryQuota = inMinutes ? "":", Quota = " + inputUserValue;
            var qyeryAddOrUpdate = string.Format(@"UPDATE QuotaTimer SET 
                Remaining = {0} {1}      
            WHERE CAST(DateQuota AS DATE) = CAST(GETDATE() AS DATE);", paramqryminutes, paramqryQuota);

            query = query + qyeryAddOrUpdate;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Menambahkan parameter dari input user
                    command.Parameters.AddWithValue("@INPUTuser", inputUserValue);

                    try
                    {
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        Console.WriteLine($"{rowsAffected} baris berhasil diperbarui.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Terjadi kesalahan: " + ex.Message);
                    }
                }
            }
        }
    }
}
