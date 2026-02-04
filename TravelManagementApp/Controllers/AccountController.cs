using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Data;
using TravelDataAccess.Models;

namespace TravelManagementApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly DBTravelCenterContext _db;
        public AccountController(DBTravelCenterContext db) => _db = db;

        [HttpGet]
        public IActionResult Login()
        {
            // đã login thì về menu
            if (HttpContext.Session.GetString("Role") != null)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string role, string code, string password)
        {
            role = (role ?? "").Trim();
            code = (code ?? "").Trim();
            password = (password ?? "").Trim();

            if (string.IsNullOrWhiteSpace(role) ||
                string.IsNullOrWhiteSpace(code) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter Role, Code/Username, and Password.";
                return View();
            }

            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                var admin = await _db.Admins
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Username == code && a.Password == password);

                if (admin == null)
                {
                    ViewBag.Error = "Invalid admin username or password!";
                    return View();
                }

                HttpContext.Session.SetString("Role", "Admin");
                HttpContext.Session.SetInt32("AdminID", admin.AdminID);
                HttpContext.Session.SetString("AdminName", admin.FullName ?? admin.Username);

                return RedirectToAction("Index", "Home");
            }
            else // Customer
            {
                var customer = await _db.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == code && c.Password == password);

                if (customer == null)
                {
                    ViewBag.Error = "Invalid customer code or password!";
                    return View();
                }

                HttpContext.Session.SetString("Role", "Customer");
                HttpContext.Session.SetInt32("CustomerId", customer.CustomerID);
                HttpContext.Session.SetString("CustomerName", customer.FullName);
                HttpContext.Session.SetString("CustomerCode", customer.Code);

                return RedirectToAction("Index", "Home");
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
