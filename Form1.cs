using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UdpChat_LB29
{
    public partial class Form1 : Form
    {
        private bool alive = false;
        private UdpClient client;
        private int localPort = 8001;
        private int remotePort = 8001;
        private int ttl = 20;
        private string host = "235.5.5.1";
        private IPAddress groupAddress;
        private string userName;
        private Font chatFont = new Font("Microsoft Sans Serif", 10);
        private Font messageFont = new Font("Microsoft Sans Serif", 10);

        public Form1()
        {
            InitializeComponent();
            CreateControls();
            LoadSettings();
        }

        private void CreateControls()
        {
            this.Text = "UDP Чат - Лабораторна №29";
            this.Size = new System.Drawing.Size(700, 550);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Панель налаштувань
            GroupBox settingsGroup = new GroupBox { Text = "Налаштування", Location = new System.Drawing.Point(12, 12), Size = new System.Drawing.Size(660, 100) };

            Label lblName = new Label { Text = "Ім'я:", Location = new System.Drawing.Point(10, 25), AutoSize = true };
            txtUserName = new TextBox { Location = new System.Drawing.Point(60, 22), Width = 120 };

            Label lblHost = new Label { Text = "Адреса:", Location = new System.Drawing.Point(200, 25), AutoSize = true };
            txtHost = new TextBox { Location = new System.Drawing.Point(260, 22), Width = 100, Text = host };

            Label lblPort = new Label { Text = "Порт:", Location = new System.Drawing.Point(380, 25), AutoSize = true };
            txtPort = new TextBox { Location = new System.Drawing.Point(430, 22), Width = 60, Text = localPort.ToString() };

            Label lblTTL = new Label { Text = "TTL:", Location = new System.Drawing.Point(510, 25), AutoSize = true };
            txtTTL = new TextBox { Location = new System.Drawing.Point(550, 22), Width = 50, Text = ttl.ToString() };

            btnSettings = new Button { Text = "Застосувати", Location = new System.Drawing.Point(10, 60), Width = 100 };
            btnSettings.Click += BtnSettings_Click;

            btnFontChat = new Button { Text = "Шрифт чату", Location = new System.Drawing.Point(120, 60), Width = 100 };
            btnFontChat.Click += BtnFontChat_Click;

            btnFontMessage = new Button { Text = "Шрифт вводу", Location = new System.Drawing.Point(230, 60), Width = 100 };
            btnFontMessage.Click += BtnFontMessage_Click;

            settingsGroup.Controls.AddRange(new Control[] { lblName, txtUserName, lblHost, txtHost, lblPort, txtPort, lblTTL, txtTTL, btnSettings, btnFontChat, btnFontMessage });

            // Кнопки входу/виходу
            btnLogin = new Button { Text = "Увійти", Location = new System.Drawing.Point(12, 120), Width = 100 };
            btnLogout = new Button { Text = "Вийти", Location = new System.Drawing.Point(120, 120), Width = 100, Enabled = false };
            btnSend = new Button { Text = "Надіслати", Location = new System.Drawing.Point(580, 440), Width = 90, Height = 40, Enabled = false };

            btnLogin.Click += BtnLogin_Click;
            btnLogout.Click += BtnLogout_Click;
            btnSend.Click += BtnSend_Click;

            // Поле для повідомлень (чат)
            txtChat = new RichTextBox { Location = new System.Drawing.Point(12, 160), Size = new System.Drawing.Size(660, 270), ReadOnly = true, Font = chatFont };

            // Поле для введення повідомлення
            txtMessage = new TextBox { Location = new System.Drawing.Point(12, 440), Size = new System.Drawing.Size(560, 30), Font = messageFont };
            txtMessage.KeyDown += TxtMessage_KeyDown;

            // Додаємо всі елементи
            this.Controls.Add(settingsGroup);
            this.Controls.Add(btnLogin);
            this.Controls.Add(btnLogout);
            this.Controls.Add(btnSend);
            this.Controls.Add(txtChat);
            this.Controls.Add(txtMessage);

            this.FormClosing += Form1_FormClosing;
        }

        private void LoadSettings()
        {
            // Завантаження збережених налаштувань (якщо є)
            txtHost.Text = host;
            txtPort.Text = localPort.ToString();
            txtTTL.Text = ttl.ToString();
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            try
            {
                host = txtHost.Text.Trim();
                localPort = int.Parse(txtPort.Text);
                remotePort = localPort;
                ttl = int.Parse(txtTTL.Text);
                groupAddress = IPAddress.Parse(host);
                MessageBox.Show("Налаштування збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка в налаштуваннях: " + ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFontChat_Click(object sender, EventArgs e)
        {
            FontDialog fd = new FontDialog();
            fd.Font = chatFont;
            if (fd.ShowDialog() == DialogResult.OK)
            {
                chatFont = fd.Font;
                txtChat.Font = chatFont;
            }
        }

        private void BtnFontMessage_Click(object sender, EventArgs e)
        {
            FontDialog fd = new FontDialog();
            fd.Font = messageFont;
            if (fd.ShowDialog() == DialogResult.OK)
            {
                messageFont = fd.Font;
                txtMessage.Font = messageFont;
            }
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            userName = txtUserName.Text.Trim();
            if (string.IsNullOrEmpty(userName))
            {
                MessageBox.Show("Введіть ім'я користувача!");
                return;
            }

            try
            {
                groupAddress = IPAddress.Parse(host);
                client = new UdpClient(localPort);
                client.JoinMulticastGroup(groupAddress, ttl);

                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                string message = userName + " приєднався до чату";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);

                txtUserName.ReadOnly = true;
                btnLogin.Enabled = false;
                btnLogout.Enabled = true;
                btnSend.Enabled = true;

                AddToChat("=== Ви увійшли в чат як " + userName + " ===");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка входу: " + ex.Message);
            }
        }

        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data);

                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToString("HH:mm:ss");
                        AddToChat($"[{time}] {message}");
                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
            }
            catch (Exception ex)
            {
                this.Invoke(new MethodInvoker(() => MessageBox.Show("Помилка прийому: " + ex.Message)));
            }
        }

        private void AddToChat(string text)
        {
            txtChat.AppendText(text + "\r\n");
            txtChat.ScrollToCaret();
        }

        private void BtnSend_Click(object sender, EventArgs e)
        {
            SendMessage();
        }

        private void TxtMessage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SendMessage();
                e.SuppressKeyPress = true;
            }
        }

        private void SendMessage()
        {
            if (string.IsNullOrEmpty(txtMessage.Text)) return;

            try
            {
                string message = $"{userName}: {txtMessage.Text}";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                txtMessage.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка відправки: " + ex.Message);
            }
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        private void ExitChat()
        {
            if (alive)
            {
                try
                {
                    string message = userName + " покинув чат";
                    byte[] data = Encoding.Unicode.GetBytes(message);
                    client.Send(data, data.Length, host, remotePort);
                    client.DropMulticastGroup(groupAddress);
                }
                catch { }
                alive = false;
                client?.Close();
            }

            txtUserName.ReadOnly = false;
            btnLogin.Enabled = true;
            btnLogout.Enabled = false;
            btnSend.Enabled = false;
            AddToChat("=== Ви вийшли з чату ===");
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
                ExitChat();
        }

        // Оголошення елементів
        private TextBox txtUserName, txtHost, txtPort, txtTTL, txtMessage;
        private RichTextBox txtChat;
        private Button btnLogin, btnLogout, btnSend, btnSettings, btnFontChat, btnFontMessage;
    }
}