var builder = DistributedApplication.CreateBuilder(args);

// Event and Back bind their own HTTPS ports in Kestrel.
var events = builder.AddDotnetProject("event", "../Event/Event.csproj", o => o.ExcludeLaunchProfile = true)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithHttpsEndpoint(port: 1002, isProxied: false);

var back = builder.AddDotnetProject("back", "../Back/Back.csproj", o => o.ExcludeLaunchProfile = true)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithHttpsEndpoint(port: 1001, isProxied: false)
    .WithEnvironment("EventUrl", events.GetEndpoint("https"))
    .WaitFor(events);

builder.AddDotnetProject("front", "../Front/Front.csproj", o => o.LaunchProfileName = "https")
    .WithEnvironment("BackUrl", back.GetEndpoint("https"))
    .WithEnvironment("TicketApi__BaseUrl", back.GetEndpoint("https"))
    .WithEnvironment("EventUrl", events.GetEndpoint("https"))
    .WaitFor(back);

builder.AddDotnetProject("worker", "../Worker/Worker.csproj", o => o.LaunchProfileName = "Worker")
    .WithHttpEndpoint(port: 1003, isProxied: false)
    .WithEnvironment("BackUrl", back.GetEndpoint("https"))
    .WithEnvironment("EventUrl", events.GetEndpoint("https"))
    .WaitFor(back);

builder.Build().Run();
