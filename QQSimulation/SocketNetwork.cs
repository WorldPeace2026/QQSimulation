using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace QQSimulation
{
    /// <summary>
    /// 客户端 TCP 通信层：基于 5 字节定长包头（1B 类型 + 4B 长度）防粘包协议与事件发布机制
    /// </summary>
    public class SocketNetwork
    {
        public const byte FrameTypeText = 0x00;
        public const byte FrameTypeImage = 0x01;
        public const byte FrameTypeEmoji = 0x02;

        public event Action<string> OnMessageReceived;

        private Socket _socket;

        public bool IsConnected => _socket != null && _socket.Connected;

        public void ConnectToServer(string ip, int port)
        {
            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                _socket.Connect(ip, port);
                Task.Run(() => StartReceiving());
            }
            catch (Exception ex)
            {
                throw new Exception("连接服务器失败：" + ex.Message, ex);
            }
        }

        private void StartReceiving()
        {
            byte[] recvChunk = new byte[64 * 1024];
            List<byte> buffer = new List<byte>();

            while (true)
            {
                try
                {
                    int length = _socket.Receive(recvChunk);
                    if (length <= 0)
                    {
                        break;
                    }

                    for (int i = 0; i < length; i++)
                    {
                        buffer.Add(recvChunk[i]);
                    }

                    // 循环拆帧：至少凑齐 5 字节包头（1B MsgType + 4B PayloadLength）
                    while (buffer.Count >= 5)
                    {
                        byte[] header = new byte[4] { buffer[1], buffer[2], buffer[3], buffer[4] };
                        int payloadLen = BitConverter.ToInt32(header, 0);
                        if (payloadLen < 0 || payloadLen > 16 * 1024 * 1024)
                        {
                            buffer.Clear();
                            break;
                        }

                        int totalFrameLen = 5 + payloadLen;
                        if (buffer.Count < totalFrameLen)
                        {
                            // 半包等待下一帧到达
                            break;
                        }

                        byte msgType = buffer[0];
                        if (msgType == FrameTypeText)
                        {
                            byte[] payload = buffer.GetRange(5, payloadLen).ToArray();
                            string msg = Encoding.UTF8.GetString(payload);
                            OnMessageReceived?.Invoke(msg);
                        }

                        buffer.RemoveRange(0, totalFrameLen);
                    }
                }
                catch
                {
                    break;
                }
            }
        }

        public void SendMessage(string msg)
        {
            if (!IsConnected)
            {
                throw new InvalidOperationException("当前未连接至通讯服务端。");
            }

            try
            {
                byte[] textBytes = Encoding.UTF8.GetBytes(msg ?? string.Empty);
                byte[] lenBytes = BitConverter.GetBytes(textBytes.Length);
                byte[] frame = new byte[5 + textBytes.Length];

                frame[0] = FrameTypeText;
                Buffer.BlockCopy(lenBytes, 0, frame, 1, 4);
                Buffer.BlockCopy(textBytes, 0, frame, 5, textBytes.Length);

                _socket.Send(frame);
            }
            catch (Exception ex)
            {
                throw new Exception("发送数据失败：" + ex.Message, ex);
            }
        }
    }
}
