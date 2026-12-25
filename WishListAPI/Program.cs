using System.Data;
using Oracle.ManagedDataAccess.Client;
using Microsoft.AspNetCore.Identity;
using WishListAPI.Model;
using WishListAPI.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IDbConnection>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Oracle")
        ?? throw new InvalidOperationException("Connection string 'Oracle' tidak ditemukan.");

    return new OracleConnection(connectionString);
});

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IDbConnection>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await WishListAPI.Data.DbInitializer.InitializeAsync(db, logger);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();