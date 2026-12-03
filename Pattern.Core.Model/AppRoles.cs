using System.Security.Claims;

namespace Pattern.Core.Model;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Designer = "Designer";
    public const string SampleRoom = "SampleRoom";
    public const string Reviewer = "Reviewer";
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyList<string> All = [Admin, Designer, SampleRoom, Reviewer, Viewer];

    public static string Label(string role) => role switch
    {
        Admin => "Administrator",
        Designer => "Pattern designer",
        SampleRoom => "Sample room",
        Reviewer => "Review / fit",
        Viewer => "View only",
        _ => role,
    };

    /// <summary>Canvas, grading, pieces, pattern CRUD.</summary>
    public static bool CanEdit(string role) =>
        role is Admin or Designer;

    public static bool CanExportFactory(string role) =>
        role is Admin or Designer;

    public static bool CanAccessSampleModule(string role) =>
        role is Admin or Designer or SampleRoom or Reviewer or Viewer;

    public static string ResolvePrimaryRole(ClaimsPrincipal user)
    {
        if (user.IsInRole(Admin)) return Admin;
        if (user.IsInRole(Designer)) return Designer;
        if (user.IsInRole(Reviewer)) return Reviewer;
        if (user.IsInRole(SampleRoom)) return SampleRoom;
        if (user.IsInRole(Viewer)) return Viewer;
        return Viewer;
    }

    public static string ResolvePrimaryRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return Viewer;
        var r = role.Trim();
        return All.Contains(r, StringComparer.Ordinal) ? r : Viewer;
    }
}