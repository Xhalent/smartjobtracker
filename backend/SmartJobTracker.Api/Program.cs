using Microsoft.EntityFrameworkCore;
using SmartJobTracker.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Add DbContext
// builder.Services.AddDbContext<SmartJobTrackerDbContext>(options =>
//     options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Ensure database is created and migrations are applied
// using (var scope = app.Services.CreateScope())
// {
//     var context = scope.ServiceProvider.GetRequiredService<SmartJobTrackerDbContext>();
//     context.Database.Migrate(); // This will create the database and apply all pending migrations
// }

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
