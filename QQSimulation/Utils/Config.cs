using System;

namespace QQSimulation.Utils
{
    public static class Config
    {
        /// <summary>
        /// MySQL 连接字符串（优先读取环境变量 QQSIM_MYSQL_CONN，未配置时回退本地开发默认值）
        /// </summary>
        public static string conStr =>
            Environment.GetEnvironmentVariable("QQSIM_MYSQL_CONN")
            ?? "server=localhost;database=social;uid=root;pwd=YOUR_MYSQL_PASSWORD;charset=utf8mb4;";

        public static string ServerHost =>
            Environment.GetEnvironmentVariable("QQSIM_SERVER_HOST") ?? "127.0.0.1";

        public static int ServerPort =>
            int.TryParse(Environment.GetEnvironmentVariable("QQSIM_SERVER_PORT"), out int p) ? p : 8888;
    }
}
