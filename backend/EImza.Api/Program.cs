var builder = WebApplication.CreateBuilder(args);

// Servisler
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS — web frontend'in erişebilmesi için (üretimde sadece web domain'ine daraltılır)
const string WebCorsPolicy = "web";
builder.Services.AddCors(options =>
{
    options.AddPolicy(WebCorsPolicy, policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // HTTPS yönlendirmesi yalnızca üretimde (yerel LAN demosu düz HTTP üzerinden çalışır)
    app.UseHttpsRedirection();
}

app.UseCors(WebCorsPolicy);
app.UseAuthorization();
app.MapControllers();

app.Run();
