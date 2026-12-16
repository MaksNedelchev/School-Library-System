using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Infrastructure;

/// <summary>
/// Регистрира инфраструктурните зависимости на едно място.
/// Web слоят извиква само <see cref="AddLibraryInfrastructure"/> и не знае
/// как точно се осъществява достъпът до базата.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddLibraryInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        var connectionString = configuration.GetConnectionString("LibraryDatabase")
            ?? throw new InvalidOperationException(
                "Липсва connection string 'LibraryDatabase' в appsettings.json.");

        // Относителният път се закача за папката на приложението, а не за
        // текущата директория на процеса. Така базата се намира на едно и също
        // място независимо от това откъде е стартирано приложението.
        var sqlite = new SqliteConnectionStringBuilder(connectionString);

        if (!string.IsNullOrWhiteSpace(sqlite.DataSource) &&
            !string.Equals(sqlite.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase) &&
            !Path.IsPathRooted(sqlite.DataSource))
        {
            sqlite.DataSource = Path.GetFullPath(
                Path.Combine(contentRootPath, sqlite.DataSource));
        }

        services.AddDbContext<LibraryDbContext>(options =>
            options.UseSqlite(sqlite.ToString()));

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IReaderRepository, ReaderRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
