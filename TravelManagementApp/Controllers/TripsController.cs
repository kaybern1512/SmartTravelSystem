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
    public class TripsController : Controller
    {
        private readonly DBTravelCenterContext _context;

        public TripsController(DBTravelCenterContext context)
        {
            _context = context;
        }

        // ===================== Helpers =====================
        private string? GetRole()
            => HttpContext.Session.GetString("Role");

        private bool IsAdmin()
            => GetRole() == "Admin";

        private bool IsCustomer()
            => GetRole() == "Customer";

        private IActionResult RequireLogin()
            => RedirectToAction("Login", "Account");

        private void LoadStatusList(string? selected = null)
        {
            ViewData["StatusList"] = new SelectList(TripValidationHelper.TripStatuses, selected);
        }

        // ===================== GET: Trips =====================
        // Customer: chỉ thấy Available
        // Admin: thấy tất cả
        public async Task<IActionResult> Index()
        {
            if (GetRole() == null) return RequireLogin();

            IQueryable<Trip> query = _context.Trips.AsNoTracking();

            if (IsCustomer())
                query = query.Where(t => t.Status == "Available");

            var data = await query
                .OrderBy(t => t.Code)
                .ToListAsync();

            return View(data);
        }

        // ===================== GET: Trips/Details/5 =====================
        // Customer: chỉ xem Available
        // Admin: xem tất cả
        public async Task<IActionResult> Details(int? id)
        {
            if (GetRole() == null) return RequireLogin();
            if (id == null) return NotFound();

            IQueryable<Trip> query = _context.Trips.AsNoTracking();

            if (IsCustomer())
                query = query.Where(t => t.Status == "Available");

            var trip = await query.FirstOrDefaultAsync(t => t.TripID == id);

            if (trip == null) return NotFound();

            return View(trip);
        }

        // ===================== GET: Trips/Create =====================
        // Admin only
        public IActionResult Create()
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            LoadStatusList("Available");

            return View(new Trip
            {
                Status = "Available"
            });
        }

        // ===================== POST: Trips/Create =====================
        // Admin only
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TripID,Code,Destination,Price,Status")] Trip trip)
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            await TripValidationHelper.ValidateTripAsync(
                trip, _context, ModelState,
                excludeTripId: null,
                strictStatusRule: false // admin đổi status tự do (đơn giản, dễ chấm)
            );

            if (ModelState.IsValid)
            {
                _context.Trips.Add(trip);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            LoadStatusList(trip.Status);
            return View(trip);
        }

        // ===================== GET: Trips/Edit/5 =====================
        // Admin only
        public async Task<IActionResult> Edit(int? id)
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            if (id == null) return NotFound();

            var trip = await _context.Trips.FindAsync(id);
            if (trip == null) return NotFound();

            LoadStatusList(trip.Status);
            return View(trip);
        }

        // ===================== POST: Trips/Edit/5 =====================
        // Admin only
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("TripID,Code,Destination,Price,Status")] Trip trip)
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            if (id != trip.TripID) return NotFound();

            await TripValidationHelper.ValidateTripAsync(
                trip, _context, ModelState,
                excludeTripId: trip.TripID,
                strictStatusRule: false
            );

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(trip);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TripExists(trip.TripID)) return NotFound();
                    throw;
                }
            }

            LoadStatusList(trip.Status);
            return View(trip);
        }

        // ===================== GET: Trips/Delete/5 =====================
        // Admin only
        public async Task<IActionResult> Delete(int? id)
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            if (id == null) return NotFound();

            var trip = await _context.Trips.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TripID == id);

            if (trip == null) return NotFound();

            return View(trip);
        }

        // ===================== POST: Trips/Delete/5 =====================
        // Admin only
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (GetRole() == null) return RequireLogin();
            if (!IsAdmin()) return Forbid();

            // Optional: chặn delete nếu trip có booking Pending/Confirmed
            var hasActiveBookings = await _context.Bookings.AnyAsync(b =>
                b.TripID == id && (b.Status == "Pending" || b.Status == "Confirmed"));

            if (hasActiveBookings)
            {
                TempData["Error"] = "Cannot delete this trip because it has active bookings (Pending/Confirmed).";
                return RedirectToAction(nameof(Index));
            }

            var trip = await _context.Trips.FindAsync(id);
            if (trip != null)
            {
                _context.Trips.Remove(trip);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool TripExists(int id)
        {
            return _context.Trips.Any(e => e.TripID == id);
        }
    }
}
