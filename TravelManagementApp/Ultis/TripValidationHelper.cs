using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Data;
using TravelDataAccess.Models;

namespace TravelManagementApp.Utils
{
    public static class TripValidationHelper
    {
        public static readonly string[] TripStatuses = { "Available", "Booked" };

        /// <summary>
        /// Validate Trip data (Admin CRUD).
        /// strictStatusRule:
        /// - true: không cho set Booked nếu chưa có booking Confirmed (hợp lý với nghiệp vụ)
        /// - false: admin được set status tự do (đơn giản)
        /// </summary>
        public static async Task ValidateTripAsync(
            Trip trip,
            DBTravelCenterContext db,
            ModelStateDictionary modelState,
            int? excludeTripId = null,
            bool strictStatusRule = true)
        {
            // 1) Required
            if (string.IsNullOrWhiteSpace(trip.Code))
                modelState.AddModelError(nameof(trip.Code), "Code is required.");

            if (string.IsNullOrWhiteSpace(trip.Destination))
                modelState.AddModelError(nameof(trip.Destination), "Destination is required.");

            // 2) Price
            if (trip.Price < 0)
                modelState.AddModelError(nameof(trip.Price), "Price must be >= 0.");

            // 3) Status
            if (string.IsNullOrWhiteSpace(trip.Status))
                modelState.AddModelError(nameof(trip.Status), "Status is required.");
            else if (!TripStatuses.Contains(trip.Status))
                modelState.AddModelError(nameof(trip.Status), "Status must be Available or Booked.");

            // 4) Unique Code (trừ chính nó khi edit)
            if (!string.IsNullOrWhiteSpace(trip.Code))
            {
                var q = db.Trips.AsNoTracking().Where(t => t.Code == trip.Code);
                if (excludeTripId.HasValue)
                    q = q.Where(t => t.TripID != excludeTripId.Value);

                if (await q.AnyAsync())
                    modelState.AddModelError(nameof(trip.Code), "Code already exists.");
            }

            // 5) (OPTIONAL) Strict rule: Booked chỉ khi có booking Confirmed
            //    => tránh admin set Booked bừa, đúng logic "Booked là đã confirm"
            if (strictStatusRule && trip.Status == "Booked" && trip.TripID > 0)
            {
                var hasConfirmed = await db.Bookings.AsNoTracking().AnyAsync(b =>
                    b.TripID == trip.TripID && b.Status == "Confirmed");

                if (!hasConfirmed)
                    modelState.AddModelError(nameof(trip.Status),
                        "Cannot set Booked because there is no Confirmed booking for this trip.");
            }

            // 6) (OPTIONAL) Strict rule: Available khi vẫn còn booking Confirmed?
            //    Nếu trip đã có Confirmed booking, thường không nên set lại Available.
            if (strictStatusRule && trip.Status == "Available" && trip.TripID > 0)
            {
                var hasConfirmed = await db.Bookings.AsNoTracking().AnyAsync(b =>
                    b.TripID == trip.TripID && b.Status == "Confirmed");

                if (hasConfirmed)
                    modelState.AddModelError(nameof(trip.Status),
                        "This trip already has a Confirmed booking, cannot set back to Available.");
            }
        }
    }
}
