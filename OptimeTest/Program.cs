using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OptimeTest.Models;
using OptimeTest.persistence;
using OptimeTest.Services;
using LicenseContext = System.ComponentModel.LicenseContext;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FuelDbContext>(opt =>
    opt.UseInMemoryDatabase("FuelDb"));

builder.Services.AddOpenApi();
builder.Services.AddScoped<IExcelImporter, ExcelImporter>();
builder.Services.AddScoped<IFuelProcessor, FuelProcessor>();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

ExcelPackage.License.SetNonCommercialPersonal("Mahsa");
using (var scope = app.Services.CreateScope())
{
    var importer = scope.ServiceProvider.GetRequiredService<IExcelImporter>();
    var processor = scope.ServiceProvider.GetRequiredService<IFuelProcessor>();
    var context = scope.ServiceProvider.GetRequiredService<FuelDbContext>();
 
    var excelPath = Path.Combine(AppContext.BaseDirectory, "fuel.xlsx");
    if(File.Exists(excelPath))
    {
        var raw = importer.ImportExcel(excelPath);
        var calibrated = processor.Process(raw);
        // Save To Db
        context.FuelRecords.AddRange(calibrated.Select((r, idx) => new FuelRecord {
            Ticks = r.Timestamp,
            Voltage = r.Voltage,
            FuelLiter = r.FuelLiter
        }));
        context.SaveChanges();
    }
    else
    {
      
        Console.WriteLine($"Excel not found at {excelPath}");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/api/fuel", async ([FromQuery] string time, FuelDbContext db) =>
{
    if(!DateTime.TryParse(time, null, DateTimeStyles.RoundtripKind, out var t))
        return Results.BadRequest("time must be an ISO datetime string, e.g. 2025-12-02T13:00:00Z");
    //Interpolation
    var nearest = await db.FuelRecords
        .OrderBy(r => Math.Abs(EF.Property<long>(r, "Ticks") - t.Ticks))
        .FirstOrDefaultAsync();
    if(nearest == null) return Results.NotFound();

    return Results.Ok(new {
        time = nearest.Ticks.ToString("o"),
        fuelLiter = nearest.FuelLiter,
        voltage = nearest.Voltage
    });
});

app.Run();