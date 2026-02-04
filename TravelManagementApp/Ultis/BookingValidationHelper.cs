using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Data;
using TravelDataAccess.Models;

namespace TravelManagementApp.Utils
{
    public static class BookingValidationHelper
    {
        public static readonly string[] BookingStatuses = { "Pending", "Confirmed", "Cancelled" };

        // DB First navigation thường bị required => remove để khỏi lỗi ModelState
        public static void RemoveNavigationValidation(ModelStateDictionary modelState)
        {
            modelState.Remove("Customer");
            modelState.Remove("Trip");
        }

        // ===================== CUSTOMER CREATE =====================
        // Customer chỉ được tạo booking => Status luôn Pending, Trip phải Available, không quá khứ, không trùng
        public static async Task ValidateCustomerCreateAsync(
            Booking booking,
            DBTravelCenterContext db,
            ModelStateDictionary modelState)
        {
            // TripID
            if (booking.TripID <= 0)
                modelState.AddModelError(nameof(booking.TripID), "Please select a trip.");

            // CustomerID
            if (booking.CustomerID <= 0)
                modelState.AddModelError(nameof(booking.CustomerID), "Invalid customer.");

            // BookingDate default + không quá khứ
            var today = DateOnly.FromDateTime(DateTime.Now);
            if (booking.BookingDate == default)
                booking.BookingDate = today;

            if (booking.BookingDate < today)
                modelState.AddModelError(nameof(booking.BookingDate), "BookingDate cannot be in the past.");

            // Status: customer luôn Pending
            booking.Status = "Pending";

            // Trip phải Available
            if (booking.TripID > 0)
            {
                var tripOk = await db.Trips.AsNoTracking().AnyAsync(t =>
                    t.TripID == booking.TripID && t.Status == "Available");

                if (!tripOk)
                    modelState.AddModelError(nameof(booking.TripID), "Trip is not available for booking.");
            }

            // Không cho trùng (Customer + Trip + Date) với Pending/Confirmed
            if (booking.CustomerID > 0 && booking.TripID > 0)
            {
                var dup = await db.Bookings.AsNoTracking().AnyAsync(b =>
                    b.CustomerID == booking.CustomerID &&
                    b.TripID == booking.TripID &&
                    b.BookingDate == booking.BookingDate &&
                    (b.Status == "Pending" || b.Status == "Confirmed")
                );

                if (dup)
                    modelState.AddModelError(string.Empty, "Duplicate booking: same trip and date already exists.");
            }
        }

        // ===================== ADMIN UPDATE STATUS =====================
        // Admin duyệt booking: chỉ đổi status Confirm/Cancel (Pending->Confirmed/Cancelled)
        public static Task ValidateAdminUpdateStatusAsync(
            Booking dbBooking,
            string? newStatus,
            ModelStateDictionary modelState)
        {
            newStatus = (newStatus ?? "").Trim();

            if (string.IsNullOrWhiteSpace(newStatus))
                modelState.AddModelError("Status", "Status is required.");
            else if (newStatus != "Confirmed" && newStatus != "Cancelled")
                modelState.AddModelError("Status", "Admin can only set Confirmed or Cancelled.");

            // Optional: nếu đã Confirmed/Cancelled rồi thì không cho đổi lại
            if (modelState.IsValid)
            {
                if (dbBooking.Status == "Confirmed" || dbBooking.Status == "Cancelled")
                    modelState.AddModelError("Status", "This booking is already finalized.");
            }

            return Task.CompletedTask;
        }
    }
}
