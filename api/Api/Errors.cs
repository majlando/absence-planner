// Shared error helpers for the API endpoints.
public static class Errors
{
    // Just as nobody may approve their own holiday request, accounting can't change their own employment or balance.
    public const string NotYourOwn = "You can't change your own employment or holiday balance";

    // A 400 response with the same shape as the automatic validation errors.
    public static IResult BadRequest(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["error"] = [message] });
}
