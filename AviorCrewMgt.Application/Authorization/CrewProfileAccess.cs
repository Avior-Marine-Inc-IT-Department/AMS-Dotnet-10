namespace AviorCrewMgt.Application.Authorization;
public static class CrewProfileAccess
{
    public static bool CanOpenInactiveProfile(bool isAdmin)
    {
        return isAdmin;
    }
}
