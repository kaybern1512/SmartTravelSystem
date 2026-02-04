using System;
using System.Collections.Generic;

namespace TravelDataAccess.Models;

public partial class Booking
{
    public int BookingID { get; set; }

    public int TripID { get; set; }

    public int CustomerID { get; set; }

    public DateOnly BookingDate { get; set; }

    public string Status { get; set; } = null!;

    public virtual Customer Customer { get; set; } = null!;

    public virtual Trip Trip { get; set; } = null!;
}
