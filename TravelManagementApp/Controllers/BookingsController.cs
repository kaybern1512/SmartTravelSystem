using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Data;
using TravelDataAccess.Models;
using TravelManagementApp.Utils;

namespace TravelManagementApp.Controllers
{
    public class BookingsController : Controller
    {
        private readonly DBTravelCenterContext _context;

        public BookingsController(DBTravelCenterContext context)
        {
            _context = context;
        }

        // ================= Helpers =================
        private string? Role => HttpContext.Session.GetString("Role");
        private int? CustomerId => HttpContext.Session.GetInt32("CustomerId");

        private IActionResult RequireLogin() => RedirectToAction("Login", "Account");

        private bool IsCustomer() => Role == "Customer";

        private void LoadTripsForCreate(int? selectedTripId = null)
        {
            ViewData["TripID"] = new SelectList(
                _context.Trips.Where(t => t.Status == "Available").AsNoTracking(),
                "TripID",
                "Code",
                selectedTripId
            );
        }

        // ================= GET: My Bookings =================
        // Requirement: filter pending + sort BookingDate asc
        // Mình làm: status = null => all; status="Pending" => pending only (default)
        public async Task<IActionResult> Index(string? status = "Pending")
        {
            if (Role == null) return RequireLogin();
            if (!IsCustomer()) return Forbid();
            if (CustomerId == null) return RequireLogin();

            var query = _context.Bookings
                .AsNoTracking()
                .Include(b => b.Trip)
                .Where(b => b.CustomerID == CustomerId.Value);

            // filter theo status (Pending/Confirmed/Cancelled/all)
            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(b => b.Status == status);
            }

            // sort BookingDate ascending
            var data = await query
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.BookingID)
                .ToListAsync();

            ViewBag.Status = status; // để view giữ filter
            ViewBag.Success = TempData["Success"];
            ViewBag.Error = TempData["Error"];

            return View(data);
        }

        // ================= GET: Details =================
        public async Task<IActionResult> Details(int? id)
        {
            if (Role == null) return RequireLogin();
            if (!IsCustomer()) return Forbid();
            if (CustomerId == null) return RequireLogin();

            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Trip)
                .FirstOrDefaultAsync(b => b.BookingID == id && b.CustomerID == CustomerId.Value);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // ================= GET: Create =================
        public IActionResult Create()
        {
            if (Role == null) return RequireLogin();
            if (!IsCustomer()) return Forbid();
            if (CustomerId == null) return RequireLogin();

            LoadTripsForCreate();

            return View(new Booking
            {
                BookingDate = DateOnly.FromDateTime(System.DateTime.Now)
                // Status sẽ ép Pending ở POST
            });
        }

        // ================= POST: Create =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TripID,BookingDate")] Booking booking)
        {
            if (Role == null) return RequireLogin();
            if (!IsCustomer()) return Forbid();
            if (CustomerId == null) return RequireLogin();

            // set đúng customer
            booking.CustomerID = CustomerId.Value;

            // Fix DB-first navigation required
            BookingValidationHelper.RemoveNavigationValidation(ModelState);

            // Validate theo rule customer create
            await BookingValidationHelper.ValidateCustomerCreateAsync(booking, _context, ModelState);

            if (ModelState.IsValid)
            {
                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Booking created (Pending). Please wait for admin confirmation.";
                return RedirectToAction(nameof(Index));
            }

            LoadTripsForCreate(booking.TripID);
            return View(booking);
        }
    }
}
