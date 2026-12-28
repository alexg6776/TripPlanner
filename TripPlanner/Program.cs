using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Authorization;
using TripPlanner.Data;
using TripPlanner.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions => sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<RomanianIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews(options =>
{
    var mp = options.ModelBindingMessageProvider;
    mp.SetValueIsInvalidAccessor(value => $"Valoarea „{value}” nu este validă.");
    mp.SetValueMustNotBeNullAccessor(_ => "Acest câmp este obligatoriu.");
    mp.SetAttemptedValueIsInvalidAccessor((value, field) => $"Valoarea „{value}” nu este validă pentru câmpul „{field}”.");
    mp.SetMissingBindRequiredValueAccessor(field => $"Valoarea pentru „{field}” este obligatorie.");
    mp.SetMissingKeyOrValueAccessor(() => "Este necesară o valoare.");
    mp.SetUnknownValueIsInvalidAccessor(field => $"Valoarea introdusă pentru „{field}” nu este validă.");
    mp.SetValueMustBeANumberAccessor(field => $"Câmpul „{field}” trebuie să conțină un număr valid.");
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.IsTripOrganizer, policy =>
        policy.Requirements.Add(new TripOrganizerRequirement()));
    options.AddPolicy(AppPolicies.IsTripMember, policy =>
        policy.Requirements.Add(new TripMemberRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, TripOrganizerAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, TripMemberAuthorizationHandler>();

builder.Services.Configure<FileStorageOptions>(
    builder.Configuration.GetSection(FileStorageOptions.SectionName));
builder.Services.Configure<AiSummaryOptions>(
    builder.Configuration.GetSection(AiSummaryOptions.SectionName));
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddSingleton<ITripSummaryPromptBuilder, TripSummaryPromptBuilder>();
builder.Services.AddHttpClient<IAiTripSummaryService, AiTripSummaryService>();

const long maxUploadRequestBytes = 104_857_600; // 100 MB plafon HTTP pentru a permite validarea cu mesaj clar în controller
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = maxUploadRequestBytes;
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = maxUploadRequestBytes;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.AccessDeniedPath = "/Home/AccessDenied";
});

var app = builder.Build();

if (!EF.IsDesignTime)
{
    using var scope = app.Services.CreateScope();
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
