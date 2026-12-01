using System.Net.Http.Json;
using Business;
using Microsoft.AspNetCore.Hosting;

namespace IntegrationTests;

// The same API, started with SEED_DEMO_DATA=true.
public class DemoApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("SEED_DEMO_DATA", "true");
    }
}

public class DemoDataTests(DemoApiFactory factory) : IClassFixture<DemoApiFactory>
{
    [Fact]
    public async Task Demo_accounting_user_sees_the_demo_employees()
    {
        var accounting = await factory.LoginAsync("accounting@example.com", DemoData.Password);

        var all = await accounting.GetFromJsonAsync<List<EmployeeResponse>>("/api/employees");

        Assert.Contains(all!, e => e.Name == "Anna Jensen");
        Assert.Contains(all!, e => e.Name == "Bo Nielsen");
    }

    [Fact]
    public async Task Demo_has_a_pending_and_an_approved_request()
    {
        var accounting = await factory.LoginAsync("accounting@example.com", DemoData.Password);
        var anna = await factory.LoginAsync("anna@example.com", DemoData.Password);

        var pending = await accounting.GetFromJsonAsync<List<RequestResponse>>("/api/requests/pending");
        var annas = await anna.GetFromJsonAsync<List<RequestResponse>>("/api/requests/mine");

        Assert.Contains(pending!, r => r.Name == "Bo Nielsen");
        Assert.Contains(annas!, r => r.Status == RequestStatuses.Approved);
    }
}
