namespace AviorCrewMgt.Application.Authorization;

public enum CrewChange
{
    Deactivate,
    Reactivate,
    TransferFleet
}

public static class CrewChangeAccess
{
    public static bool Allows(
        CrewChange change,
        bool isSuperAdmin,
        bool canEditActiveCrew)
    {
        return change switch
        {
            CrewChange.Deactivate => isSuperAdmin || canEditActiveCrew,
            CrewChange.Reactivate => isSuperAdmin,
            CrewChange.TransferFleet => isSuperAdmin,
            _ => false
        };
    }
}