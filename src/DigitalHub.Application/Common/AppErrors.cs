namespace DigitalHub.Application.Common;

public static class AppErrors
{
    public const string UserNotFound = "User not found.";
    public const string CourseNotFound = "Course not found.";
    public const string EmailAlreadyRegistered = "A user with this email already exists.";
    public const string EmailInUseByOtherUser = "Another user already uses this email.";
    public const string PriceNegative = "Price cannot be negative.";
    public const string CoursePriceInvalid = "Course price is invalid.";
    public const string AlreadyEnrolled = "Already enrolled in this course.";
    public const string AlreadyPaidForCourse = "This user has already paid for this course.";
    public const string InvalidCredentials = "Invalid email or password.";
    public const string CannotAssignRole = "You are not allowed to assign this role.";
    public const string CannotPayForAnotherUser = "You can only pay for your own account.";
    public const string EnrollmentNotFound = "Enrollment not found.";
}
