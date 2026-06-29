using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Nixirtrace.Models;

namespace Nixirtrace.Core
{
    public static class DatabaseHelper
    {
        private static string GetConnectionString()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nixirtrace");
            Directory.CreateDirectory(dir);
            var dbPath = Path.Combine(dir, "nixirtrace.db");
            return $"Data Source={dbPath};";
        }

        public static void InitializeDatabase()
        {
            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    Password TEXT NOT NULL,
                    Role TEXT NOT NULL
                );
            ";
            command.ExecuteNonQuery();

            // Insert default admin if no users exist
            command.CommandText = "SELECT COUNT(*) FROM Users";
            var count = (long)command.ExecuteScalar()!;
            if (count == 0)
            {
                command.CommandText = "INSERT INTO Users (Username, Password, Role) VALUES ('admin', 'admin123', 'Admin')";
                command.ExecuteNonQuery();
            }
        }

        public static User? AuthenticateUser(string username, string password)
        {
            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Username, Password, Role FROM Users WHERE Username = @username AND Password = @password";
            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@password", password);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Password = reader.GetString(2),
                    Role = reader.GetString(3)
                };
            }
            return null;
        }

        public static System.Collections.Generic.List<User> GetAllUsers()
        {
            var users = new System.Collections.Generic.List<User>();
            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Id, Username, Password, Role FROM Users";
            using var reader = cmd.ExecuteReader();
            while(reader.Read())
            {
                users.Add(new User{
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    Password = reader.GetString(2),
                    Role = reader.GetString(3)
                });
            }
            return users;
        }
        
        public static void AddUser(string username, string password, string role)
        {
            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "INSERT INTO Users (Username, Password, Role) VALUES (@u, @p, @r)";
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", password);
            cmd.Parameters.AddWithValue("@r", role);
            cmd.ExecuteNonQuery();
        }
        
        public static void DeleteUser(int id)
        {
            using var connection = new SqliteConnection(GetConnectionString());
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Users WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
