using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlataformaCreditos.Data;
using PlataformaCreditos.Models;
using Microsoft.Extensions.Caching.StackExchangeRedis;

var builder = WebApplication.CreateBuilder(args);

// 🔹 DB (SQLite)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// 🔹 Identity + Roles
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// 🔹 MVC
builder.Services.AddControllersWithViews();

// 🔥 REDIS (CACHE DISTRIBUIDO - LO QUE TE PIDE EL PROFESOR)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["REDIS_URL"];
});

// 🔥 SESSION (opcional pero permitido junto con Redis)
builder.Services.AddSession();

var app = builder.Build();

// 🔹 Middleware
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();


// 🔥 SEED DATA (ROL + USUARIO + DATOS)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<ApplicationDbContext>();
    var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    // 🔹 Rol
    if (!await roleManager.RoleExistsAsync("Analista"))
    {
        await roleManager.CreateAsync(new IdentityRole("Analista"));
    }

    // 🔹 Usuario
    var email = "analista@test.com";
    var user = await userManager.FindByEmailAsync(email);

    if (user == null)
    {
        user = new IdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, "Password123!");

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, "Analista");
        }
    }

    // 🔹 Datos iniciales
    if (!context.Clientes.Any())
    {
        var cliente1 = new Cliente
        {
            UsuarioId = user.Id,
            IngresosMensuales = 1000,
            Activo = true
        };

        var cliente2 = new Cliente
        {
            UsuarioId = user.Id,
            IngresosMensuales = 2000,
            Activo = true
        };

        context.Clientes.AddRange(cliente1, cliente2);
        await context.SaveChangesAsync();

        context.Solicitudes.Add(new SolicitudCredito
        {
            ClienteId = cliente1.Id,
            MontoSolicitado = 2000,
            Estado = EstadoSolicitud.Pendiente
        });

        context.Solicitudes.Add(new SolicitudCredito
        {
            ClienteId = cliente2.Id,
            MontoSolicitado = 3000,
            Estado = EstadoSolicitud.Aprobado
        });

        await context.SaveChangesAsync();
    }
}

app.Run();