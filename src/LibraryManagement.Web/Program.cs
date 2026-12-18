using LibraryManagement.Application.Abstractions;
using LibraryManagement.Application.Services;
using LibraryManagement.Infrastructure;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// Композиция на приложението: Web слоят свързва Application и Infrastructure.
builder.Services.AddLibraryInfrastructure(
    builder.Configuration,
    builder.Environment.ContentRootPath);
builder.Services.AddScoped<ILibraryService, LibraryService>();

var app = builder.Build();

// Учебен проект: при стартиране базата се създава/обновява автоматично.
// В реална среда това се прави чрез CI/CD стъпка, а не при всяко стартиране.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    db.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();

/// <summary>Публична точка за достъп на интеграционните Web тестове (WebApplicationFactory).</summary>
public partial class Program
{
}
