using LinqToDB.Data;

namespace Data;

// Makes the tables from schema.sql when the API starts. Tables that are already there are left alone.
public static class Schema
{
    public static async Task CreateAsync(string connectionString)
    {
        await using var db = new AppDataConnection(connectionString);

        // schema.sql is built into the program (see Data.csproj), so it is there in Docker too.
        using var reader = new StreamReader(typeof(Schema).Assembly.GetManifestResourceStream("schema.sql")!);
        await db.ExecuteAsync(await reader.ReadToEndAsync());
    }
}
