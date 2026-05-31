using Orders.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<EventBusOptions>(builder.Configuration.GetSection("EventBus"));
builder.Services.AddHostedService<ProductEventConsumer>();

var host = builder.Build();
host.Run();
