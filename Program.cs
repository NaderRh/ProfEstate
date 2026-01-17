using BLL.Services.DashboardServices;
using BLL.Services.LeaseContractServices;
using BLL.Services.Owner;
using BLL.Services.PaymentServices;
using BLL.Services.Property;
using BLL.Services.TenantServices;
using BLL.Services.Unit;
using DAL.Presistence.Repository;
using Microsoft.EntityFrameworkCore;
using ProEstate.BLL.Services;
using ProfEstate.Helper.Mapping;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using ProEstate.DAL.Data;
using DAL.Presistence.Entities;
using BLL.Services.Otp;
using BLL.Services.Profile;
using BLL.Services.Attachment;
using BLL.Services.Auth;
using BLL.Services.Email;
using BLL.Services.Admin;

namespace ProfEstate
{
    public class Program
    {
        public static async Task Main(string[] args)
        {

            #region Configuer Service (DI)
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddRateLimiter(options =>
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
                        factory: partition => new FixedWindowRateLimiterOptions
                        {
                            AutoReplenishment = true,
                            PermitLimit = 100, // 100 ÿ·»
                            QueueLimit = 0,
                            Window = TimeSpan.FromMinutes(1) // ›Ì «·œﬁÌﬁ… «·Ê«Õœ…
                        }));
            });

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                    Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto |
                    Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost;

                // „”Õ «·‘»ﬂ«  «·„⁄—Ê›… ··”„«Õ ·‹ Ngrok »«·„—Ê—
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            });

            builder.Services.AddDbContext<ProEstateDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });
            builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                 
                 
            })
               .AddEntityFrameworkStores<ProEstateDbContext>() // —»ÿÂ« »«·‹ Context
               .AddDefaultTokenProviders();
            builder.Services.AddScoped<BLL.Services.Email.IEmailSender, BLL.Services.Email.EmailSender>();
            builder.Services.AddScoped<IDashboardService, DashboardService>();
            builder.Services.AddScoped<ILeaseContractService, LeaseContractService>();
            builder.Services.AddScoped<IOwnerService, OwnerService>();
            builder.Services.AddScoped<IPaymentService, PaymentService>();
            builder.Services.AddScoped<IPropertyService, PropertyService>();
            builder.Services.AddScoped<ITenantService, TenantService>();
            builder.Services.AddScoped<IUnitService , UnitService>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IAttachmentService, AttachmentService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddMemoryCache();  
            builder.Services.AddScoped<IOtpService, OtpService>();
            builder.Services.AddScoped<IProfileService,ProfileService>();
            builder.Services.AddScoped<IAdminService, AdminService>();  
            builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            builder.Services.AddAutoMapper(typeof(MappingProfile));
           
            builder.Services.AddControllersWithViews(); 
            #endregion

            var app = builder.Build();
            #region Seeding
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<ProEstateDbContext>();
                    var userManager = services.GetRequiredService<UserManager<AppUser>>();
                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    await context.Database.MigrateAsync();

                    await ProEstateDbContextSeed.SeedAsync(context,userManager,roleManager);
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "ÕœÀ Œÿ√ √À‰«¡ ⁄„·Ì… »–— «·»Ì«‰«  (Seeding).");
                }
            }
            #endregion

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
