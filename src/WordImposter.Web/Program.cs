using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using WordImposter.Web.Data;
using WordImposter.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Kestrel must bind 0.0.0.0 on the port the host assigns at runtime (e.g. Railway's PORT env
// var), never a hardcoded port.
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Add services to the container.
builder.Services.AddRazorPages();

// Configurable so the container can point this at a mounted volume (e.g. Railway's /data mount)
// without rebuilding the image.
var dbPath = Environment.GetEnvironmentVariable("SQLITE_DB_PATH") ?? "/data/wordimposter.db";
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
builder.Services.AddDbContext<WordImposterDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<GameSessionService>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // The platform's edge proxy (e.g. Railway) isn't on a fixed, publishable IP range, so trust
    // the immediate proxy hop unconditionally rather than maintaining an allowlist.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WordImposterDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

// Must run before anything that inspects scheme/remote IP (exception handler, HSTS, HTTPS
// redirection) — otherwise, behind a TLS-terminating proxy that forwards plain HTTP, the app
// never learns the original request was HTTPS and UseHttpsRedirection loops forever.
app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
