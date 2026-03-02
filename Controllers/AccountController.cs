using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Cyber.Models;
using BCrypt.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Cyber.Controllers
{
    public class AccountController : Controller
    {
        private readonly string connString;

        public AccountController(IConfiguration configuration)
        {
            // Read connection string from configuration (appsettings.json)
            connString = configuration.GetConnectionString("DefaultConnection")
                         ?? @"Server=.\SQLEXPRESS;Database=login_system;Trusted_Connection=True;TrustServerCertificate=True;";
        }
        
        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(string username, string email, string password)
        {
            // Basic server-side validation
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please provide username, email and password.";
                return View();
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // Check for existing username or email to avoid UNIQUE constraint violations
                using (SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM users WHERE username = @u OR email = @e", conn))
                {
                    checkCmd.Parameters.AddWithValue("@u", username);
                    checkCmd.Parameters.AddWithValue("@e", email);
                    int exists = (int)checkCmd.ExecuteScalar();
                    if (exists > 0)
                    {
                        ViewBag.Error = "Username or email already exists.";
                        return View();
                    }
                }

                // Ensure we supply a value for 'id' if the table does not use IDENTITY
                int nextId = 1;
                using (SqlCommand idCmd = new SqlCommand("SELECT ISNULL(MAX(id), 0) + 1 FROM users", conn))
                {
                    object? result = idCmd.ExecuteScalar();
                    if (result != null && int.TryParse(result.ToString(), out int val))
                    {
                        nextId = val;
                    }
                }

                string sql = "INSERT INTO users (id, username, email, password) VALUES (@id, @u, @e, @p)";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", nextId);
                cmd.Parameters.AddWithValue("@u", username);
                cmd.Parameters.AddWithValue("@e", email);
                cmd.Parameters.AddWithValue("@p", passwordHash);

                try
                {
                    cmd.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    // In case a race condition still causes a unique key violation, handle it gracefully
                    if (ex.Number == 2627 || ex.Number == 2601) // unique constraint violation
                    {
                        ViewBag.Error = "Username or email already exists.";
                        return View();
                    }
                    throw;
                }
            }
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "SELECT password, failed_attempts, lock_until FROM users WHERE username = @u";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", username);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // 1. Check if account is locked
                        if (reader["lock_until"] != DBNull.Value)
                        {
                            DateTime lockTime = (DateTime)reader["lock_until"];
                            if (lockTime > DateTime.Now)
                            {
                                LogLoginAttempt(username, "Locked");
                                ViewBag.Error = $"Account locked. Try again after {lockTime:HH:mm}.";
                                return View();
                            }
                        }

                        string storedHash = reader["password"].ToString() ?? string.Empty;

                        // 2. Verify password
                        if (BCrypt.Net.BCrypt.Verify(password, storedHash))
                        {
                            reader.Close();
                            ResetAttempts(username);
                            LogLoginAttempt(username, "Success");

                            HttpContext.Session.SetString("UserSession", username);
                            return RedirectToAction("Dashboard");
                        }
                        else
                        {
                            reader.Close();
                            IncrementAttempts(username);
                            LogLoginAttempt(username, "Failed");
                            ViewBag.Error = "Invalid credentials.";
                        }
                    }
                    else
                    {
                        LogLoginAttempt(username, "Not Found");
                        ViewBag.Error = "User not found.";
                    }
                }
            }
            return View();
        }

        private void IncrementAttempts(string username)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = @"UPDATE users 
                               SET failed_attempts = failed_attempts + 1, 
                               lock_until = CASE WHEN failed_attempts + 1 >= 5 THEN DATEADD(minute, 10, GETDATE()) ELSE NULL END 
                               WHERE username = @u";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", username);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void ResetAttempts(string username)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "UPDATE users SET failed_attempts = 0, lock_until = NULL WHERE username = @u";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", username);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void LogLoginAttempt(string username, string status)
        {
            string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "INSERT INTO login_logs (username, ip_address, status) VALUES (@u, @ip, @s)";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", username ?? "Unknown");
                cmd.Parameters.AddWithValue("@ip", ipAddress);
                cmd.Parameters.AddWithValue("@s", status);

                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public IActionResult Dashboard()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserSession")))
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}