using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace USART_Transmitter
{
    public partial class Form2 : Form
    {
        private SerialPort _serialPort;
        private Action<string> _logSent;
        private List<byte> _receiveBuffer = new List<byte>();
        private bool _waitingForAdcResponse = false;
        private Action<byte[]> _adcDataCallback;


        public Form2(SerialPort serialPort, Action<string> logSent, Action<byte[]> adcDataCallback)
        {
            InitializeComponent();
            _serialPort = serialPort;
            _logSent = logSent;
            _adcDataCallback = adcDataCallback;

        
            textBoxDutyCycle.KeyPress += TextBoxDutyCycle_KeyPress;
            textBoxFrequency.KeyPress += TextBoxFrequency_KeyPress;
            textBoxReadAddress.KeyPress += HexTextBox_KeyPress;
            textBoxWriteAddress.KeyPress += HexTextBox_KeyPress;
            textBoxFlashData.KeyPress += HexTextBox_KeyPress;

            _serialPort.DataReceived += SerialPort_DataReceived;
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                int bytesToRead = _serialPort.BytesToRead;
                byte[] buffer = new byte[bytesToRead];
                _serialPort.Read(buffer, 0, bytesToRead);

                foreach (byte b in buffer)
                {
                    _receiveBuffer.Add(b);

                   
                    if (_receiveBuffer.Count >= 2 &&
                        _receiveBuffer[_receiveBuffer.Count - 2] == 0xAE &&
                        _receiveBuffer[_receiveBuffer.Count - 1] == 0x56)
                    {
                        byte[] fullPacket = _receiveBuffer.ToArray();
                        _receiveBuffer.Clear();

                        _adcDataCallback?.Invoke(fullPacket);

                        
                        if (_waitingForAdcResponse)
                        {
                            _waitingForAdcResponse = false;
                            this.BeginInvoke(new Action(() => ProcessAdcResponse(fullPacket)));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                this.BeginInvoke(new Action(() =>
                {
                    MessageBox.Show($"Ошибка при приёме данных: {ex.Message}", "Ошибка");
                    _waitingForAdcResponse = false;
                }));
            }
        }

       
        private void ProcessAdcResponse(byte[] packet)
        {
            try
            {
                if (packet.Length >= 14 && packet[0] == 0xAE && packet[1] == 0x55)
                {
                    byte byte11 = packet[10];
                    byte byte12 = packet[11];

                    string hexValue = $"{byte11:X2}{byte12:X2}";
                    ushort decValue = (ushort)((byte11 << 8) | byte12);

                    textBox1.Text = hexValue;
                    textBox2.Text = decValue.ToString();
                }
                else
                {
                    MessageBox.Show("Получен некорректный пакет от ADC", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обработки ответа ADC: {ex.Message}", "Ошибка");
            }
        }

        private void HexTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            
            if (!char.IsControl(e.KeyChar) && !Regex.IsMatch(e.KeyChar.ToString(), @"[0-9a-fA-F]"))
            {
                e.Handled = true;
            }
        }

        private void TextBoxDutyCycle_KeyPress(object sender, KeyPressEventArgs e)
        {
           
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

          
            if (char.IsDigit(e.KeyChar))
            {
                string newText = textBoxDutyCycle.Text + e.KeyChar;
                if (int.TryParse(newText, out int value) && (value < 0 || value > 100))
                {
                    e.Handled = true;
                }
            }
        }

        private void TextBoxFrequency_KeyPress(object sender, KeyPressEventArgs e)
        {
            
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

            
            if (char.IsDigit(e.KeyChar))
            {
                string newText = textBoxFrequency.Text + e.KeyChar;
                if (int.TryParse(newText, out int value) && (value < 1 || value > 35000))
                {
                    e.Handled = true;
                }
            }
        }

        public static ushort CalculateCRC16(byte[] data, int length)
        {
            ushort crc = 0xFFFF;

            for (int i = 0; i < length; i++)
            {
                crc ^= data[i];
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 0x0001) != 0)
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    else
                        crc >>= 1;
                }
            }

            return crc;
        }

        private void SendHexCommand(string hex)
        {
            try
            {
                if (_serialPort != null && _serialPort.IsOpen)
                {
                    byte[] bytes = HexStringToByteArray(hex);
                    _serialPort.Write(bytes, 0, bytes.Length);
                    _logSent?.Invoke($"{DateTime.Now:HH:mm:ss} Отправлено (HEX): {hex}");
                }
                else
                {
                    MessageBox.Show("Порт не подключен", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отправке: {ex.Message}", "Ошибка");
            }
        }

        private byte[] HexStringToByteArray(string hex)
        {
            hex = hex.Replace(" ", "");
            if (hex.Length % 2 != 0)
                hex = "0" + hex;

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }

        private void buttonLedOn_Click(object sender, EventArgs e)
        {
            SendHexCommand("AE55020100016C9C01AE56");
        }

        private void buttonLedOff_Click(object sender, EventArgs e)
        {
            SendHexCommand("AE5502010001AC5D00AE56");
        }

        private void buttonADC_Click(object sender, EventArgs e)
        {
            if (_waitingForAdcResponse)
            {
                MessageBox.Show("Ожидается ответ от предыдущего запроса ADC", "Ошибка");
                return;
            }

            
            textBox1.Text = "";
            textBox2.Text = "";

            
            _waitingForAdcResponse = true;

            SendHexCommand("AE550102000018A0AE56");
        }

        private void buttonBlinking_Click(object sender, EventArgs e)
        {
            // Проверяем и преобразуем скважность (0-100)
            if (!int.TryParse(textBoxDutyCycle.Text.Trim(), out int dutyDec) || dutyDec < 0 || dutyDec > 100)
            {
                MessageBox.Show("Скважность должна быть числом от 0 до 100", "Ошибка");
                return;
            }
            string dutyHex = dutyDec.ToString("X2");

            // Проверяем и преобразуем частоту (1-35000)
            if (!int.TryParse(textBoxFrequency.Text.Trim(), out int freqDec) || freqDec < 1 || freqDec > 35000)
            {
                MessageBox.Show("Частота должна быть числом от 1 до 35000", "Ошибка");
                return;
            }
            string freqHex = freqDec.ToString("X4");

            byte duty = Convert.ToByte(dutyHex, 16);
            ushort freq = Convert.ToUInt16(freqHex, 16);
            byte freqHi = (byte)((freq >> 8) & 0xFF);
            byte freqLo = (byte)(freq & 0xFF);

            byte[] data = new byte[] { 0x03, 0x01, 0x00, 0x03, duty, freqHi, freqLo };

            ushort crc = CalculateCRC16(data, data.Length);
            byte crcHi = (byte)((crc >> 8) & 0xFF);
            byte crcLo = (byte)(crc & 0xFF);

            List<byte> body = new List<byte>
            {
                0x03,
                0x01,
                0x00, 0x03,
                crcHi, crcLo,
                duty,
                freqHi,
                freqLo
            };

            List<byte> packet = new List<byte> { 0xAE, 0x55 };
            packet.AddRange(body);
            packet.Add(0xAE);
            packet.Add(0x56);

            _serialPort.Write(packet.ToArray(), 0, packet.Count);
            LogSentPacket(packet.ToArray());
        }

        private void buttonReset_Click(object sender, EventArgs e)
        {
            SendHexCommand("AE550403000014F1AE56");
        }

        private void buttonFlashRead_Click(object sender, EventArgs e)
        {
            string addressHex = textBoxReadAddress.Text.Trim();

            if (!Regex.IsMatch(addressHex, @"\A[0-9a-fA-F]{8}\Z"))
            {
                MessageBox.Show("Адрес должен быть в формате восьмизначного HEX (например, 08060000)", "Ошибка");
                return;
            }

            byte[] address = HexStringToByteArray(addressHex);

            List<byte> payload = new List<byte>
            {
                0x05,
                0x02,
                0x00, 0x04
            };
            payload.AddRange(address);

            ushort crc = CalculateCRC16(payload.ToArray(), payload.Count);
            byte crcHi = (byte)((crc >> 8) & 0xFF);
            byte crcLo = (byte)(crc & 0xFF);

            List<byte> packet = new List<byte> { 0xAE, 0x55, 0x05, 0x02, 0x00, 0x04 };
            packet.Add(crcHi);
            packet.Add(crcLo);
            packet.AddRange(address);
            packet.Add(0xAE);
            packet.Add(0x56);

            _serialPort.Write(packet.ToArray(), 0, packet.Count);
            LogSentPacket(packet.ToArray());
        }

        private void buttonFlashWrite_Click(object sender, EventArgs e)
        {
            string addressHex = textBoxWriteAddress.Text.Trim();
            string dataHex = textBoxFlashData.Text.Trim();

            if (!Regex.IsMatch(addressHex, @"\A[0-9a-fA-F]{8}\Z") ||
                !Regex.IsMatch(dataHex, @"\A[0-9a-fA-F]{8}\Z"))
            {
                MessageBox.Show("Адрес и данные должны быть в формате восьмизначного HEX (например, 08060000 и DEADBEEF)", "Ошибка");
                return;
            }

            byte[] address = HexStringToByteArray(addressHex);
            byte[] data = HexStringToByteArray(dataHex);

            List<byte> payload = new List<byte>
            {
                0x05,
                0x01,
                0x00, 0x08
            };
            payload.AddRange(address);
            payload.AddRange(data);

            ushort crc = CalculateCRC16(payload.ToArray(), payload.Count);
            byte crcHi = (byte)((crc >> 8) & 0xFF);
            byte crcLo = (byte)(crc & 0xFF);

            List<byte> packet = new List<byte> { 0xAE, 0x55, 0x05, 0x01, 0x00, 0x08 };
            packet.Add(crcHi);
            packet.Add(crcLo);
            packet.AddRange(address);
            packet.AddRange(data);
            packet.Add(0xAE);
            packet.Add(0x56);

            _serialPort.Write(packet.ToArray(), 0, packet.Count);
            LogSentPacket(packet.ToArray());
        }

        private void LogSentPacket(byte[] packet)
        {
            string hex = BitConverter.ToString(packet).Replace("-", " ");
            _logSent?.Invoke($"{DateTime.Now:HH:mm:ss} Отправлено (HEX): {hex}");
        }

        private void button2_Click(object sender, EventArgs e)
        {
            SendHexCommand("AE5506010002DD21AEA601AE56");
        }

        private void button1_Click(object sender, EventArgs e)
        {
            SendHexCommand("AE55060100021DE0AEA600AE56");
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void textBoxDutyCycle_TextChanged(object sender, EventArgs e)
        {

        }

        private void textBoxFrequency_TextChanged(object sender, EventArgs e)
        {

        }

        private void Form2_Load(object sender, EventArgs e)
        {

        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
