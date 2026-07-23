using Anthropic;
using Microsoft.EntityFrameworkCore;
using Talk2DB.Data;
using Talk2DB.Repositories;
using Talk2DB.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Product's optional text columns are non-nullable strings defaulting to "". Without this,
// MVC would infer [Required] on every one of them and reject a blank Promotion or Description.
builder.Services.AddControllersWithViews(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

builder.Services.AddDbContext<Talk2DbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();

// The chat screen talks to the database through Claude's tool calling. The key comes from
// configuration (user secrets in development) and falls back to the SDK's own ANTHROPIC_API_KEY
// lookup when it isn't set here. The client is thread-safe and holds a connection pool, so it
// is registered once for the lifetime of the app.
builder.Services.AddSingleton(_ =>
{
    var apiKey = builder.Configuration["Anthropic:ApiKey"];
    return string.IsNullOrWhiteSpace(apiKey)
        ? new AnthropicClient()
        : new AnthropicClient { ApiKey = apiKey };
});

builder.Services.AddScoped<ProductTools>();
builder.Services.AddScoped<IChatAgentService, ChatAgentService>();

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
