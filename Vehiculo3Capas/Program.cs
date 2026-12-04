using Vehiculo3CapasBM.Datos;
using Vehiculo3CapasBM.Negocio;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Capas: Datos -> Negocio -> Controllers
builder.Services.AddScoped<VehiculoRepositorio>();
builder.Services.AddScoped<VehiculoServicio>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    //app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=vehiculo}/{action=Index}/{id?}");

app.Run();
