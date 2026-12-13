public static class Errors
{
    // Like approving your own holiday request: accounting can't change their own employment or balance.
    public const string NotYourOwn = "You can't change your own employment or holiday balance";

    // A 400 answer with the same shape as the automatic validation errors.
    public static IResult BadRequest(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["error"] = [message] });
}
