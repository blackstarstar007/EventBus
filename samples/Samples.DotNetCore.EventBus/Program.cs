using DotNetCore.EventBus;
using DotNetCore.EventBus.Infrastructure.Handler;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Samples.DotNetCore.EventBus.Authentication;
using Samples.DotNetCore.EventBus.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
// Add Exception Handler
builder.Services.AddExceptionHandler<BusinessExceptionHandler>();
// Add BaseAuth
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
// Add EventBus
builder.Services.AddEventBus(builder.Configuration);

// 启用标准 HTTP Basic 认证（Authorization: Basic base64(username:password)）
builder.Services.AddAuthentication(BasicAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(
        BasicAuthenticationHandler.SchemeName, _ => { });

// 默认所有页面都需要登录后才能访问
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// 2. 初始化数据库（如果数据库不存在则创建数据库和表结构）
using (var scope = app.Services.CreateScope())
{
    var init = scope.ServiceProvider.GetRequiredService<MysqlInitialization>();
    await init.InitializeAsync();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
