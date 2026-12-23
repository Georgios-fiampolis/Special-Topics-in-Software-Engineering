namespace HotelChain.Domain.Enums;

public enum UserRole
{
    Customer = 0,
    Admin = 1
}

public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    CheckedIn = 2,
    Completed = 3,
    Cancelled = 4
}
