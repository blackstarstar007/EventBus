using DotNetCore.EventBus;
using DotNetCore.EventBus.Auth;

var builder = WebApplication.CreateBuilder(args);

// Add EventBus
builder.Services.AddEventBus(builder.Configuration);

// Add Dashboard
builder.Services.AddEventBusDashboard(builder.Configuration);

// Add Auth
builder.Services.AddEventBusBasicAuthentication();

var app = builder.Build();

// Use Dashboard
app.UseDashboard();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
