using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Data;
using TravelDataAccess.Models;

namespace TravelManagementApp.Controllers
{
    public class AdminBookingsController : Controller
    {
        private readonly DBTravelCenterContext _context;

        public AdminBookingsController(DBTravelCenterContext context)
        {
            _context = context;
        }

        // ===== Helpers =====
        private string? Role => HttpContext.Session.GetString("Role");
        private IActionResult RequireLogin() => RedirectToAction("Login", "Account");
        private bool IsAdmin() => Role == "Admin";

        // ===== GET: AdminBookings =====
        // default: show Pending, sort BookingDate ASC
        public async Task<IActionResult> Index(string status = "Pending")
        {
            if (Role == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            var query = _context.Bookings
                .AsNoTracking()
                .Include(b => b.Customer)
                .Include(b => b.Trip)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(b => b.Status == status);
            }

            var data = await query
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.BookingID)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Success = TempData["Success"];
            ViewBag.Error = TempData["Error"];

            return View(data);
        }

        // ===== POST: Confirm =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            if (Role == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            var booking = await _context.Bookings
                .Include(b => b.Trip)
                .FirstOrDefaultAsync(b => b.BookingID == id);

            if (booking == null) return NotFound();

            // chỉ duyệt được khi Pending
            if (booking.Status != "Pending")
            {
                TempData["Error"] = "Only Pending booking can be confirmed.";
                return RedirectToAction(nameof(Index));
            }

            // confirm booking
            booking.Status = "Confirmed";

            // set trip booked
            if (booking.Trip != null)
                booking.Trip.Status = "Booked";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Booking confirmed successfully!";
            return RedirectToAction(nameof(Index));
        }

        // ===== POST: Cancel =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (Role == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingID == id);

            if (booking == null) return NotFound();

            // chỉ cancel được khi Pending
            if (booking.Status != "Pending")
            {
                TempData["Error"] = "Only Pending booking can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            booking.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Booking cancelled successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
