using Making.WebApi.Services;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services
    .AddOptions<WordInterpolationOptions>()
    .Bind(builder.Configuration.GetSection(WordInterpolationOptions.SectionName))
    .Validate(
        options => options.MaxTemplateSizeBytes > 0,
        "WordInterpolation:MaxTemplateSizeBytes 必须大于 0。")
    .Validate(
        options => options.MaxJsonLength > 0,
        "WordInterpolation:MaxJsonLength 必须大于 0。")
    .ValidateOnStart();

builder.Services.AddScoped<IWordInterpolationService, WordInterpolationService>();

// 请求体中同时包含模板和 JSON 数据，需要比默认表单限制略大的上限。
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 32L * 1024 * 1024;
    options.ValueLengthLimit = 2 * 1024 * 1024;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 32L * 1024 * 1024;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

/// <summary>
/// 供集成测试通过 <c>WebApplicationFactory&lt;Program&gt;</c> 引用。
/// </summary>
public partial class Program
{
}
