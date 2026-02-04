using System;
using System.Collections.Generic;

namespace TravelDataAccess.Models;

public partial class Admin
{
    public int AdminID { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string? FullName { get; set; }
}
