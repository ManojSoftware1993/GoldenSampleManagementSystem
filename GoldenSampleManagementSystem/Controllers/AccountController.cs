using GoldenSampleManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Register(string name, string employeeId, string password, string confirmPassword)
    {
        if (password != confirmPassword)
        {
            TempData["Error"] = "Password and Confirm Password do not match";
            return View();
        }

        using var con = _context.CreateConnection();
        con.Open();

        string checkQuery = "SELECT COUNT(*) FROM Users WHERE EmployeeId = @EmployeeId";

        using var checkCmd = new SqlCommand(checkQuery, con);
        checkCmd.Parameters.AddWithValue("@EmployeeId", employeeId);

        int exists = Convert.ToInt32(checkCmd.ExecuteScalar());

        if (exists > 0)
        {
            TempData["Error"] = "Employee ID already registered";
            return View();
        }

        string insertQuery = @"
            INSERT INTO Users (Name, EmployeeId, Password)
            OUTPUT INSERTED.Id
            VALUES (@Name, @EmployeeId, @Password)";

        using var cmd = new SqlCommand(insertQuery, con);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@EmployeeId", employeeId);
        cmd.Parameters.AddWithValue("@Password", password);

        int userId = Convert.ToInt32(cmd.ExecuteScalar());

        HttpContext.Session.SetString("UserId", userId.ToString());
        HttpContext.Session.SetString("UserName", name);
        HttpContext.Session.SetString("EmployeeId", employeeId);

        TempData["Success"] = "Registration completed successfully";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(string username, string password)
    {
        using var con = _context.CreateConnection();
        con.Open();

        string query = @"
            SELECT Id, Name, EmployeeId
            FROM Users
            WHERE EmployeeId = @EmployeeId AND Password = @Password";

        using var cmd = new SqlCommand(query, con);
        cmd.Parameters.AddWithValue("@EmployeeId", username);
        cmd.Parameters.AddWithValue("@Password", password);

        using var reader = cmd.ExecuteReader();

        if (reader.Read())
        {
            HttpContext.Session.SetString("UserId", reader["Id"].ToString());
            HttpContext.Session.SetString("UserName", reader["Name"].ToString());
            HttpContext.Session.SetString("EmployeeId", reader["EmployeeId"].ToString());

            TempData["Success"] = "Login successful";
            return RedirectToAction("Index", "Dashboard");
        }

        TempData["Error"] = "Invalid employee ID or password";
        return View();
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        TempData["Success"] = "Logout successful";
        return RedirectToAction("Login");
    }
}