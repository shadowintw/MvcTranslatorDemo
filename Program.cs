using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MvcTranslatorDemo.Services;

var builder = WebApplication.CreateBuilder(args);

// Åª User Secrets
builder.Configuration.AddUserSecrets<Program>(optional: true);

// ªA°Èµù¥U
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<AoaiService>(c => c.Timeout = TimeSpan.FromSeconds(100));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Chat}/{action=Index}/{id?}");

app.Run();
