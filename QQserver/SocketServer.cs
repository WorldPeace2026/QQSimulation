using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace QQServer
{
    /// <summary>
    /// TCP 通讯服务端：管理多客户端并发会话、5 字节定长头防粘包拆帧与定向转发
    /// </summary>
    public class SocketServer
    {
        private Socket? _serverSocket;
        private readonly object _clientLock = new object();
        private readonly Dictionary<string, Socket> _clientDic = new Dictionary<string, Socket>();

        public event Action<string>? OnClientConnected;
        public event Action<string, string>? OnDataReceived;

        public void Start(string ipAddress, int port)
        {
            _serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint point = new IPEndPoint(IPAddress.Parse(ipAddress), port);

            _serverSocket.Bind(point);
            _serverSocket.Listen(64);

            Task.Run(() => AcceptClients());
        }

        private void AcceptClients()
        {
            while (true)
            {
                Socket clientSocket = _serverSocket!.Accept();
                string clientIP = clientSocket.RemoteEndPoint?.ToString() ?? "Unknown";

                lock (_clientLock)
                {
                    _clientDic[clientIP] = clientSocket;
                }

                OnClientConnected?.Invoke(clientIP);
                Task.Run(() => ReceiveFromClient(clientSocket, clientIP));
            }
        }

        public void SendToClient(string targetIP, string msg)
        {
            Socket? targetSocket = null;
            lock (_clientLock)
            {
                _clientDic.TryGetValue(targetIP, out targetSocket);
            }

            if (targetSocket != null && targetSocket.Connected)
            {
                byte[] textBytes = Encoding.UTF8.GetBytes(msg);
                byte[] frame = new byte[textBytes.Length + 5];
                frame[0] = 0x00;
                Buffer.BlockCopy(BitConverter.GetBytes(textBytes.Length), 0, frame, 1, 4);
                Buffer.BlockCopy(textBytes, 0, frame, 5, textBytes.Length);

                targetSocket.Send(frame);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 已向客户端 {targetIP} 下发数据帧 ({frame.Length} Bytes)");
            }
            else
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 目标会话 {targetIP} 不在线，跳过下发");
            }
        }

        private void ReceiveFromClient(Socket dedicatedSocket, string clientIP)
        {
            byte[] recvChunk = new byte[64 * 1024];
            List<byte> cache = new List<byte>();

            try
            {
                while (true)
                {
                    int length = dedicatedSocket.Receive(recvChunk);
                    if (length <= 0)
                    {
                        break;
                    }

                    for (int i = 0; i < length; i++)
                    {
                        cache.Add(recvChunk[i]);
                    }

                    while (cache.Count >= 5)
                    {
                        byte[] lenBytes = new byte[4] { cache[1], cache[2], cache[3], cache[4] };
                        int payloadLen = BitConverter.ToInt32(lenBytes, 0);
                        if (payloadLen < 0 || payloadLen > 16 * 1024 * 1024)
                        {
                            cache.Clear();
                            break;
                        }

                        int totalLen = 5 + payloadLen;
                        if (cache.Count < totalLen)
                        {
                            break;
                        }

                        byte[] payload = cache.GetRange(5, payloadLen).ToArray();
                        string msg = Encoding.UTF8.GetString(payload);
                        OnDataReceived?.Invoke(clientIP, msg);

                        cache.RemoveRange(0, totalLen);
                    }
                }
            }
            catch
            {
                // 客户端异常断连，交由 finally 回收句柄
            }
            finally
            {
                lock (_clientLock)
                {
                    _clientDic.Remove(clientIP);
                }
                try { dedicatedSocket.Close(); } catch { }
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 会话已断开并回收：{clientIP}");
            }
        }
    }
}
