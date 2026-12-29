using AviorCrewMgt.Application.Crewing.Writes;
using AviorCrewMgt.Infrastructure.Administration;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Infrastructure.Crewing;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Infrastructure.Identity;
using AviorCrewMgt.Web.Authorization;
using AviorCrewMgt.Web.Crewing;
using AviorCrewMgt.Web.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using AviorCrewMgt.Application.Administration;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<LegacyAccountReader>();
builder.Services.AddScoped<AccessConnectionFactory>();
builder.Services.AddScoped<IAccessDirectoryReader, AccessDirectoryReader>();
builder.Services.AddScoped<ICrewAccessReader, AccessDirectoryReader>();
builder.Services.AddScoped<IMembershipWriter, MembershipWriter>();
builder.Services.AddScoped<IPrincipalScopeWriter, PrincipalScopeWriter>();
builder.Services.AddScoped<LegacySignInService>(services =>
    new LegacySignInService(services.GetRequiredService<LegacyAccountReader>()));
builder.Services.AddScoped<ISuperAdminAccessReader, SuperAdminAccessReader>();
builder.Services.AddScoped<IOperationsFleetReader, OperationsFleetReader>();
builder.Services.AddScoped<CrewListReader>();
builder.Services.AddScoped<ICrewProfileReader, CrewProfileReader>();
builder.Services.AddScoped<CrewProfileService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPersonalStore, CrewWriteStore>();
builder.Services.AddScoped<ICrewWriteActivity, CrewWriteActivity>();
builder.Services.AddSingleton<IPhotoDecoder, ProfilePhotoDecoder>();
builder.Services.AddScoped<PersonalDetailsService>();
builder.Services.AddScoped<ICrewDocumentReader, CrewDocumentReader>();
builder.Services.AddScoped<CrewDocumentService>();
builder.Services.AddScoped<ICrewContractReader, CrewContractReader>();
builder.Services.AddScoped<CrewContractService>();
builder.Services.AddScoped<ICrewHistoryReader, CrewHistoryReader>();
builder.Services.AddScoped<CrewHistoryService>();
builder.Services.AddScoped<ICrewBeneficiaryReader, CrewBeneficiaryReader>();
builder.Services.AddScoped<CrewBeneficiaryService>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.Cookie.Name = "AviorCrewMgt.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.AccessDeniedPath = "/Account/AccessDenied";
    });
builder.Services.AddScoped<CrewScopeResolver>();

builder.Services.AddScoped<CrewListService>(services =>
    new CrewListService(
        services.GetRequiredService<CrewScopeResolver>(),
        services.GetRequiredService<CrewListReader>()));
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(SuperAdminRequirement.PolicyName, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new SuperAdminRequirement());
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthorizationHandler, SuperAdminHandler>();
var app = builder.Build();

// Configure the HTTP request pipeline.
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

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
