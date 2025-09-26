using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Windows.Forms;

namespace USART_Transmitter
{
    public partial class Form1 : Form
    {
        private SerialPort serialPort;
        private List<byte> receiveBuffer = new List<byte>();
        private Action<byte[]> _adcDataCallback;


        public Form1()
        {
            InitializeComponent();
            LoadAvailableComPorts();
            InitializeComboBoxes();


            textBoxMessage.ForeColor = System.Drawing.Color.Gray;
            textBoxMessage.Text = "Введите данные";

            textBoxMessage.Enter += (s, e) =>
            {
                if (textBoxMessage.Text == "Введите данные")
                {
                    textBoxMessage.Text = "";
                    textBoxMessage.ForeColor = System.Drawing.Color.Black;
                }
            };

            textBoxMessage.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(textBoxMessage.Text))
                {
                    textBoxMessage.Text = "Введите данные";
                    textBoxMessage.ForeColor = System.Drawing.Color.Gray;
                }
            };
        }

        private void InitializeComboBoxes()
        {
            
            comboBoxBaudRate.Items.Clear();
            
            comboBoxBaudRate.Items.AddRange(new object[] { "9600", "19200", "38400", "57600", "115200" });
            comboBoxBaudRate.SelectedIndex = 4;

            
            comboBoxParity.Items.Clear();
            
            comboBoxParity.Items.AddRange(new object[] { "None", "Odd", "Even" });
            comboBoxParity.SelectedIndex = 0;

            
            comboBoxDataBits.Items.Clear();
            
            comboBoxDataBits.Items.AddRange(new object[] { "7", "8" });
            comboBoxDataBits.SelectedIndex = 1;

            
            comboBoxStopBits.Items.Clear();
            
            comboBoxStopBits.Items.AddRange(new object[] { "1", "2" });
            comboBoxStopBits.SelectedIndex = 0;

            
            comboBoxMode.Items.Clear();
            
            comboBoxMode.Items.AddRange(new object[] { "ASCII", "HEX" });
            comboBoxMode.SelectedIndex = 1;

            
            comboBoxReceiveMode.Items.Clear();
            comboBoxReceiveMode.Items.AddRange(new object[] { "ASCII", "HEX" });
            comboBoxReceiveMode.SelectedIndex = 1;
        }

        private void LoadAvailableComPorts()
        {
            string[] portNames = SerialPort.GetPortNames();
            comboBoxPort.Items.Clear();
            comboBoxPort.Items.Add("Выберите порт");
            comboBoxPort.Items.AddRange(portNames);
            comboBoxPort.SelectedIndex = 0;
        }



        private void buttonConnect_Click(object sender, EventArgs e)
        {
            if (comboBoxPort.SelectedIndex <= 0)
            {
                MessageBox.Show("Сначала выберите COM порт!", "Ошибка");
                return;
            }

            string selectedPort = comboBoxPort.SelectedItem.ToString();
            int baudRate = int.Parse(comboBoxBaudRate.SelectedItem.ToString());
            Parity parity = (Parity)Enum.Parse(typeof(Parity), comboBoxParity.SelectedItem.ToString());
            int dataBits = int.Parse(comboBoxDataBits.SelectedItem.ToString());
            StopBits stopBits = (StopBits)int.Parse(comboBoxStopBits.SelectedItem.ToString());


            try
            {
                serialPort = new SerialPort(selectedPort, baudRate, parity, dataBits, stopBits);
                serialPort.DataReceived += SerialPort_DataReceived;
                serialPort.Open();
                MessageBox.Show($"Подключено к {selectedPort}", "Успех");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка");
            }
        }

        private void buttonDisconnect_Click(object sender, EventArgs e)
        {
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Close();
                MessageBox.Show("Отключено", "Информация");
            }
            else
            {
                MessageBox.Show("Порт уже закрыт или не инициализирован", "Внимание");
            }
        }



        private void buttonSend_Click(object sender, EventArgs e)
        {
            if (serialPort == null || !serialPort.IsOpen)
            {
                MessageBox.Show("Сначала подключитесь к COM порту", "Ошибка");
                return;
            }

            if (comboBoxMode.SelectedIndex <= 0)
            {
                MessageBox.Show("Сначала выберите режим отправки (ASCII или HEX)!", "Ошибка");
                return;
            }

            string message = textBoxMessage.Text.Trim();

            if (string.IsNullOrEmpty(message))
            {
                MessageBox.Show("Введите сообщение для отправки", "Ошибка");
                return;
            }

            try
            {
                string mode = comboBoxMode.SelectedItem.ToString();

                if (mode == "HEX")
                {
                    if (!IsHexStringValid(message))
                    {
                        MessageBox.Show("Неверный HEX формат", "Ошибка");
                        return;
                    }

                    byte[] bytes = HexStringToByteArray(message);
                    serialPort.Write(bytes, 0, bytes.Length);

                    textBoxSent.AppendText($"{DateTime.Now:HH:mm:ss} Отправлено (HEX): {message}\r\n");
                }
                else 
                {
                    serialPort.Write(message);

                    textBoxSent.AppendText($"{DateTime.Now:HH:mm:ss} Отправлено (ASCII): {message}\r\n");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отправке: {ex.Message}", "Ошибка");
            }
        }

        private bool IsHexStringValid(string hex)
        {
            hex = hex.Replace(" ", "");
            if (hex.Length % 2 != 0)
                return false;

            return System.Text.RegularExpressions.Regex.IsMatch(hex, @"\A\b[0-9a-fA-F]+\b\Z");
        }

        private byte[] HexStringToByteArray(string hex)
        {
            hex = hex.Replace(" ", "");

            if (hex.Length % 2 != 0)
                throw new FormatException("HEX строка должна содержать чётное количество символов");

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                int bytesToRead = serialPort.BytesToRead;
                byte[] buffer = new byte[bytesToRead];
                serialPort.Read(buffer, 0, bytesToRead);

                foreach (byte b in buffer)
                {
                    receiveBuffer.Add(b);

                    
                    if (receiveBuffer.Count >= 2 &&
                        receiveBuffer[receiveBuffer.Count - 2] == 0xAE &&
                        receiveBuffer[receiveBuffer.Count - 1] == 0x56)
                    {
                       
                        byte[] fullPacket = receiveBuffer.ToArray();
                        receiveBuffer.Clear(); 

                        this.BeginInvoke(new Action(() =>
                        {
                            string receiveMode = comboBoxReceiveMode.SelectedItem?.ToString() ?? "ASCII";

                            if (receiveMode == "HEX")
                            {
                                string hexString = BitConverter.ToString(fullPacket).Replace("-", " ");
                                textBoxReceived.AppendText($"{DateTime.Now:HH:mm:ss} Получено (HEX): {hexString}\r\n");
                            }
                            else
                            {
                                string asciiString = System.Text.Encoding.ASCII.GetString(fullPacket);
                                textBoxReceived.AppendText($"{DateTime.Now:HH:mm:ss} Получено (ASCII): {asciiString}\r\n");
                            }
                        }));
                    }
                }
            }
            catch (Exception ex)
            {
                this.BeginInvoke(new Action(() =>
                {
                    MessageBox.Show($"Ошибка при приёме данных: {ex.Message}", "Ошибка");
                }));
            }
        }

        private void buttonOpenForm2_Click(object sender, EventArgs e)
        {
            if (serialPort == null || !serialPort.IsOpen)
            {
                MessageBox.Show("Сначала подключитесь к COM порту", "Ошибка");
                return;
            }

            Form2 cmdForm = new Form2(serialPort, LogSentMessage, ProcessAdcDataForForm2);
            cmdForm.Show();
        }

        private void ProcessAdcDataForForm2(byte[] packet)
        {
            
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<byte[]>(ProcessAdcDataForForm2), packet);
                return;
            }

            
        }

        private void LogSentMessage(string message)
        {
            textBoxSent.AppendText(message + "\r\n");
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void textBoxReceived_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
