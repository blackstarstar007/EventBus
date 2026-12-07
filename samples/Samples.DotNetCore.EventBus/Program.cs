using DotNetCore.EventBus;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Samples.DotNetCore.EventBus.Authentication;
using Samples.DotNetCore.EventBus.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddEventBus(builder.Configuration);

// 登录认证配置
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));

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

// 2. ��Ӧ������ǰ���ֶ�����һ�� Scope ִ�г�ʼ��
using (var scope = app.Services.CreateScope())
{
    // �� Scope �л�ȡ Scoped ����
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
