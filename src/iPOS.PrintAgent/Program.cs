using iPOS.PrintAgent;
using iPOS.Shared.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

var printerSettings = new PrinterSettings();
builder.Configuration.GetSection("Printer").Bind(printerSettings);
builder.Services.AddSingleton(printerSettings);

var storeConfig = new StoreConfig();
builder.Configuration.GetSection("Store").Bind(storeConfig);
builder.Services.AddSingleton(storeConfig);

builder.Services.AddSingleton<EscPosPrinterService>();
builder.Services.AddHostedService<PrintWorker>();

var host = builder.Build();
await host.RunAsync();
