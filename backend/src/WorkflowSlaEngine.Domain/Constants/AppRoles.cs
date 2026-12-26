namespace WorkflowSlaEngine.Domain.Constants;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Approver = "Approver";
    public const string Requester = "Requester";

    public static readonly string[] All = [Admin, Approver, Requester];
}
