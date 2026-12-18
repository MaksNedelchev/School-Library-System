using System.Net;
using System.Text.RegularExpressions;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Tests.EndToEnd;

/// <summary>
/// Стартира реалното Web приложение в паметта с изолирана SQLite база за всеки
/// тестов клас, без да зависи от файловете в работната директория.
/// </summary>
public sealed class Sprint8WebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"library-sprint8-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(service =>
                    service.ServiceType == typeof(DbContextOptions<LibraryDbContext>) ||
                    service.ServiceType == typeof(LibraryDbContext))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<LibraryDbContext>(options =>
                options.UseSqlite($"Data Source={_databasePath}"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
            // Временният файл ще бъде почистен от ОС, ако е още зает.
        }
    }
}

/// <summary>
/// Спринт 8 – end-to-end тестове през HTTP и Razor Pages: книга → копия →
/// читател → заемане → връщане. Проверяват, че трите модула работят заедно
/// в реалното приложение, а не само на ниво сървис.
/// </summary>
public sealed class Sprint8EndToEndTests : IClassFixture<Sprint8WebApplicationFactory>
{
    private readonly Sprint8WebApplicationFactory _factory;

    public Sprint8EndToEndTests(Sprint8WebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FullScenario_CreateBookCopyReaderBorrowAndReturn_WorksThroughPages()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        // Началното табло се зарежда.
        var home = await GetPageAsync(client, "/");
        Assert.Contains("Табло", home);
        Assert.Contains("Каталог", home);

        // 1. Книга: създаване през формата.
        var createBookHtml = await GetPageAsync(client, "/Books/Create");
        var createBookResponse = await PostFormAsync(
            client,
            "/Books/Create",
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(createBookHtml),
                ["Input.Title"] = "Под игото",
                ["Input.Author"] = "Иван Вазов",
                ["Input.Category"] = "Класика",
                ["Input.Isbn"] = "9780306406157",
                ["Input.PublishedYear"] = "1894",
                ["Input.Description"] = "Роман."
            });

        var bookPath = GetRedirectPath(createBookResponse);
        Assert.Equal("/Books/Details/1", bookPath);

        var bookDetails = await GetPageAsync(client, bookPath);
        Assert.Contains("Под игото", bookDetails);
        Assert.Contains("Все още няма регистрирани копия", bookDetails);

        // 2. Копия: две физически копия към книгата.
        await AddCopyAsync(client, bookPath, "ИНВ-001");
        await AddCopyAsync(client, bookPath, "ИНВ-002");

        bookDetails = await GetPageAsync(client, bookPath);
        Assert.Contains("ИНВ-001", bookDetails);
        Assert.Contains("ИНВ-002", bookDetails);
        Assert.Contains("Налично", bookDetails);

        // 3. Читател: регистриране през формата.
        var createReaderHtml = await GetPageAsync(client, "/Readers/Create");
        var createReaderResponse = await PostFormAsync(
            client,
            "/Readers/Create",
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(createReaderHtml),
                ["Input.SchoolNumber"] = "12345",
                ["Input.FirstName"] = "Иван",
                ["Input.LastName"] = "Петров",
                ["Input.ClassName"] = "8А",
                ["Input.Type"] = "Student",
                ["Input.Email"] = "ivan@example.com",
                ["Input.IsActive"] = "true"
            });

        var readerPath = GetRedirectPath(createReaderResponse);
        Assert.Equal("/Readers/Details/1", readerPath);

        var readerDetails = await GetPageAsync(client, readerPath);
        Assert.Contains("Иван Петров", readerDetails);
        Assert.Contains("12345", readerDetails);
        Assert.Contains("Активен", readerDetails);

        // 4. Заемане: формата предлага читателя и свободните копия.
        var createLoanHtml = await GetPageAsync(client, "/Loans/Create");
        Assert.Contains("Иван Петров", createLoanHtml);
        Assert.Contains("Под игото", createLoanHtml);
        Assert.Contains("ИНВ-001", createLoanHtml);

        var createLoanResponse = await PostFormAsync(
            client,
            "/Loans/Create",
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(createLoanHtml),
                ["ReaderId"] = "1",
                ["BookCopyId"] = "1"
            });

        var loansPath = GetRedirectPath(createLoanResponse);
        Assert.Equal("/Loans", loansPath);

        var loansHtml = await GetPageAsync(client, loansPath);
        Assert.Contains("Под игото", loansHtml);
        Assert.Contains("ИНВ-001", loansHtml);
        Assert.Contains("Иван Петров", loansHtml);
        Assert.Contains("В срок", loansHtml);
        Assert.Contains("е заета на Иван Петров", loansHtml);

        // Наличността и детайлите на книгата/читателя отразяват заемането.
        var catalogAfterBorrow = await GetPageAsync(client, "/Books");
        Assert.Contains("1 от 2 налични", catalogAfterBorrow);

        bookDetails = await GetPageAsync(client, bookPath);
        Assert.Contains("Заето", bookDetails);

        readerDetails = await GetPageAsync(client, readerPath);
        Assert.Contains("Под игото", readerDetails);
        Assert.Contains("ИНВ-001", readerDetails);

        // 5. Връщане: бутонът във формата на /Loans приключва заемането.
        var returnResponse = await PostFormAsync(
            client,
            ExtractReturnAction(loansHtml),
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(loansHtml)
            });

        var afterReturnPath = GetRedirectPath(returnResponse);
        Assert.StartsWith("/Loans", afterReturnPath);

        var loansAfterReturn = await GetPageAsync(client, afterReturnPath);
        Assert.Contains("Заемането е приключено", loansAfterReturn);
        Assert.Contains("Няма активни заемания", loansAfterReturn);

        // Копието отново е налично и активните заемания навсякъде са нула.
        var catalogAfterReturn = await GetPageAsync(client, "/Books");
        Assert.Contains("2 от 2 налични", catalogAfterReturn);

        bookDetails = await GetPageAsync(client, bookPath);
        Assert.DoesNotContain("Заето", bookDetails);
        Assert.Contains("Налично", bookDetails);

        var readerAfterReturn = await GetPageAsync(client, readerPath);
        Assert.DoesNotContain("Под игото", readerAfterReturn);

        var dashboard = await GetPageAsync(client, "/");
        Assert.Contains("Активни заемания", dashboard);
    }

    [Fact]
    public async Task DuplicateInventoryNumber_ThroughPage_ShowsValidationErrorAndKeepsSingleCopy()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        // Използва вече създадената от предишния тест книга или създава своя,
        // за да не зависи от реда на изпълнение.
        var createBookHtml = await GetPageAsync(client, "/Books/Create");
        var createBookResponse = await PostFormAsync(
            client,
            "/Books/Create",
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(createBookHtml),
                ["Input.Title"] = "Бай Ганьо",
                ["Input.Author"] = "Алеко Константинов",
                ["Input.Isbn"] = "0306406152"
            });

        Assert.Equal(HttpStatusCode.Redirect, createBookResponse.StatusCode);
        var bookPath = GetRedirectPath(createBookResponse);

        await AddCopyAsync(client, bookPath, "инв-100");

        var detailsBeforeDuplicate = await GetPageAsync(client, bookPath);
        var duplicateResponse = await PostFormAsync(
            client,
            bookPath,
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(detailsBeforeDuplicate),
                ["InventoryNumber"] = "ИНВ-100"
            });

        Assert.Equal(HttpStatusCode.OK, duplicateResponse.StatusCode);

        var details = WebUtility.HtmlDecode(await duplicateResponse.Content.ReadAsStringAsync());
        Assert.Contains("вече се използва", details);
        Assert.Single(Regex.Matches(details, ">инв-100<").Select(match => match.Value));
    }

    private static async Task AddCopyAsync(HttpClient client, string bookPath, string inventoryNumber)
    {
        var detailsHtml = await GetPageAsync(client, bookPath);
        var response = await PostFormAsync(
            client,
            bookPath,
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractToken(detailsHtml),
                ["InventoryNumber"] = inventoryNumber
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<string> GetPageAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(html);
    }

    private static Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        IDictionary<string, string> fields) =>
        client.PostAsync(path, new FormUrlEncodedContent(fields));

    private static string GetRedirectPath(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location;
        Assert.NotNull(location);
        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    private static string ExtractToken(string html)
    {
        var input = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*>",
            RegexOptions.IgnoreCase);

        Assert.True(input.Success, "Формата не съдържа antiforgery token.");

        var value = Regex.Match(input.Value, "value=\"([^\"]+)\"");
        Assert.True(value.Success, "Antiforgery token-ът няма стойност.");

        return WebUtility.HtmlDecode(value.Groups[1].Value);
    }

    private static string ExtractReturnAction(string html)
    {
        var form = Regex.Match(
            html,
            "<form[^>]*action=\"([^\"]*handler=Return[^\"]*)\"[^>]*>",
            RegexOptions.IgnoreCase);

        Assert.True(form.Success, "Страницата със заемания не съдържа форма за връщане.");

        return WebUtility.HtmlDecode(form.Groups[1].Value);
    }
}
