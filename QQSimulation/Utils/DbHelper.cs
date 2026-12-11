using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using MySql.Data.MySqlClient;

namespace QQSimulation.Utils
{
    /// <summary>
    /// 参数化 ADO.NET 数据访问层（统一防 SQL 注入与 SHA-256 密码摘要存储）
    /// </summary>
    public static class DbHelper
    {
        public static string ComputeSha256(string plainText)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(plainText ?? string.Empty));
                StringBuilder sb = new StringBuilder(bytes.Length * 2);
                foreach (byte b in bytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool VerifyUserCredentials(string userId, string plainPassword)
        {
            const string sql = "SELECT password FROM `user` WHERE id = @id LIMIT 1;";
            using (MySqlConnection con = new MySqlConnection(Config.conStr))
            {
                con.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@id", MySqlDbType.VarChar, 64).Value = userId;
                    object storedObj = cmd.ExecuteScalar();
                    if (storedObj == null || storedObj == DBNull.Value)
                    {
                        return false;
                    }

                    string stored = storedObj.ToString();
                    string hash = ComputeSha256(plainPassword);
                    return string.Equals(stored, hash, StringComparison.OrdinalIgnoreCase)
                           || string.Equals(stored, plainPassword, StringComparison.Ordinal);
                }
            }
        }

        public static bool UserExists(string userId)
        {
            const string sql = "SELECT COUNT(1) FROM `user` WHERE id = @id;";
            using (MySqlConnection con = new MySqlConnection(Config.conStr))
            {
                con.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@id", MySqlDbType.VarChar, 64).Value = userId;
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public static bool RegisterUser(string userId, string plainPassword)
        {
            const string sql = "INSERT INTO `user` (id, password) VALUES (@id, @pwd);";
            using (MySqlConnection con = new MySqlConnection(Config.conStr))
            {
                con.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@id", MySqlDbType.VarChar, 64).Value = userId;
                    cmd.Parameters.Add("@pwd", MySqlDbType.VarChar, 128).Value = ComputeSha256(plainPassword);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public static List<string> GetFriendList(string currentUserId)
        {
            const string sql = "SELECT id FROM `user` WHERE id <> @id ORDER BY id ASC;";
            List<string> friends = new List<string>();
            using (MySqlConnection con = new MySqlConnection(Config.conStr))
            {
                con.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@id", MySqlDbType.VarChar, 64).Value = currentUserId;
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            friends.Add(reader.GetString(0));
                        }
                    }
                }
            }
            return friends;
        }
    }
}
