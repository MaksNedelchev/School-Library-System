using LibraryManagement.Application.Abstractions.Persistence;
using LibraryManagement.Infrastructure.Persistence;
using LibraryManagement.Infrastructure.Persistence.Repositories;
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
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("LibraryDatabase")
            ?? throw new InvalidOperationException(
                "Липсва connection string 'LibraryDatabase' в appsettings.json.");

        services.AddDbContext<LibraryDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IReaderRepository, ReaderRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
