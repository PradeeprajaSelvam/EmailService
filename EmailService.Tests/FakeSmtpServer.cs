using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace EmailService.Tests
{
    /// <summary>
    /// Minimal in-process SMTP server used to capture messages without touching the network.
    /// </summary>
    internal sealed class FakeSmtpServer : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly Thread _thread;
        private readonly object _sync = new object();
        private readonly List<string> _messages = new List<string>();
        private volatile bool _stopped;
        private int _connectionCount;

        public FakeSmtpServer(bool rejectRecipients = false)
        {
            RejectRecipients = rejectRecipients;
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _thread = new Thread(AcceptLoop) { IsBackground = true };
            _thread.Start();
        }

        public int Port { get; }

        public bool RejectRecipients { get; }

        public int ConnectionCount => Volatile.Read(ref _connectionCount);

        public string AuthUsername { get; private set; }

        public string AuthPassword { get; private set; }

        public string MailFrom { get; private set; }

        public string RcptTo { get; private set; }

        public IReadOnlyList<string> Messages
        {
            get
            {
                lock (_sync)
                {
                    return _messages.ToArray();
                }
            }
        }

        private void AcceptLoop()
        {
            while (!_stopped)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    return;
                }

                Interlocked.Increment(ref _connectionCount);
                try
                {
                    HandleClient(client);
                }
                catch (Exception)
                {
                    // Client disconnects abruptly in some tests; nothing to do.
                }
                finally
                {
                    client.Close();
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (NetworkStream stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.ASCII))
            using (var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true })
            {
                writer.WriteLine("220 localhost FakeSmtp ready");

                bool expectUsername = false;
                bool expectPassword = false;
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (expectUsername)
                    {
                        AuthUsername = Decode(line);
                        expectUsername = false;
                        expectPassword = true;
                        writer.WriteLine("334 UGFzc3dvcmQ6");
                    }
                    else if (expectPassword)
                    {
                        AuthPassword = Decode(line);
                        expectPassword = false;
                        writer.WriteLine("235 Authentication successful");
                    }
                    else if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase))
                    {
                        writer.WriteLine("250-localhost");
                        writer.WriteLine("250 AUTH LOGIN");
                    }
                    else if (line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                    {
                        writer.WriteLine("250 localhost");
                    }
                    else if (line.StartsWith("AUTH LOGIN", StringComparison.OrdinalIgnoreCase))
                    {
                        string initial = line.Substring("AUTH LOGIN".Length).Trim();
                        if (initial.Length > 0)
                        {
                            AuthUsername = Decode(initial);
                            expectPassword = true;
                            writer.WriteLine("334 UGFzc3dvcmQ6");
                        }
                        else
                        {
                            expectUsername = true;
                            writer.WriteLine("334 VXNlcm5hbWU6");
                        }
                    }
                    else if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase))
                    {
                        MailFrom = line.Substring("MAIL FROM:".Length).Trim();
                        writer.WriteLine("250 OK");
                    }
                    else if (line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
                    {
                        if (RejectRecipients)
                        {
                            writer.WriteLine("550 Mailbox unavailable");
                        }
                        else
                        {
                            RcptTo = line.Substring("RCPT TO:".Length).Trim();
                            writer.WriteLine("250 OK");
                        }
                    }
                    else if (line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
                    {
                        writer.WriteLine("354 End data with <CR><LF>.<CR><LF>");
                        var data = new StringBuilder();
                        while ((line = reader.ReadLine()) != null && line != ".")
                        {
                            data.AppendLine(line);
                        }

                        lock (_sync)
                        {
                            _messages.Add(data.ToString());
                        }

                        writer.WriteLine("250 Queued");
                    }
                    else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        writer.WriteLine("221 Bye");
                        return;
                    }
                    else
                    {
                        writer.WriteLine("250 OK");
                    }
                }
            }
        }

        private static string Decode(string base64)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }

        public void Dispose()
        {
            _stopped = true;
            _listener.Stop();
        }
    }
}
