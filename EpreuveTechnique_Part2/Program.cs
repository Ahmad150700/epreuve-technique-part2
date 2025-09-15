using EpreuveTechnique_Part2.Http;
using EpreuveTechnique_Part2.Interfaces;
using EpreuveTechnique_Part2.Services;

var builder = WebApplication.CreateBuilder(args);

// Base URL API distante (appsettings.json → "RemoteApi": { "BaseUrl": "..." })
builder.Services.Configure<RemoteApiOptions>(builder.Configuration.GetSection("RemoteApi"));

// RemoteApi implémente IDataSource → injection via HttpClient
builder.Services.AddHttpClient<IDataSource, RemoteApi>();

// Services métier
builder.Services.AddScoped<BulletinService>();
builder.Services.AddScoped<AnomalyService>();

// API Web
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = null; 
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Pipeline
var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
