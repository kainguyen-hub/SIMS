using System.Globalization;
using System.Text.RegularExpressions;

namespace SIMS.Application;

public static class StudentValidator
{
    private static readonly Regex Code = new("^[A-Za-z0-9]{1,20}$", RegexOptions.Compiled);
    private static readonly Regex Name = new("^[\\p{L} ]+$", RegexOptions.Compiled);
    public static Error? Validate(CreateStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.StudentCode) || string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName)) return new("REQUIRED", "This field is required.");
        if (!Code.IsMatch(request.StudentCode)) return new("INVALID_STUDENT_CODE", "Student code is invalid.");
        if (!Name.IsMatch(request.FirstName) || !Name.IsMatch(request.LastName)) return new("INVALID_NAME", "Name may contain letters and spaces only.");
        if (!string.IsNullOrWhiteSpace(request.Email) && !System.Net.Mail.MailAddress.TryCreate(request.Email, out _)) return new("INVALID_EMAIL", "Email is invalid.");
        if (request.DateOfBirth == default) return new("INVALID_DATE", "Date of birth is invalid.");
        return null;
    }
}

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;
    public static int Normalize(int page, int pageSize) => Math.Clamp(page, 1, int.MaxValue);
    public static int NormalizeSize(int pageSize) => Math.Clamp(pageSize, 1, MaximumPageSize);
}
